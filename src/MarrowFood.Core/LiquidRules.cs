using System;
namespace MarrowFood.Core
{
    public readonly struct TransferResult
    {
        public readonly double RemovedMl, ReceivedMl, SpilledMl, DrunkMl;
        public TransferResult(double removed,double received,double spilled,double drunk)
        { RemovedMl=removed; ReceivedMl=received; SpilledMl=spilled; DrunkMl=drunk; }
    }
    public static class LiquidRules
    {
        public static TransferResult Transfer(Vessel source,Vessel? target,double requested,bool drinking=false)
        {
            Check.NonNegative(requested,nameof(requested));
            if(ReferenceEquals(source,target)) return default;
            double removed=source.Drain(requested);
            if(drinking) return new TransferResult(removed,0,0,removed);
            double accepted=target?.Receive(source.Contents,removed)??0;
            return new TransferResult(removed,accepted,removed-accepted,0);
        }
        // Approximate free-surface threshold for a cylindrical vessel.
        // At horizontal or inverted orientation, any remaining liquid may drain.
        public static double SpillThreshold(double upDot,double radiusToHeight)
        {
            Check.NonNegative(radiusToHeight,nameof(radiusToHeight));
            if(double.IsNaN(upDot)||double.IsInfinity(upDot)||upDot < -1 || upDot > 1)
                throw new ArgumentOutOfRangeException(nameof(upDot));
            if(upDot<=0) return 0;
            double tangent=Math.Sqrt(Math.Max(0,1-upDot*upDot))/upDot;
            return Math.Max(0,1-radiusToHeight*tangent);
        }
        public static double CupRequest(Vessel source,double upDot,double radiusToHeight,double maxRate,double dt)
        {
            Check.NonNegative(maxRate,nameof(maxRate)); Check.NonNegative(dt,nameof(dt));
            double excess=Math.Max(0,source.VolumeMl-source.CapacityMl*SpillThreshold(upDot,radiusToHeight));
            double slope=Math.Sqrt(Math.Max(0,1-upDot*upDot));
            if(upDot<0) slope=1;
            return Math.Min(excess,maxRate*slope*dt);
        }
        public static double SipRequest(Vessel source,bool held,bool nearMouth,double upDot,double dt)
        {
            Check.NonNegative(dt,nameof(dt));
            if(double.IsNaN(upDot)||double.IsInfinity(upDot)||upDot < -1 || upDot > 1)
                throw new ArgumentOutOfRangeException(nameof(upDot));
            if(!held||!nearMouth||upDot>.65) return 0;
            return Math.Min(source.VolumeMl,45*dt);
        }
    }
}