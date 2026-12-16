using System;
using System.Collections.Generic;
namespace MarrowFood.Core
{
    // Stable slots: additions during a tick wait until the next tick,
    // removal never shifts an entry currently being iterated.
    public sealed class ActiveRegistry<T> where T:class
    {
        private readonly List<T?> slots=new List<T?>(32);
        public int Count => slots.Count;
        public T? At(int i) => slots[i];
        public void Add(T value)
        {
            if(value==null) throw new ArgumentNullException(nameof(value));
            for(int i=0;i<slots.Count;i++) if(ReferenceEquals(slots[i],value)) return;
            slots.Add(value);
        }
        public void Remove(T value)
        {
            for(int i=0;i<slots.Count;i++) if(ReferenceEquals(slots[i],value)) slots[i]=null;
        }
        public void Compact()
        {
            int w=0;
            for(int r=0;r<slots.Count;r++)
            {
                var value=slots[r];
                if(value!=null) slots[w++]=value;
            }
            if(w<slots.Count) slots.RemoveRange(w,slots.Count-w);
        }
    }
    public static class RuntimePolicy
    {
        public const double StepSeconds=.05, MaxDelta=.15;
        public const int RayBudget=192, RaysPerSegment=4;
        public static double ClampDelta(double dt)=>Math.Min(MaxDelta,Check.NonNegative(dt,nameof(dt)));
        public static bool NeedsCupWork(bool held,bool sleeping,double volume,bool settling,bool spilling)
            => volume>0 && (held||!sleeping||settling||spilling);
        public static bool NeedsPackageWork(bool held,bool sleeping,bool open,bool spilling,bool latchMoving)
            => held||!sleeping||latchMoving||(open&&spilling);
    }
    public sealed class QueryBudget
    {
        public int Remaining {get;private set;}
        public int Used {get;private set;}
        public void Reset(int limit)
        { if(limit<0) throw new ArgumentOutOfRangeException(nameof(limit)); Remaining=limit; Used=0; }
        public bool TrySpend()
        { if(Remaining==0)return false; Remaining--; Used++; return true; }
    }
}