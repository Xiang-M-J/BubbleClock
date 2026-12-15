using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace TextShine
{
    /// <summary>A single drawing surface for the entire clock, in logical DIPs.</summary>
    public sealed class ParticleSystem : FrameworkElement
    {
        private const int MaxDensity = 120;
        private const double TransitionSeconds = 0.42;
        private readonly Particle[,] particles = new Particle[6, MaxDensity];
        private readonly Point[][] glyphs = new Point[10][];
        private readonly char[] digits = new char[6];
        private readonly double[] changedAt = new double[6];
        private readonly SolidColorBrush[][] palettes =
        {
            MakePalette(0x66D9E8, 0x86F4CB, 0x64A9FF, 0xB7B6FF, 0xE2FCFF),
            MakePalette(0xFFAB91, 0xFFD19A, 0xF58DAE, 0xFFE9D2, 0xFF786F),
            MakePalette(0x8898FF, 0xC5A3FF, 0x75B8FF, 0xEDF0FF, 0xE4BBFF),
            MakePalette(0xFFADB8, 0xB7E9FF, 0xCBFFB5, 0xF8DBFF, 0xFFF3AA)
        };
        private readonly Particle[] separators = new Particle[32];
        private int density = 72;
        private int palette;
        private bool animate = true;
        private bool hasTime;
        private double frameTime;

        public ParticleSystem()
        {
            var random = new Random(2026);
            for (int digit = 0; digit < 6; digit++)
                for (int i = 0; i < MaxDensity; i++)
                    particles[digit, i] = NewParticle(random);

            for (int i = 0; i < separators.Length; i++)
            {
                var p = NewParticle(random);
                int group = i / 16;
                int dot = (i / 8) % 2;
                double angle = random.NextDouble() * Math.PI * 2;
                double radius = Math.Sqrt(random.NextDouble()) * 4.5;
                p.Target = new Point(196 + group * 200 + Math.Cos(angle) * radius,
                    51 + dot * 37 + Math.Sin(angle) * radius);
                separators[i] = p;
            }
        }

        private static Particle NewParticle(Random random)
        {
            return new Particle
            {
                Radius = 0.95 + random.NextDouble() * 0.95,
                Phase = random.NextDouble() * 2 * Math.PI,
                Speed = 1.8 + random.NextDouble() * 2.2,
                ColorIndex = random.Next(5)
            };
        }

        private static SolidColorBrush[] MakePalette(params int[] colors)
        {
            var result = new SolidColorBrush[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                int c = colors[i];
                var brush = new SolidColorBrush(Color.FromRgb(
                    (byte)(c >> 16), (byte)(c >> 8), (byte)c));
                brush.Freeze();
                result[i] = brush;
            }
            return result;
        }

        // Lazily sample each of the ten glyphs once. No geometry work in OnRender.
        private Point[] GetGlyph(int digit)
        {
            if (glyphs[digit] != null)
                return glyphs[digit];

            var text = new FormattedText(digit.ToString(CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal,
                    FontWeights.SemiBold, FontStretches.Normal),
                110, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            Geometry geometry = text.BuildGeometry(new Point(0, 0)).GetFlattenedPathGeometry();
            Rect bounds = geometry.Bounds;
            var points = new List<Point>();
            for (double y = bounds.Top + 1; y < bounds.Bottom; y += 2.4)
                for (double x = bounds.Left + 1; x < bounds.Right; x += 2.4)
                    if (geometry.FillContains(new Point(x, y), 0.25, ToleranceType.Absolute))
                        points.Add(new Point(x - bounds.Left - bounds.Width / 2,
                            y - bounds.Top - bounds.Height / 2));

            // Fixed grid traversal and shuffle make sampling bounded and reproducible.
            var random = new Random(100 + digit);
            for (int i = points.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Point temp = points[i];
                points[i] = points[j];
                points[j] = temp;
            }
            if (points.Count == 0)
                points.Add(new Point(0, 0));
            glyphs[digit] = points.ToArray();
            return glyphs[digit];
        }

        public void Configure(int count, int theme, bool animation)
        {
            density = Math.Max(24, Math.Min(MaxDensity, count));
            palette = Math.Max(0, Math.Min(palettes.Length - 1, theme));
            if (!animation)
                for (int i = 0; i < changedAt.Length; i++)
                    changedAt[i] = frameTime - TransitionSeconds;
            animate = animation;
            InvalidateVisual();
        }

        public void SetTime(string value, double now)
        {
            frameTime = now;
            for (int d = 0; d < 6; d++)
            {
                if (digits[d] == value[d])
                    continue;

                var points = GetGlyph(value[d] - '0');
                double centerX = 54 + d * 82 + (d / 2) * 36;
                double progress = Progress(now, changedAt[d]);
                for (int i = 0; i < MaxDensity; i++)
                {
                    Particle p = particles[d, i];
                    Point offset = points[(i + d * 13) % points.Length];
                    Point target = new Point(centerX + offset.X, 69 + offset.Y);
                    p.From = hasTime && animate ? Interpolate(p.From, p.Target, progress) : target;
                    p.Target = target;
                    particles[d, i] = p;
                }
                digits[d] = value[d];
                changedAt[d] = now;
            }
            hasTime = true;
            InvalidateVisual();
        }

        public void Advance(double now)
        {
            frameTime = now;
            if (animate)
                InvalidateVisual();
        }

        private static double Progress(double now, double start)
        {
            double t = Math.Max(0, Math.Min(1, (now - start) / TransitionSeconds));
            return t * t * (3 - 2 * t);
        }

        private static Point Interpolate(Point from, Point to, double t)
        {
            return new Point(from.X + (to.X - from.X) * t,
                from.Y + (to.Y - from.Y) * t);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            if (!hasTime)
                return;

            var brushes = palettes[palette];
            for (int d = 0; d < 6; d++)
            {
                double t = animate ? Progress(frameTime, changedAt[d]) : 1;
                for (int i = 0; i < density; i++)
                {
                    Particle p = particles[d, i];
                    Point center = Interpolate(p.From, p.Target, t);
                    DrawParticle(dc, brushes, p, center);
                }
            }
            foreach (Particle p in separators)
                DrawParticle(dc, brushes, p, p.Target);
        }

        private void DrawParticle(DrawingContext dc, SolidColorBrush[] brushes,
            Particle p, Point center)
        {
            double pulse = animate ? 0.82 + 0.32 * Math.Sin(frameTime * p.Speed + p.Phase) : 1;
            double radius = p.Radius * pulse;
            dc.DrawEllipse(brushes[p.ColorIndex], null, center, radius, radius);
        }
    }
}
