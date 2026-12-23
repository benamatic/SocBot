using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Speech.Recognition;

namespace SocBot
{
    public sealed class WakeListener : IDisposable
    {
        private SpeechRecognitionEngine engine;
        private int pending;
        private volatile bool armed = true;
        public string LastError { get; private set; }
        public WakeListener(string[] phrases) : this(phrases, false) {}
        public WakeListener(string[] phrases, bool allowFreeform)
        {
            var recognizers = SpeechRecognitionEngine.InstalledRecognizers();
            RecognizerInfo selected = null;
            foreach (var r in recognizers)
                if (r.Culture.Name == "en-US") { selected = r; break; }
            if (selected == null) throw new InvalidOperationException("An en-US Windows speech recognizer is required.");
            engine = new SpeechRecognitionEngine(selected);
            var choices = new Choices("hey socbot", "hey soc bot", "hey sock bot", "hey sockbot");
            var builder = new GrammarBuilder(choices);
            builder.Culture = selected.Culture;
            if (phrases.Length > 0) builder.Append(new Choices(phrases), 0, 1);
            engine.LoadGrammar(new Grammar(builder));
            if (allowFreeform)
            {
                var free = new GrammarBuilder(choices);
                free.Culture = selected.Culture;
                free.AppendWildcard();
                engine.LoadGrammar(new Grammar(free));
            }
            engine.SetInputToDefaultAudioDevice();
            engine.SpeechRecognized += (s, e) => {
                if (armed && e.Result.Confidence >= 0.55f)
                    Interlocked.Exchange(ref pending, 1);
            };
            engine.RecognizeCompleted += (s, e) => {
                if (e.Error != null) LastError = e.Error.Message;
            };
            engine.RecognizeAsync(RecognizeMode.Multiple);
        }
        public bool TakeWake() { return Interlocked.Exchange(ref pending, 0) == 1; }
        public void SetArmed(bool value)
        {
            armed = value;
            Interlocked.Exchange(ref pending, 0);
        }
        public void Dispose()
        {
            if (engine != null) { engine.Dispose(); engine = null; }
        }
    }

