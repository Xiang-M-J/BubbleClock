using System;
using System.Configuration;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace TextShine
{
    public partial class Setting : Window
    {
        private readonly ClockPreferences preferences;

        public Setting(ClockPreferences preferences)
        {
            this.preferences = preferences;
            InitializeComponent();
            PaletteBox.SelectedIndex = Math.Max(0, Math.Min(3, preferences.Palette));
            DensitySlider.Value = preferences.Density;
            AnimateBox.IsChecked = preferences.Animate;
            TopmostBox.IsChecked = preferences.AlwaysOnTop;
            DateBox.IsChecked = preferences.ShowDate;
            TwelveBox.IsChecked = preferences.TwelveHour;
            BackgroundBox.Text = preferences.Background;
            BorderBox.Text = preferences.Border;
            TitleBox.Text = preferences.TitleColor;
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            // Reset the draft only; Cancel never changes the saved preferences.
            PaletteBox.SelectedIndex = 0;
            DensitySlider.Value = 72;
            AnimateBox.IsChecked = true;
            TopmostBox.IsChecked = false;
            DateBox.IsChecked = true;
            TwelveBox.IsChecked = false;
            BackgroundBox.Text = "#111D30";
            BorderBox.Text = "#314761";
            TitleBox.Text = "#E8EFFA";
            HintLabel.Text = "";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            Color color;
            if (!ClockPreferences.TryHex(BackgroundBox.Text, out color) ||
                !ClockPreferences.TryHex(BorderBox.Text, out color) ||
                !ClockPreferences.TryHex(TitleBox.Text, out color))
            {
                HintLabel.Text = "颜色格式不正确，请输入 #RRGGBB 或 #AARRGGBB。";
                return;
            }

            preferences.Palette = PaletteBox.SelectedIndex;
            preferences.Density = (int)DensitySlider.Value;
            preferences.Animate = AnimateBox.IsChecked == true;
            preferences.AlwaysOnTop = TopmostBox.IsChecked == true;
            preferences.ShowDate = DateBox.IsChecked == true;
            preferences.TwelveHour = TwelveBox.IsChecked == true;
            preferences.Background = BackgroundBox.Text.Trim();
            preferences.Border = BorderBox.Text.Trim();
            preferences.TitleColor = TitleBox.Text.Trim();

            try
            {
                preferences.Save();
            }
            catch (ConfigurationErrorsException)
            {
                MessageBox.Show(this, "设置已在本次运行中生效，但未能写入本地配置。",
                    "BubbleClock", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            DialogResult = true;
        }
    }

    // Native .NET user settings; no third-party package or external config format.
    public sealed class ClockPreferences : ApplicationSettingsBase
    {
        [UserScopedSetting, DefaultSettingValue("72")]
        public int Density { get { return (int)this["Density"]; } set { this["Density"] = value; } }
        [UserScopedSetting, DefaultSettingValue("0")]
        public int Palette { get { return (int)this["Palette"]; } set { this["Palette"] = value; } }
        [UserScopedSetting, DefaultSettingValue("True")]
        public bool Animate { get { return (bool)this["Animate"]; } set { this["Animate"] = value; } }
        [UserScopedSetting, DefaultSettingValue("False")]
        public bool AlwaysOnTop { get { return (bool)this["AlwaysOnTop"]; } set { this["AlwaysOnTop"] = value; } }
        [UserScopedSetting, DefaultSettingValue("True")]
        public bool ShowDate { get { return (bool)this["ShowDate"]; } set { this["ShowDate"] = value; } }
        [UserScopedSetting, DefaultSettingValue("False")]
        public bool TwelveHour { get { return (bool)this["TwelveHour"]; } set { this["TwelveHour"] = value; } }
        [UserScopedSetting, DefaultSettingValue("#111D30")]
        public string Background { get { return (string)this["Background"]; } set { this["Background"] = value; } }
        [UserScopedSetting, DefaultSettingValue("#314761")]
        public string Border { get { return (string)this["Border"]; } set { this["Border"] = value; } }
        [UserScopedSetting, DefaultSettingValue("#E8EFFA")]
        public string TitleColor { get { return (string)this["TitleColor"]; } set { this["TitleColor"] = value; } }

        public static bool TryHex(string input, out Color color)
        {
            color = Colors.Transparent;
            string value = (input ?? "").Trim();
            uint number;
            if ((value.Length != 7 && value.Length != 9) || value[0] != '#' ||
                !uint.TryParse(value.Substring(1), NumberStyles.AllowHexSpecifier,
                    CultureInfo.InvariantCulture, out number))
                return false;
            if (value.Length == 7)
                number |= 0xFF000000;
            color = Color.FromArgb((byte)(number >> 24), (byte)(number >> 16),
                (byte)(number >> 8), (byte)number);
            return true;
        }

        public static SolidColorBrush BrushFromHex(string value, string fallback)
        {
            Color color;
            if (!TryHex(value, out color))
                TryHex(fallback, out color);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
