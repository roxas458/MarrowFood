using System;
namespace MarrowFood.Core
{
    public enum DrinkKind { Water, Juice, Milk }
    public readonly struct PackageDefinition
    {
        public readonly double CapacityMl, EmptyMassKg, MaxFlowMlPerSecond;
        public readonly Liquid Liquid;
        public PackageDefinition(double capacity, double mass, double flow, Liquid liquid)
        { CapacityMl=capacity; EmptyMassKg=mass; MaxFlowMlPerSecond=flow; Liquid=liquid; }
        public Vessel CreateFull() => new Vessel(CapacityMl, EmptyMassKg, Liquid, CapacityMl);
        public static PackageDefinition For(DrinkKind kind)
        {
            switch(kind)
            {
                case DrinkKind.Water: return new PackageDefinition(500,.035,120,Liquid.Water);
                case DrinkKind.Juice: return new PackageDefinition(330,.025,85,Liquid.Juice);
                case DrinkKind.Milk: return new PackageDefinition(1000,.045,150,Liquid.Milk);
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
    public sealed class CapLatch
    {
        public const double OpenStop=105, ClosedStop=0, SwitchAngle=52.5;
        public bool IsHeld { get; private set; }
        public double TargetDegrees { get; private set; }
        public bool Update(double angle, bool held)
        {
            Check.NonNegative(angle,nameof(angle));
            bool changed=held!=IsHeld;
            if(IsHeld && !held) TargetDegrees=angle>=SwitchAngle?OpenStop:ClosedStop;
            IsHeld=held;
            return changed;
        }
        public void Reset() { IsHeld=false; TargetDegrees=ClosedStop; }
    }
    public static class PackageFlow
    {
        public static double Request(Vessel vessel, PackageDefinition definition, bool open, double upDot, double dt)
            => Math.Min(vessel.VolumeMl, Flow.RequestedMl(open,upDot,definition.MaxFlowMlPerSecond,dt));
    }
}