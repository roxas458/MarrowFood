using System;
using MarrowFood.Components;
using MarrowFood.Core;
using UnityEngine;
namespace MarrowFood.Systems
{
    internal static class RuntimeScheduler
    {
        private static readonly ActiveRegistry<DrinkContainer> drinks=new ActiveRegistry<DrinkContainer>();
        private static readonly ActiveRegistry<GlassReceiver> glasses=new ActiveRegistry<GlassReceiver>();
        internal static readonly QueryBudget Queries=new QueryBudget();
        private static int drinkCursor, glassCursor;
        private static bool glassFirst;
        internal static int Count=>drinks.Count+glasses.Count;
        internal static void Add(DrinkContainer item)=>drinks.Add(item);
        internal static void Add(GlassReceiver item)=>glasses.Add(item);
        internal static void Remove(DrinkContainer item)=>drinks.Remove(item);
        internal static void Remove(GlassReceiver item)=>glasses.Remove(item);
        internal static void Tick(GameObject left,GameObject right,Transform head,float now,float dt)
        {
            Queries.Reset(RuntimePolicy.RayBudget);
            int dn=drinks.Count,gn=glasses.Count;
            if(glassFirst){TickGlasses(gn,left,right,head,now,dt);TickDrinks(dn,left,right,dt);}
            else {TickDrinks(dn,left,right,dt);TickGlasses(gn,left,right,head,now,dt);}
            glassFirst=!glassFirst;
            drinks.Compact();glasses.Compact();
        }
        private static void TickDrinks(int n,GameObject left,GameObject right,float dt)
        {
            if(n==0){drinkCursor=0;return;}
            int start=drinkCursor%n;
            for(int j=0;j<n;j++)
            {
                var item=drinks.At((start+j)%n);
                if(item==null){if(!ReferenceEquals(item,null))drinks.Remove(item);continue;}
                if(!item.isActiveAndEnabled){drinks.Remove(item);continue;}
                item.Tick(left,right,dt);
            }
            drinkCursor=(start+1)%n;
        }
        private static void TickGlasses(int n,GameObject left,GameObject right,Transform head,float now,float dt)
        {
            if(n==0){glassCursor=0;return;}
            int start=glassCursor%n;
            for(int j=0;j<n;j++)
            {
                var item=glasses.At((start+j)%n);
                if(item==null){if(!ReferenceEquals(item,null))glasses.Remove(item);continue;}
                if(!item.isActiveAndEnabled){glasses.Remove(item);continue;}
                item.Tick(left,right,head,now,dt);
            }
            glassCursor=(start+1)%n;
        }
    }
}