    public sealed class AudioRecorder : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, Pack=2)]
        private struct Format
        {
            public ushort tag, channels;
            public uint rate, bytesPerSecond;
            public ushort blockAlign, bits, extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct Header
        {
            public IntPtr data;
            public uint length, recorded;
            public UIntPtr user;
            public uint flags, loops;
            public IntPtr next;
            public UIntPtr reserved;
        }
        [DllImport("winmm.dll")] private static extern uint waveInOpen(out IntPtr h, uint id, ref Format f, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] private static extern uint waveInPrepareHeader(IntPtr h, IntPtr p, uint size);
        [DllImport("winmm.dll")] private static extern uint waveInUnprepareHeader(IntPtr h, IntPtr p, uint size);
        [DllImport("winmm.dll")] private static extern uint waveInAddBuffer(IntPtr h, IntPtr p, uint size);
        [DllImport("winmm.dll")] private static extern uint waveInStart(IntPtr h);
        [DllImport("winmm.dll")] private static extern uint waveInReset(IntPtr h);
        [DllImport("winmm.dll")] private static extern uint waveInClose(IntPtr h);
        private IntPtr handle;
        private readonly AutoResetEvent signal = new AutoResetEvent(false);
        private readonly List<IntPtr> headers = new List<IntPtr>();
        private readonly List<IntPtr> data = new List<IntPtr>();
        private readonly Queue<byte[]> history = new Queue<byte[]>();
        private readonly object gate = new object();
        private MemoryStream capture;
        private DateTime lastVoice;
        private volatile bool stopping;
        private Thread worker;
        private static readonly uint HeaderSize = (uint)Marshal.SizeOf(typeof(Header));
        public string Error { get; private set; }
        private static void Check(uint code)
        {
            if (code != 0) throw new InvalidOperationException("Windows audio error " + code);
        }
        public AudioRecorder()
        {
            try
            {
                var f = new Format { tag=1, channels=1, rate=16000, bytesPerSecond=32000, blockAlign=2, bits=16, extra=0 };
                Check(waveInOpen(out handle, 0xffffffff, ref f, signal.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x50000));
                for (int i=0; i<8; i++)
                {
                    IntPtr d = Marshal.AllocHGlobal(640);
                    data.Add(d);
                    IntPtr p = Marshal.AllocHGlobal((int)HeaderSize);
                    headers.Add(p);
                    var h = new Header { data=d, length=640 };
                    Marshal.StructureToPtr(h, p, false);
                    Check(waveInPrepareHeader(handle,p,HeaderSize));
                    Check(waveInAddBuffer(handle,p,HeaderSize));
                }
                Check(waveInStart(handle));
                worker = new Thread(ReadLoop) { IsBackground=true };
                worker.Start();
            }
            catch { Dispose(); throw; }
        }
        private void ReadLoop()
        {
            try
            {
                while (!stopping)
                {
                    signal.WaitOne(100);
                    foreach (IntPtr p in headers)
                    {
                        var h = (Header)Marshal.PtrToStructure(p, typeof(Header));
                        if ((h.flags & 1) == 0) continue;
                        byte[] chunk = new byte[h.recorded];
                        Marshal.Copy(h.data, chunk, 0, chunk.Length);
                        lock (gate)
                        {
                            history.Enqueue(chunk);
                            while (history.Count > 250) history.Dequeue();
                            if (capture != null)
                            {
                                capture.Write(chunk,0,chunk.Length);
                                double energy=0;
                                for (int j=0; j+1<chunk.Length; j+=2)
                                {
                                    double sample=BitConverter.ToInt16(chunk,j);
                                    energy+=sample*sample;
                                }
                                if (chunk.Length > 0 && Math.Sqrt(energy/(chunk.Length/2)) > 350)
                                    lastVoice=DateTime.UtcNow;
                            }
                        }
                        if (!stopping) Check(waveInAddBuffer(handle,p,HeaderSize));
                    }
                }
            }
            catch (Exception e) { Error=e.Message; }
        }
        public void CaptureToFile(string path)
        {
            DateTime start=DateTime.UtcNow;
            byte[] pcm;
            lock (gate)
            {
                capture = new MemoryStream();
                foreach (var chunk in history) capture.Write(chunk,0,chunk.Length);
                lastVoice=start;
            }
            try
            {
                while (true)
                {
                    Thread.Sleep(50);
                    if (Error != null) throw new InvalidOperationException(Error);
                    DateTime now=DateTime.UtcNow;
                    lock (gate)
                    {
                        if ((now-start).TotalMilliseconds >= 7000 ||
                           ((now-start).TotalMilliseconds >= 1500 && (now-lastVoice).TotalMilliseconds >= 1100))
                        {
                            pcm=capture.ToArray();
                            capture.Dispose();
                            capture=null;
                            break;
                        }
                    }
                }
            }
            finally { lock(gate) { if (capture != null) { capture.Dispose(); capture=null; } } }
            using (var stream=File.Create(path))
            using (var w=new BinaryWriter(stream))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36+pcm.Length);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                w.Write((ushort)1); w.Write((ushort)1); w.Write(16000); w.Write(32000);
                w.Write((ushort)2); w.Write((ushort)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(pcm.Length); w.Write(pcm);
            }
        }
        public void Dispose()
        {
            stopping=true;
            signal.Set();
            if (worker != null && worker.IsAlive) worker.Join();
            if (handle != IntPtr.Zero)
            {
                waveInReset(handle);
                foreach (IntPtr p in headers) waveInUnprepareHeader(handle,p,HeaderSize);
                waveInClose(handle); handle=IntPtr.Zero;
            }
            foreach (IntPtr p in headers) Marshal.FreeHGlobal(p);
            foreach (IntPtr p in data) Marshal.FreeHGlobal(p);
            headers.Clear(); data.Clear(); signal.Dispose();
        }
    }
}
