using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace TextShine
{
    public partial class MainWindow : Window
    {
        private readonly ClockPreferences preferences = new ClockPreferences();
        private readonly Stopwatch animationClock = Stopwatch.StartNew();
        private readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        private DateTime lastDisplayed = DateTime.MinValue;

        public MainWindow()
        {
            InitializeComponent();
            timer.Tick += Timer_Tick;
            Loaded += (sender, args) =>
            {
                ApplyPreferences();
                RefreshClock(true);
                if (WindowState != WindowState.Minimized)
                    timer.Start();
            };
            StateChanged += (sender, args) =>
            {
                if (WindowState == WindowState.Minimized)
                    timer.Stop();
                else if (IsLoaded)
                {
                    RefreshClock(true);
                    timer.Start();
                }
            };
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            RefreshClock(false);
        }

        private void RefreshClock(bool force)
        {
            DateTime now = DateTime.Now;
            double elapsed = animationClock.Elapsed.TotalSeconds;
            if (force || (now.Ticks / TimeSpan.TicksPerSecond !=
                          lastDisplayed.Ticks / TimeSpan.TicksPerSecond))
            {
                ClockParticles.SetTime(now.ToString(preferences.TwelveHour ? "hhmmss" : "HHmmss",
                    CultureInfo.InvariantCulture), elapsed);
                ModeLabel.Text = preferences.TwelveHour
                    ? "LOCAL TIME · " + now.ToString("tt", CultureInfo.InvariantCulture)
                    : "LOCAL TIME · 24H";
                if (force || now.Date != lastDisplayed.Date)
                    DateLabel.Text = now.ToString("yyyy年M月d日  dddd", CultureInfo.GetCultureInfo("zh-CN"));
                lastDisplayed = now;
            }

            ClockParticles.Advance(elapsed);
            // Static mode schedules the next wall-clock second instead of a frame loop.
            if (!preferences.Animate)
                timer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, 1000 - now.Millisecond));
        }

        private void ApplyPreferences()
        {
            Topmost = preferences.AlwaysOnTop;
            DateLabel.Visibility = preferences.ShowDate ? Visibility.Visible : Visibility.Collapsed;
            ClockCard.Background = ClockPreferences.BrushFromHex(preferences.Background, "#111D30");
            ClockCard.BorderBrush = ClockPreferences.BrushFromHex(preferences.Border, "#314761");
            BrandLabel.Foreground = ClockPreferences.BrushFromHex(preferences.TitleColor, "#E8EFFA");
            ClockParticles.Configure(preferences.Density, preferences.Palette, preferences.Animate);
            StatusLabel.Text = preferences.Animate ? "动态 · 30 FPS 目标" : "静态 · 每秒更新";
            timer.Interval = TimeSpan.FromMilliseconds(preferences.Animate ? 1000.0 / 30 : 1000);
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Setting(preferences) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                ApplyPreferences();
                RefreshClock(true);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            timer.Stop();
            timer.Tick -= Timer_Tick;
            base.OnClosed(e);
        }
    }
}
