using System.Windows;

namespace TextShine
{
    // Value-only state: no UI elements, brushes or animation clocks per particle.
    internal struct Particle
    {
        public Point From;
        public Point Target;
        public double Radius;
        public double Phase;
        public double Speed;
        public int ColorIndex;
    }
}
