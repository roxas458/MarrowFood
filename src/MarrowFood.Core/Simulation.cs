using System;

namespace MarrowFood.Core
{
    internal static class Check
    {
        public static double NonNegative(double x, string name)
        {
            if (double.IsNaN(x) || double.IsInfinity(x) || x < 0)
                throw new ArgumentOutOfRangeException(name);
            return x;
        }
        public static double Unit(double x, string name)
        {
            NonNegative(x, name);
            if (x > 1) throw new ArgumentOutOfRangeException(name);
            return x;
        }
    }

    // Linear color components; conversion to display color belongs to the renderer.
    public readonly struct Liquid
    {
        public readonly double R, G, B, DensityKgPerL;
        public Liquid(double r, double g, double b, double density)
        {
            R = Check.Unit(r, nameof(r));
            G = Check.Unit(g, nameof(g));
            B = Check.Unit(b, nameof(b));
            DensityKgPerL = Check.NonNegative(density, nameof(density));
            if (density == 0) throw new ArgumentOutOfRangeException(nameof(density));
        }
        public static readonly Liquid Water = new Liquid(0.65, 0.85, 1, 0.998);
        public static readonly Liquid Milk = new Liquid(0.95, 0.95, 0.9, 1.03);
        public static readonly Liquid Juice = new Liquid(1, 0.4, 0.05, 1.05);
        internal static Liquid Mix(Liquid a, Liquid b, double t)
        {
            double u = 1 - t;
            return new Liquid(a.R*u+b.R*t, a.G*u+b.G*t, a.B*u+b.B*t,
                a.DensityKgPerL*u+b.DensityKgPerL*t);
        }
    }

    public sealed class Vessel
    {
        public double CapacityMl { get; }
        public double EmptyMassKg { get; }
        public double VolumeMl { get; private set; }
        public Liquid Contents { get; private set; }
        public double Fill => VolumeMl / CapacityMl;
        public double MassKg => EmptyMassKg + VolumeMl * Contents.DensityKgPerL / 1000;
        public Vessel(double capacityMl, double emptyMassKg, Liquid initial, double initialMl = 0)
        {
            CapacityMl = Check.NonNegative(capacityMl, nameof(capacityMl));
            if (capacityMl == 0) throw new ArgumentOutOfRangeException(nameof(capacityMl));
            EmptyMassKg = Check.NonNegative(emptyMassKg, nameof(emptyMassKg));
            if (initial.DensityKgPerL <= 0) throw new ArgumentException("Invalid liquid.", nameof(initial));
            Contents = initial;
            VolumeMl = Check.NonNegative(initialMl, nameof(initialMl));
            if (VolumeMl > CapacityMl) throw new ArgumentOutOfRangeException(nameof(initialMl));
        }
        public double Receive(Liquid liquid, double requestedMl)
        {
            Check.NonNegative(requestedMl, nameof(requestedMl));
            if (liquid.DensityKgPerL <= 0) throw new ArgumentException("Invalid liquid.", nameof(liquid));
            double accepted = Math.Min(requestedMl, CapacityMl - VolumeMl);
            if (accepted <= 0) return 0;
            Contents = VolumeMl == 0 ? liquid : Liquid.Mix(Contents, liquid, accepted / (VolumeMl + accepted));
            VolumeMl = Math.Min(CapacityMl, VolumeMl + accepted);
            return accepted;
        }
        public double Drain(double requestedMl)
        {
            Check.NonNegative(requestedMl, nameof(requestedMl));
            double amount = Math.Min(VolumeMl, requestedMl);
            VolumeMl -= amount;
            return amount;
        }
        // Returns overflow, not the transferred amount. No liquid disappears silently.
        public double PourInto(Vessel? receiver, double requestedMl)
        {
            Check.NonNegative(requestedMl, nameof(requestedMl));
            if (ReferenceEquals(this, receiver)) return 0;
            double drained = Drain(requestedMl);
            return drained - (receiver?.Receive(Contents, drained) ?? 0);
        }
    }

    public sealed class CapState
    {
        public bool IsOpen { get; private set; }
        public bool Update(double angleDegrees)
        {
            Check.NonNegative(angleDegrees, nameof(angleDegrees));
            if (angleDegrees >= 30) IsOpen = true;
            else if (angleDegrees <= 10) IsOpen = false;
            return IsOpen;
        }
    }

    public static class Flow
    {
        // Dot product between the outward nozzle axis and world up.
        public static double RequestedMl(bool open, double upDot, double maxMlPerSecond, double dt)
        {
            Check.NonNegative(maxMlPerSecond, nameof(maxMlPerSecond));
            Check.NonNegative(dt, nameof(dt));
            if (double.IsNaN(upDot) || double.IsInfinity(upDot) || upDot < -1 || upDot > 1)
                throw new ArgumentOutOfRangeException(nameof(upDot));
            return open ? Math.Max(0, -upDot) * maxMlPerSecond * dt : 0;
        }
    }

    public sealed class BiteState
    {
        public int Remaining { get; private set; }
        public int Total { get; }
        private bool armed = true;
        private double cooldown;
        public BiteState(int bites)
        {
            if (bites <= 0) throw new ArgumentOutOfRangeException(nameof(bites));
            Total = Remaining = bites;
        }
        public int Stage => Total - Remaining;
        public bool Step(bool held, bool nearMouth, double dt)
        {
            Check.NonNegative(dt, nameof(dt));
            cooldown = Math.Max(0, cooldown - dt);
            if (!nearMouth) armed = true;
            if (!held || !nearMouth || !armed || cooldown > 0 || Remaining == 0) return false;
            Remaining--;
            armed = false;
            cooldown = 0.4;
            return true;
        }
    }
}