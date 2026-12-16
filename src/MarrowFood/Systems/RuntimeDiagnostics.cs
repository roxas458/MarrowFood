using System;
using UnityEngine;
namespace MarrowFood.Systems
{
    internal sealed class RuntimeDiagnostics
    {
        private float elapsed, worst;
        private int frames, samples, rays;
        internal void Frame(float dt)
        { if(dt<=0)return;elapsed+=dt;frames++;worst=Mathf.Max(worst,dt); }
        internal void Sample(int used){samples++;rays+=used;}
        internal string Report()
        {
            if(elapsed<15)return null;
            string result=$"MarrowFood: FPS={frames/elapsed:F1}, worst frame={worst*1000:F1} ms, managed heap={GC.GetTotalMemory(false)/1048576d:F1} MiB, active vessels={RuntimeScheduler.Count}, queries/tick={(samples==0?0:(float)rays/samples):F1}";
            elapsed=worst=0;frames=samples=rays=0;return result;
        }
    }
}