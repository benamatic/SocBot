using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace SocBot.Launcher
{
    public class CommandEntry
    {
        public string id { get; set; }
        public string name { get; set; }
        public string script { get; set; }
        public string[] phrases { get; set; }
        public override string ToString() { return String.IsNullOrWhiteSpace(name) ? id : name; }
    }
    public class CommandManifest
    {
        public List<CommandEntry> commands { get; set; }
    }
    public static class AutomationStore
    {
        public static string DirectoryPath {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SocBot", "automation"); }
        }
        public static string Scripts { get { return Path.Combine(DirectoryPath, "scripts"); } }
        public static string Manifest { get { return Path.Combine(DirectoryPath, "config", "commands.json"); } }
        public static void Initialize(string root)
        {
            Directory.CreateDirectory(Scripts);
            Directory.CreateDirectory(Path.GetDirectoryName(Manifest));
            if (File.Exists(Manifest)) return;
            foreach (var file in Directory.GetFiles(Path.Combine(root, "scripts"), "*.ps1")) {
                string target = Path.Combine(Scripts, Path.GetFileName(file));
                if (!File.Exists(target)) {
                    try { File.Copy(file, target, false); }
                    catch (IOException) { if (!File.Exists(target)) throw; }
                }
            }
            string temp = Manifest + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                File.Copy(Path.Combine(root, "config", "commands.json"), temp, false);
                try { File.Move(temp, Manifest); }
                catch (IOException) { if (!File.Exists(Manifest)) throw; }
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        public static CommandManifest Read()
        {
            return new JavaScriptSerializer().Deserialize<CommandManifest>(File.ReadAllText(Manifest));
        }
        public static void Write(CommandManifest manifest)
        {
            string temp = Manifest + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                File.WriteAllText(temp, new JavaScriptSerializer().Serialize(manifest), new System.Text.UTF8Encoding(false));
                File.Replace(temp, Manifest, null);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        public static string Normalize(string phrase)
        {
            return Regex.Replace(Regex.Replace(phrase.ToLowerInvariant(), "[^a-z0-9 ]", " "), @"\s+", " ").Trim();
        }
    }
    public sealed class ScriptManager : Window
    {
        private readonly string root;
        private ListBox list;
        private TextBox nameBox, keywordsBox, fileBox;
        private TextBlock message;
        private CommandEntry editing;
        private string sourceFile;
        private bool refreshing;

        public ScriptManager(string root)
        {
            this.root = root;
            Title="SocBot - Manage scripts";
            Width=760; Height=460; MinWidth=620; MinHeight=380;
            Background=Theme.Brush(Theme.Background); Foreground=Theme.Brush(Theme.Text);
            Theme.StyleWindow(this);
            FontFamily=new System.Windows.Media.FontFamily("Segoe UI"); FontSize=14;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            var outer = new DockPanel { Margin=new Thickness(16) };
            var heading = new TextBlock { Text="Manage scripts", FontSize=24, Margin=new Thickness(0,0,0,12) };
            DockPanel.SetDock(heading, Dock.Top); outer.Children.Add(heading);
            message = new TextBlock { TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,10,0,0) };
            DockPanel.SetDock(message, Dock.Bottom); outer.Children.Add(message);
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(220) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1, GridUnitType.Star) });
            outer.Children.Add(grid);
            var left = new DockPanel { Margin=new Thickness(0,0,16,0) };
            Grid.SetColumn(left,0); grid.Children.Add(left);
            var add = new Button { Content="+ Add script", Margin=new Thickness(0,8,0,0) };
            add.Click += (s,e) => NewEntry();
            DockPanel.SetDock(add, Dock.Bottom); left.Children.Add(add);
            list = new ListBox();
            list.SelectionChanged += (s,e) => { if (!refreshing && list.SelectedItem is CommandEntry) SelectEntry((CommandEntry)list.SelectedItem); };
            left.Children.Add(list);
            var right = new StackPanel();
            Grid.SetColumn(right,1); grid.Children.Add(right);
            right.Children.Add(new TextBlock { Text="Name" });
            nameBox = new TextBox { Margin=new Thickness(0,4,0,10) }; right.Children.Add(nameBox);
            right.Children.Add(new TextBlock { Text="PowerShell script" });
            var fileRow = new DockPanel { Margin=new Thickness(0,4,0,10) };
            var browse = new Button { Content="Browse...", Padding=new Thickness(8,2,8,2), Margin=new Thickness(6,0,0,0) };
            browse.Click += (s,e) => Browse();
            DockPanel.SetDock(browse,Dock.Right); fileRow.Children.Add(browse);
            fileBox = new TextBox { IsReadOnly=true }; fileRow.Children.Add(fileBox); right.Children.Add(fileRow);
            right.Children.Add(new TextBlock { Text="Keywords (one per line)" });
            keywordsBox = new TextBox { AcceptsReturn=true, VerticalScrollBarVisibility=ScrollBarVisibility.Auto, Height=90, Margin=new Thickness(0,4,0,10) };
            right.Children.Add(keywordsBox);
            var buttons = new StackPanel { Orientation=Orientation.Horizontal };
            var save = new Button { Content="Save", Width=90, Margin=new Thickness(0,0,8,0) };
            save.Click += (s,e) => SaveEntry(); buttons.Children.Add(save);
            var remove = new Button { Content="Remove", Width=90 };
            remove.Click += (s,e) => RemoveEntry(); buttons.Children.Add(remove);
            right.Children.Add(buttons);
            Content=outer;
            try { AutomationStore.Initialize(root); RefreshList(null); }
            catch (Exception ex) { message.Text="Could not load scripts: " + ex.Message; }
        }
        private void RefreshList(string selectedId)
        {
            var manifest = AutomationStore.Read();
            refreshing=true;
            try {
                list.ItemsSource=manifest.commands;
                list.SelectedItem=manifest.commands.FirstOrDefault(c => c.id == selectedId);
            } finally { refreshing=false; }
            if (list.SelectedItem is CommandEntry) SelectEntry((CommandEntry)list.SelectedItem);
            else NewEntry();
        }
        private void NewEntry()
        {
            refreshing=true; list.SelectedIndex=-1; refreshing=false;
            editing=null; sourceFile=null;
            nameBox.Text=""; fileBox.Text=""; keywordsBox.Text=""; message.Text="";
            nameBox.Focus();
        }
        private void SelectEntry(CommandEntry entry)
        {
            editing=entry; sourceFile=null;
            nameBox.Text=entry.name ?? entry.id;
            fileBox.Text=entry.script;
            keywordsBox.Text=String.Join(Environment.NewLine, entry.phrases ?? new string[0]);
            message.Text="";
        }
        private void Browse()
        {
            var dialog = new OpenFileDialog { Filter="PowerShell scripts (*.ps1)|*.ps1", CheckFileExists=true };
            if (dialog.ShowDialog(this) == true) { sourceFile=dialog.FileName; fileBox.Text=sourceFile; }
        }
        private void SaveEntry()
        {
            try {
                string name=nameBox.Text.Trim();
                if (name.Length == 0) throw new Exception("Enter a name.");
                if (editing == null && sourceFile == null) throw new Exception("Choose a PowerShell script.");
                var phrases=keywordsBox.Text.Split(new char[] {'\r','\n'}, StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => AutomationStore.Normalize(p)).Where(p => p.Length > 0).Distinct().ToArray();
                if (phrases.Length == 0) throw new Exception("Enter at least one keyword.");
                var manifest=AutomationStore.Read();
                string id=editing == null ? Guid.NewGuid().ToString("N") : editing.id;
                var others=manifest.commands.Where(c => c.id != id).SelectMany(c => c.phrases ?? new string[0])
                    .Select(AutomationStore.Normalize).ToHashSetCompat();
                string duplicate=phrases.FirstOrDefault(p => others.Contains(p));
                if (duplicate != null) throw new Exception("Keyword already used: " + duplicate);
                string script=editing == null ? null : editing.script;
                if (sourceFile != null) {
                    script=Guid.NewGuid().ToString("N") + "-" + Path.GetFileName(sourceFile);
                    File.Copy(sourceFile, Path.Combine(AutomationStore.Scripts, script), false);
                }
                var entry=new CommandEntry { id=id, name=name, script=script, phrases=phrases };
                int index=manifest.commands.FindIndex(c => c.id == id);
                if (index < 0) manifest.commands.Add(entry); else manifest.commands[index]=entry;
                AutomationStore.Write(manifest);
                RefreshList(id);
                message.Text="Saved. SocBot will pick up the changes automatically.";
            } catch (Exception ex) { message.Text="Could not save: " + ex.Message; }
        }
        private void RemoveEntry()
        {
            if (editing == null) return;
            if (MessageBox.Show(this, "Remove this command?", "SocBot", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            try {
                var manifest=AutomationStore.Read();
                manifest.commands.RemoveAll(c => c.id == editing.id);
                AutomationStore.Write(manifest);
                RefreshList(null);
                message.Text="Command removed.";
            } catch (Exception ex) { message.Text="Could not remove: " + ex.Message; }
        }
    }
    internal static class SetHelpers
    {
        public static HashSet<string> ToHashSetCompat(this IEnumerable<string> values) { return new HashSet<string>(values); }
    }
}
