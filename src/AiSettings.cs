using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Drawing = System.Drawing;

namespace SocBot.Launcher
{
    public sealed class AiSettings
    {
        public bool enabled { get; set; }
        public string url { get; set; }
        public string model { get; set; }
        public string token { get; set; }
        public bool speak { get; set; }
        public AiSettings() { url="http://localhost:11434"; model=""; token=""; speak=true; }
        public static string FilePath {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SocBot", "config", "ai.json"); }
        }
        public static AiSettings Load() {
            if (!File.Exists(FilePath)) return new AiSettings();
            return new JavaScriptSerializer().Deserialize<AiSettings>(File.ReadAllText(FilePath)) ?? new AiSettings();
        }
        public static string Protect(string value) {
            return String.IsNullOrEmpty(value) ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser));
        }
        public static string Unprotect(string value) {
            return String.IsNullOrEmpty(value) ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value), null, DataProtectionScope.CurrentUser));
        }
        public static Uri ValidateUrl(string value) {
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || (uri.Scheme != "http" && uri.Scheme != "https") ||
                !String.IsNullOrEmpty(uri.UserInfo) || !String.IsNullOrEmpty(uri.Query) || !String.IsNullOrEmpty(uri.Fragment))
                throw new ArgumentException("Enter an HTTP or HTTPS server URL without credentials, query or fragment.");
            return uri;
        }
        public void Save() {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temp=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllText(temp, new JavaScriptSerializer().Serialize(this), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }

    public static class OllamaModels
    {
        private static Dictionary<string,object> Request(string target, string bearer, string body)
        {
            var request=(HttpWebRequest)WebRequest.Create(target);
            request.Timeout=10000; request.ReadWriteTimeout=10000;
            request.AllowAutoRedirect=false;
            if (bearer.Length > 0) request.Headers[HttpRequestHeader.Authorization]="Bearer "+bearer;
            if (body != null) {
                request.Method="POST"; request.ContentType="application/json";
                byte[] bytes=Encoding.UTF8.GetBytes(body);
                request.ContentLength=bytes.Length;
                using (var stream=request.GetRequestStream()) stream.Write(bytes,0,bytes.Length);
            }
            using (var response=(HttpWebResponse)request.GetResponse())
            using (var reader=new StreamReader(response.GetResponseStream()))
                return new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(reader.ReadToEnd());
        }
        public static string[] Discover(string url, string bearer)
        {
            Uri uri=AiSettings.ValidateUrl(url);
            if (!uri.IsLoopback && uri.Scheme != "https" && !String.IsNullOrEmpty(bearer))
                throw new ArgumentException("Use HTTPS for remote bearer tokens.");
            string root=url.TrimEnd('/');
            var tags=Request(root+"/api/tags",bearer,null);
            if (tags == null || !tags.ContainsKey("models")) throw new Exception("Response is not an Ollama model list.");
            var names=new List<string>();
            var entries=tags["models"] as IEnumerable;
            if (entries == null) throw new Exception("Invalid Ollama model list.");
            var serializer=new JavaScriptSerializer();
            foreach (var item in entries) {
                var entry=item as Dictionary<string,object>;
                if (entry == null || !entry.ContainsKey("name")) continue;
                string name=Convert.ToString(entry["name"]);
                if (String.IsNullOrWhiteSpace(name)) continue;
                bool compatible=true;
                try {
                    var details=Request(root+"/api/show",bearer,serializer.Serialize(new { model=name }));
                    if (details != null && details.ContainsKey("capabilities")) {
                        compatible=false;
                        var capabilities=details["capabilities"] as IEnumerable;
                        if (capabilities != null) foreach (var capability in capabilities)
                            if (String.Equals(Convert.ToString(capability),"completion",StringComparison.OrdinalIgnoreCase)) compatible=true;
                    }
                } catch (WebException ex) {
                    var response=ex.Response as HttpWebResponse;
                    if (response == null || response.StatusCode != HttpStatusCode.NotFound) throw;
                    response.Dispose(); // Older servers may not expose model details.
                }
                if (compatible && !names.Contains(name)) names.Add(name);
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names.ToArray();
        }
    }

    public sealed class AiSettingsWindow : Form
    {
        private CheckBox enabled = new CheckBox(), speak = new CheckBox();
        private TextBox url = new TextBox(), token = new TextBox();
        private ComboBox model = new ComboBox();
        private Label message = new Label();
        private Button test = new Button();
        private int generation;
        private bool initialized;
        public AiSettingsWindow() {
            Text="SocBot - Ollama settings"; Width=560; Height=390;
            StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false;
            var layout = new TableLayoutPanel { Dock=DockStyle.Fill, Padding=new Padding(14), ColumnCount=2, RowCount=7 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(layout);
            enabled.Text="Enable AI fallback"; speak.Text="Read AI responses aloud";
            enabled.AutoSize=true; speak.AutoSize=true;
            layout.Controls.Add(enabled,1,0);
            AddField(layout, "Server URL", url,1);
            model.DropDownStyle=ComboBoxStyle.DropDownList;
            layout.Controls.Add(new Label { Text="Model", AutoSize=true, Anchor=AnchorStyles.Left },0,2);
            model.Dock=DockStyle.Fill; layout.Controls.Add(model,1,2);
            token.UseSystemPasswordChar=true;
            AddField(layout, "Bearer token", token,3);
            layout.Controls.Add(speak,1,4);
            message.AutoSize=false; message.Dock=DockStyle.Fill; message.Height=42;
            layout.Controls.Add(message,0,5); layout.SetColumnSpan(message,2);
            var buttons=new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.RightToLeft };
            var save=new Button { Text="Save", Width=75 };
            var cancel=new Button { Text="Cancel", Width=75, DialogResult=DialogResult.Cancel };
            test.Text="Test connection"; test.Width=110;
            buttons.Controls.Add(save); buttons.Controls.Add(cancel); buttons.Controls.Add(test);
            layout.Controls.Add(buttons,0,6); layout.SetColumnSpan(buttons,2);
            CancelButton=cancel;
            BackColor=Drawing.Color.FromArgb(23,25,30);
            HandleCreated += (s,e) => Theme.DarkTitleBar(Handle);
            ForeColor=Drawing.Color.FromArgb(242,244,248);
            Font=new Drawing.Font("Segoe UI",10);
            ApplyDarkTheme(this);
            save.BackColor=Drawing.Color.FromArgb(0,51,160);
            message.ForeColor=Drawing.Color.FromArgb(255,209,0);
            try {
                var settings=AiSettings.Load();
                enabled.Checked=settings.enabled; speak.Checked=settings.speak;
                url.Text=settings.url; token.Text=AiSettings.Unprotect(settings.token);
                if (!String.IsNullOrWhiteSpace(settings.model)) {
                    model.Items.Add(settings.model); model.SelectedItem=settings.model;
                }
            } catch (Exception ex) { message.Text="Could not load settings: "+ex.Message; }
            initialized=true;
            url.TextChanged += (s,e) => {
                if (!initialized) return;
                generation++; model.Items.Clear(); token.Clear();
                test.Enabled=true; message.Text="Connect to load models for this server.";
            };
            token.TextChanged += (s,e) => {
                if (!initialized) return;
                generation++; test.Enabled=true;
            };
            url.Leave += (s,e) => RefreshModels();
            token.Leave += (s,e) => RefreshModels();
            Shown += (s,e) => RefreshModels();
            save.Click += (s,e) => SaveSettings();
            test.Click += (s,e) => RefreshModels();
        }
        private static void ApplyDarkTheme(Control parent) {
            foreach (Control control in parent.Controls) {
                control.BackColor=Drawing.Color.FromArgb(23,25,30);
                control.ForeColor=Drawing.Color.FromArgb(242,244,248);
                if (control is TextBox || control is ComboBox || control is Button) {
                    control.BackColor=Drawing.Color.FromArgb(45,50,60);
                }
                var button=control as Button;
                if (button != null) { button.FlatStyle=FlatStyle.Flat; button.FlatAppearance.BorderColor=Drawing.Color.FromArgb(65,73,88); }
                var check=control as CheckBox;
                if (check != null) check.FlatStyle=FlatStyle.Flat;
                var combo=control as ComboBox;
                if (combo != null) {
                    combo.FlatStyle=FlatStyle.Flat;
                    combo.DrawMode=DrawMode.OwnerDrawFixed;
                    combo.DrawItem += (s,e) => {
                        if (e.Index < 0) return;
                        var background=(e.State & DrawItemState.Selected) != 0 ? Drawing.Color.FromArgb(0,51,160) : Drawing.Color.FromArgb(45,50,60);
                        using (var brush=new Drawing.SolidBrush(background)) e.Graphics.FillRectangle(brush,e.Bounds);
                        using (var brush=new Drawing.SolidBrush(Drawing.Color.FromArgb(242,244,248)))
                            e.Graphics.DrawString(Convert.ToString(combo.Items[e.Index]),e.Font,brush,e.Bounds);
                    };
                }
                ApplyDarkTheme(control);
            }
        }
        private static void AddField(TableLayoutPanel panel, string label, TextBox field, int row) {
            panel.Controls.Add(new Label { Text=label, AutoSize=true, Anchor=AnchorStyles.Left },0,row);
            field.Dock=DockStyle.Fill; panel.Controls.Add(field,1,row);
        }
        private void SaveSettings() {
            try {
                Uri uri=AiSettings.ValidateUrl(url.Text.Trim());
                if (enabled.Checked && model.SelectedItem == null) throw new ArgumentException("Connect and select a model first.");
                if (!uri.IsLoopback && uri.Scheme != "https" && token.Text.Length > 0)
                    throw new ArgumentException("Use HTTPS for remote bearer tokens.");
                new AiSettings { enabled=enabled.Checked, speak=speak.Checked, url=url.Text.Trim().TrimEnd('/'),
                    model=Convert.ToString(model.SelectedItem), token=AiSettings.Protect(token.Text) }.Save();
                DialogResult=DialogResult.OK; Close();
            } catch (Exception ex) { message.Text=ex.Message; }
        }
        private void RefreshModels() {
            if (IsDisposed || Disposing) return;
            string server=url.Text.Trim().TrimEnd('/');
            string bearer=token.Text;
            try {
                AiSettings.ValidateUrl(server);
                int requestGeneration=++generation;
                test.Enabled=false; message.Text="Loading models...";
                Task.Factory.StartNew(() => {
                    try { return new KeyValuePair<string[],string>(OllamaModels.Discover(server,bearer), null); }
                    catch (Exception ex) { return new KeyValuePair<string[],string>(null, ex.Message); }
                }).ContinueWith(t => {
                    try {
                        if (IsDisposed || !IsHandleCreated) return;
                        BeginInvoke((Action)(() => {
                            if (requestGeneration != generation) return;
                            test.Enabled=true;
                            var result=t.Result;
                            if (result.Key == null) {
                                message.Text="Connection failed. Saved selection retained. "+result.Value;
                                return;
                            }
                            string selected=model.SelectedItem as string;
                            model.BeginUpdate();
                            try {
                                model.Items.Clear();
                                model.Items.AddRange(result.Key);
                                if (selected != null && model.Items.Contains(selected)) model.SelectedItem=selected;
                                else if (model.Items.Count > 0) model.SelectedIndex=0;
                            } finally { model.EndUpdate(); }
                            message.Text=result.Key.Length == 0 ? "Connected. No chat models found." :
                                "Connected. "+result.Key.Length+" chat model(s) available.";
                        }));
                    } catch (InvalidOperationException) { /* Window closed during request. */ }
                });
            } catch (Exception ex) { message.Text=ex.Message; test.Enabled=true; }
        }
    }
}
