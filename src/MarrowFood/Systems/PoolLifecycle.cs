using System;
using HarmonyLib;
using Il2CppSLZ.Marrow.Pool;
using MarrowFood.Components;
using UnityEngine;
namespace MarrowFood.Systems
{
    internal static class PoolLifecycle
    {
        internal static bool Installed {get;private set;}
        internal static bool Install(global::HarmonyLib.Harmony harmony)
        {
            var spawn=AccessTools.Method(typeof(Poolee),"OnSpawnEvent",Type.EmptyTypes);
            var despawn=AccessTools.Method(typeof(Poolee),"OnDespawnEvent",Type.EmptyTypes);
            if(spawn==null||despawn==null)return false;
            var spawnHook=new HarmonyMethod(typeof(PoolLifecycle),nameof(Spawned));
            var despawnHook=new HarmonyMethod(typeof(PoolLifecycle),nameof(Despawned));
            try
            {
                harmony.Patch(spawn,postfix:spawnHook);
                harmony.Patch(despawn,prefix:despawnHook);
                Installed=true;return true;
            }
            catch(Exception)
            {
                harmony.Unpatch(spawn,HarmonyPatchType.Postfix,harmony.Id);
                harmony.Unpatch(despawn,HarmonyPatchType.Prefix,harmony.Id);
                Installed=false;return false;
            }
        }
        private static void Spawned(Poolee __instance)
        {
            if(__instance==null)return;
            var root=__instance.gameObject;
            if(root.transform.Find("MF_Food_v1")!=null)
            {
                var c=root.GetComponent<EdibleItem>();
                if(c==null)c=root.AddComponent<EdibleItem>();
                if(c.Prepare())c.OnFreshSpawn();
            }
            else if(root.transform.Find("MF_Drink_v1")!=null)
            {
                var c=root.GetComponent<DrinkContainer>();
                if(c==null)c=root.AddComponent<DrinkContainer>();
                if(c.Prepare())c.OnFreshSpawn();
            }
            else if(root.transform.Find("MF_Glass_v1")!=null)
            {
                var c=root.GetComponent<GlassReceiver>();
                if(c==null)c=root.AddComponent<GlassReceiver>();
                if(c.Prepare())c.OnFreshSpawn();
            }
        }
        private static void Despawned(Poolee __instance)
        {
            if(__instance==null)return;
            var root=__instance.gameObject;
            var drink=root.GetComponent<DrinkContainer>();if(drink!=null)RuntimeScheduler.Remove(drink);
            var glass=root.GetComponent<GlassReceiver>();if(glass!=null)RuntimeScheduler.Remove(glass);
        }
        internal static bool TryDespawn(GameObject root)
        {
            var poolee=root.GetComponent<Poolee>();
            if(poolee==null||poolee.IsInPool)return false;
            poolee.Despawn();return true;
        }
    }
}