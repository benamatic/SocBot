using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace SocBot.Launcher
{
    internal static class Theme
    {
        internal const string Background = "#17191E";
        internal const string Surface = "#22262E";
        internal const string Raised = "#2D323C";
        internal const string Text = "#F2F4F8";
        internal const string Muted = "#B7C0CF";
        internal const string Blue = "#0033A0";
        internal const string Yellow = "#FFD100";
        internal static Brush Brush(string color) { return (Brush)new BrushConverter().ConvertFromString(color); }
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(System.IntPtr hwnd, int attribute, ref int value, int size);
        internal static void DarkTitleBar(System.IntPtr handle)
        {
            try {
                int enabled=1;
                if (DwmSetWindowAttribute(handle,20,ref enabled,4) != 0)
                    DwmSetWindowAttribute(handle,19,ref enabled,4);
            } catch (System.DllNotFoundException) { }
            catch (System.EntryPointNotFoundException) { }
        }
        internal static void StyleWindow(Window window)
        {
            window.SourceInitialized += (s,e) => DarkTitleBar(new WindowInteropHelper(window).Handle);
        }
        internal sealed class MenuColors : Forms.ProfessionalColorTable
        {
            public override Drawing.Color ToolStripDropDownBackground { get { return Drawing.Color.FromArgb(34,38,46); } }
            public override Drawing.Color ImageMarginGradientBegin { get { return ToolStripDropDownBackground; } }
            public override Drawing.Color ImageMarginGradientMiddle { get { return ToolStripDropDownBackground; } }
            public override Drawing.Color ImageMarginGradientEnd { get { return ToolStripDropDownBackground; } }
            public override Drawing.Color MenuItemSelected { get { return Drawing.Color.FromArgb(0,51,160); } }
            public override Drawing.Color MenuItemSelectedGradientBegin { get { return MenuItemSelected; } }
            public override Drawing.Color MenuItemSelectedGradientEnd { get { return MenuItemSelected; } }
            public override Drawing.Color MenuBorder { get { return Drawing.Color.FromArgb(65,73,88); } }
            public override Drawing.Color SeparatorDark { get { return Drawing.Color.FromArgb(65,73,88); } }
            public override Drawing.Color SeparatorLight { get { return ToolStripDropDownBackground; } }
        }
        internal static void Install(Application app)
        {
            const string xaml = @"<ResourceDictionary
 xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <Style TargetType='{x:Type Window}'>
  <Setter Property='Background' Value='#17191E'/><Setter Property='Foreground' Value='#F2F4F8'/>
  <Setter Property='FontFamily' Value='Segoe UI'/><Setter Property='FontSize' Value='14'/>
 </Style>
 <Style TargetType='{x:Type TextBlock}'>
  <Setter Property='Foreground' Value='#F2F4F8'/>
 </Style>
 <Style TargetType='{x:Type Button}'>
  <Setter Property='Foreground' Value='#F2F4F8'/><Setter Property='Background' Value='#2D323C'/>
  <Setter Property='BorderBrush' Value='#414958'/><Setter Property='Padding' Value='14,9'/>
  <Setter Property='Cursor' Value='Hand'/>
  <Setter Property='Template'><Setter.Value>
   <ControlTemplate TargetType='{x:Type Button}'>
    <Border x:Name='edge' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='8' Padding='{TemplateBinding Padding}'>
     <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='edge' Property='Opacity' Value='0.82'/></Trigger>
     <Trigger Property='IsPressed' Value='True'><Setter TargetName='edge' Property='Opacity' Value='0.65'/></Trigger>
     <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='edge' Property='BorderBrush' Value='#FFD100'/></Trigger>
     <Trigger Property='IsEnabled' Value='False'><Setter TargetName='edge' Property='Opacity' Value='0.45'/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate>
  </Setter.Value></Setter>
 </Style>
 <Style TargetType='{x:Type TextBox}'>
  <Setter Property='Background' Value='#22262E'/><Setter Property='Foreground' Value='#F2F4F8'/>
  <Setter Property='CaretBrush' Value='#FFD100'/><Setter Property='BorderBrush' Value='#414958'/>
  <Setter Property='Padding' Value='8,6'/><Setter Property='SelectionBrush' Value='#0033A0'/>
 </Style>
 <Style TargetType='{x:Type ListBox}'>
  <Setter Property='Background' Value='#22262E'/><Setter Property='Foreground' Value='#F2F4F8'/>
  <Setter Property='BorderBrush' Value='#414958'/>
 </Style>
 <Style TargetType='{x:Type ListBoxItem}'>
  <Setter Property='Foreground' Value='#F2F4F8'/><Setter Property='Padding' Value='8,6'/>
  <Style.Triggers><Trigger Property='IsSelected' Value='True'><Setter Property='Background' Value='#0033A0'/><Setter Property='Foreground' Value='White'/></Trigger></Style.Triggers>
 </Style>
</ResourceDictionary>";
            app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(xaml));
        }
    }
}
