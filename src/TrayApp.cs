using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Forms;
using Drawing = System.Drawing;

namespace SocBot.Launcher
{
    public sealed class TrayApp : System.Windows.Application
    {
        private readonly string root = AppDomain.CurrentDomain.BaseDirectory;
        private readonly string runtime = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SocBot", "runtime");
        private NotifyIcon tray;
        private ToolStripMenuItem statusItem, muteItem;
        private Window window;
        private ScriptManager manager;
        private TextBlock statusText;
        private System.Windows.Controls.Button muteButton;
        private DispatcherTimer timer;
        private Process host;
        private bool stopping, muted;
        private DateTime stopStarted;
        private string lastStatus = "Starting";

        [STAThread]
        public static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true, @"Local\SocBot.Tray", out created))
            {
                if (!created) return;
                var app = new TrayApp();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                app.Run();
            }
        }
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Directory.CreateDirectory(runtime);
            BuildWindow();
            BuildTray();
            StartHost();
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            timer.Tick += (s, a) => Tick();
            timer.Start();
        }
        private void BuildWindow()
        {
            window = new Window { Title="SocBot", Width=390, Height=255, ResizeMode=ResizeMode.NoResize,
                WindowStartupLocation=WindowStartupLocation.CenterScreen };
            var panel = new StackPanel { Margin=new Thickness(20) };
            panel.Children.Add(new TextBlock { Text="SocBot", FontSize=24, Margin=new Thickness(0,0,0,10) });
            statusText = new TextBlock { Text="Starting", TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,0,0,14) };
            panel.Children.Add(statusText);
            muteButton = new System.Windows.Controls.Button { Content="Mute microphone", Width=140, HorizontalAlignment=System.Windows.HorizontalAlignment.Left };
            muteButton.Click += (s,e) => ToggleMute();
            panel.Children.Add(muteButton);
            var manageButton = new System.Windows.Controls.Button { Content="Manage scripts", Width=140, Margin=new Thickness(0,8,0,0), HorizontalAlignment=System.Windows.HorizontalAlignment.Left };
            manageButton.Click += (s,e) => ShowManager();
            panel.Children.Add(manageButton);
            panel.Children.Add(new TextBlock { Text="Closing this window keeps SocBot in the tray.", Margin=new Thickness(0,10,0,0) });
            window.Content = panel;
            window.Closing += (s,e) => { if (!stopping) { e.Cancel=true; window.Hide(); } };
        }
        private void BuildTray()
        {
            var menu = new ContextMenuStrip();
            statusItem = new ToolStripMenuItem("Starting") { Enabled=false };
            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Open SocBot", null, (s,e) => ShowWindow());
            menu.Items.Add("Manage scripts", null, (s,e) => ShowManager());
            muteItem = new ToolStripMenuItem("Mute microphone", null, (s,e) => ToggleMute());
            menu.Items.Add(muteItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit SocBot", null, (s,e) => StopApp());
            tray = new NotifyIcon { Text="SocBot", ContextMenuStrip=menu,
                Icon=Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location), Visible=true };
            tray.DoubleClick += (s,e) => ShowWindow();
        }
        private void ShowManager()
        {
            if (manager == null)
            {
                manager = new ScriptManager(root);
                manager.Closed += (s,e) => manager = null;
            }
            manager.Show();
            manager.Activate();
        }
        private void ShowWindow() { window.Show(); window.Activate(); }
        private void Control(string mode) { File.WriteAllText(Path.Combine(runtime,"control.txt"), mode); }
        private void StartHost()
        {
            try
            {
                Control("listening");
                File.WriteAllText(Path.Combine(runtime,"status.txt"), "Starting");
                var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\WindowsPowerShell\v1.0\powershell.exe");
                host = Process.Start(new ProcessStartInfo {
                    FileName=exe, Arguments="-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -File \"" + Path.Combine(root,"Start-SocBot.ps1") + "\" -ControlDirectory \"" + runtime + "\"",
                    WorkingDirectory=root, UseShellExecute=false, CreateNoWindow=true, WindowStyle=ProcessWindowStyle.Hidden
                });
            }
            catch (Exception ex) { lastStatus="Launch failed: " + ex.Message; UpdateStatus(); }
        }
        private void ToggleMute()
        {
            if (stopping || host == null || host.HasExited) return;
            muted = !muted;
            Control(muted ? "muted" : "listening");
            UpdateStatus();
        }
        private void UpdateStatus()
        {
            statusItem.Text = lastStatus;
            statusText.Text = "Status: " + lastStatus;
            string label = muted ? "Resume listening" : "Mute microphone";
            muteItem.Text=label; muteButton.Content=label;
            tray.Text = ("SocBot - " + lastStatus).Length > 63 ? "SocBot - status available" : "SocBot - " + lastStatus;
        }
        private void Tick()
        {
            if (stopping)
            {
                if (host == null || host.HasExited) { Finish(); return; }
                if ((DateTime.UtcNow-stopStarted).TotalSeconds > 190)
                {
                    try { Process.Start(new ProcessStartInfo { FileName="taskkill.exe", Arguments="/PID " + host.Id + " /T /F", CreateNoWindow=true, UseShellExecute=false }).WaitForExit(3000); } catch {}
                    Finish();
                }
                return;
            }
            try
            {
                if (host != null && host.HasExited)
                {
                    string detail = File.Exists(Path.Combine(runtime,"status.txt")) ? File.ReadAllText(Path.Combine(runtime,"status.txt")) : "";
                    lastStatus = detail.StartsWith("Error:") ? detail : "Listener stopped (exit " + host.ExitCode + ")";
                }
                else if (File.Exists(Path.Combine(runtime,"status.txt")))
                    lastStatus=File.ReadAllText(Path.Combine(runtime,"status.txt"));
                UpdateStatus();
            } catch (IOException) {}
        }
        private void StopApp()
        {
            if (stopping) return;
            stopping=true; stopStarted=DateTime.UtcNow;
            Control("stop"); lastStatus="Stopping"; UpdateStatus();
            if (host == null || host.HasExited) Finish();
        }
        private void Finish()
        {
            if (timer != null) timer.Stop();
            if (tray != null) { tray.Visible=false; tray.Dispose(); }
            if (host != null) host.Dispose();
            Shutdown();
        }
        protected override void OnExit(ExitEventArgs e)
        {
            if (tray != null) { tray.Visible=false; tray.Dispose(); }
            base.OnExit(e);
        }
    }
}
