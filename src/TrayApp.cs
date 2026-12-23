using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Linq;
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
        private AiSettingsWindow aiWindow;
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
            Theme.Install(this);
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
            window = new Window { Title="SocBot", Width=650, Height=390, MinWidth=580, MinHeight=350,
                Background=Theme.Brush(Theme.Background), Foreground=Theme.Brush(Theme.Text),
                WindowStartupLocation=WindowStartupLocation.CenterScreen };
            Theme.StyleWindow(window);
            var grid = new Grid { Background=Theme.Brush(Theme.Background) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(170) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
            var sidebar=new Border { Background=Theme.Brush(Theme.Surface), Padding=new Thickness(16) };
            var nav=new StackPanel();
            var brand=new StackPanel { Margin=new Thickness(0,2,0,22), HorizontalAlignment=System.Windows.HorizontalAlignment.Center };
            using (var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("SocBot.Mark.ico"))
            {
                if (stream != null)
                {
                    var decoder=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    var frame=decoder.Frames.OrderByDescending(f => f.PixelWidth).First();
                    brand.Children.Add(new System.Windows.Controls.Image { Source=frame, Width=62, Height=62,
                        Stretch=Stretch.Uniform, HorizontalAlignment=System.Windows.HorizontalAlignment.Center });
                }
            }
            brand.Children.Add(new TextBlock { Text="SOCBOT", FontSize=19, FontWeight=FontWeights.Bold,
                Foreground=Theme.Brush(Theme.Yellow), HorizontalAlignment=System.Windows.HorizontalAlignment.Center,
                Margin=new Thickness(0,4,0,0) });
            nav.Children.Add(brand);
            nav.Children.Add(new TextBlock { Text="WORKSPACE", FontSize=11, Foreground=Theme.Brush(Theme.Muted), Margin=new Thickness(0,0,0,8) });
            var home=new System.Windows.Controls.Button { Content="Overview", Background=Theme.Brush(Theme.Blue), Margin=new Thickness(0,0,0,8) };
            home.Click += (s,e) => window.Activate();
            nav.Children.Add(home);
            var manage=new System.Windows.Controls.Button { Content="Scripts", Margin=new Thickness(0,0,0,8) };
            manage.Click += (s,e) => ShowManager(); nav.Children.Add(manage);
            var ai=new System.Windows.Controls.Button { Content="Ollama settings" };
            ai.Click += (s,e) => ShowAiSettings(); nav.Children.Add(ai);
            sidebar.Child=nav; grid.Children.Add(sidebar);
            var panel=new StackPanel { Margin=new Thickness(24,22,24,16) };
            Grid.SetColumn(panel,1); grid.Children.Add(panel);
            panel.Children.Add(new TextBlock { Text="Overview", FontSize=26, FontWeight=FontWeights.SemiBold, Margin=new Thickness(0,0,0,14) });
            var card=new Border { CornerRadius=new CornerRadius(12), Padding=new Thickness(16),
                Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#263B64"), (Color)ColorConverter.ConvertFromString(Theme.Surface), 30) };
            var cardContent=new StackPanel();
            cardContent.Children.Add(new TextBlock { Text="LISTENER STATUS", FontSize=11, Foreground=Theme.Brush(Theme.Yellow), Margin=new Thickness(0,0,0,6) });
            statusText=new TextBlock { Text="Starting", FontSize=16, TextWrapping=TextWrapping.Wrap };
            cardContent.Children.Add(statusText); card.Child=cardContent; panel.Children.Add(card);
            muteButton=new System.Windows.Controls.Button { Content="Mute microphone", HorizontalAlignment=System.Windows.HorizontalAlignment.Left,
                Background=Theme.Brush(Theme.Blue), Margin=new Thickness(0,14,0,0) };
            muteButton.Click += (s,e) => ToggleMute(); panel.Children.Add(muteButton);
            var response=new System.Windows.Controls.Button { Content="Last AI response", HorizontalAlignment=System.Windows.HorizontalAlignment.Left, Margin=new Thickness(0,8,0,0) };
            response.Click += (s,e) => ShowAiResponse(); panel.Children.Add(response);
            panel.Children.Add(new TextBlock { Text="Closing this window keeps SocBot in the tray.", FontSize=12,
                Foreground=Theme.Brush(Theme.Muted), Margin=new Thickness(0,12,0,0), TextWrapping=TextWrapping.Wrap });
            window.Content=grid;
            window.Closing += (s,e) => { if (!stopping) { e.Cancel=true; window.Hide(); } };
        }
        private void BuildTray()
        {
            var menu = new ContextMenuStrip();
            menu.Renderer=new ToolStripProfessionalRenderer(new Theme.MenuColors());
            menu.BackColor=Drawing.Color.FromArgb(34,38,46);
            menu.ForeColor=Drawing.Color.FromArgb(242,244,248);
            menu.ShowImageMargin=false;
            statusItem = new ToolStripMenuItem("Starting") { Enabled=false };
            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Open SocBot", null, (s,e) => ShowWindow());
            menu.Items.Add("Manage scripts", null, (s,e) => ShowManager());
            menu.Items.Add("Ollama settings", null, (s,e) => ShowAiSettings());
            menu.Items.Add("Last AI response", null, (s,e) => ShowAiResponse());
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
        private void ShowAiSettings()
        {
            if (aiWindow == null) {
                aiWindow = new AiSettingsWindow();
                aiWindow.FormClosed += (s,e) => aiWindow = null;
            }
            aiWindow.Show(); aiWindow.Activate();
        }
        private void ShowAiResponse()
        {
            string path=Path.Combine(runtime,"ai-response.txt");
            try {
                System.Windows.MessageBox.Show(File.Exists(path) ? File.ReadAllText(path) : "No AI response yet.", "SocBot - Last AI response");
            } catch (IOException ex) { System.Windows.MessageBox.Show(ex.Message, "SocBot"); }
        }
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
