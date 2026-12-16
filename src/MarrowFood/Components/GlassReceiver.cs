using System;
using MelonLoader;
using MarrowFood.Core;
using MarrowFood.Systems;
using UnityEngine;

namespace MarrowFood.Components
{
    [RegisterTypeInIl2Cpp]
    public sealed class GlassReceiver : MonoBehaviour
    {
        public GlassReceiver(IntPtr ptr):base(ptr) { }
        private Vessel vessel;
        private Rigidbody body;
        private Transform rim, liquid;
        private LineRenderer stream;
        private Renderer liquidRenderer;
        private LiquidSurface surface;
        private ParticleSystem splash;
        private AudioSource sip;
        private Vector3 liquidFullScale;
        private float radius, height, nextSip;
        private bool mug;
        private bool ready;
        private double spilled, drunk;
        internal Vessel Contents => vessel;
        internal bool Prepare()
        {
            if(ready) return true;
            var marker=transform.Find("MF_Glass_v1");
            if(marker==null) return false;
            body=GetComponent<Rigidbody>();
            rim=marker.Find("Rim"); liquid=marker.Find("Liquid");
            var inlet=transform.Find("MF_Inlet");
            if(body==null || rim==null || liquid==null || inlet==null) return false;
            liquidRenderer=liquid.GetComponent<Renderer>();
            stream=marker.GetComponent<LineRenderer>();
            sip=marker.GetComponent<AudioSource>();
            if(liquidRenderer==null || stream==null) return false;
            liquidFullScale=liquid.localScale;
            var splashNode=marker.Find("Splash"); if(splashNode!=null) splash=splashNode.GetComponent<ParticleSystem>();
            radius=liquidFullScale.x*.5f; height=liquidFullScale.y*2;
            if(height<=0 || radius<=0) return false;
            mug=marker.Find("Mug")!=null;
            vessel=new Vessel(mug?350:250,mug?.26:.16,Liquid.Water);
            surface=new LiquidSurface(liquid,liquidRenderer,body);
            ready=true; Refresh(); LiquidSimulation.Hide(stream); RuntimeScheduler.Add(this);
            return true;
        }
        internal void Refresh()
        {
            if(!ready) return;
            body.mass=(float)vessel.MassKg;
            surface.Render(vessel,0);
        }
        internal void Tick(GameObject left,GameObject right,Transform head,float now,float dt)
        {
            if(!ready) return;
            if(vessel.VolumeMl<=0) { LiquidSimulation.Hide(stream); return; }
            bool held=LiquidSimulation.Held(transform,left)||LiquidSimulation.Held(transform,right);
            Vector3 up=transform.up;
            float dot=Mathf.Clamp(Vector3.Dot(up,Vector3.up),-1f,1f);
            bool spilling=vessel.Fill>LiquidRules.SpillThreshold(dot,radius/height);
            if(!RuntimePolicy.NeedsCupWork(held,body.IsSleeping(),vessel.VolumeMl,surface.Settling,spilling))
            { LiquidSimulation.Hide(stream); return; }
            surface.Render(vessel,dt);
            Vector3 downInPlane=Vector3.ProjectOnPlane(Vector3.down,up);
            Vector3 edge=rim.position+(downInPlane.sqrMagnitude>.0001f?downInPlane.normalized:transform.forward)*radius;
            bool near=false;
            if(held && head!=null)
            {
                float scale=Mathf.Clamp(Mathf.Abs(head.lossyScale.y),.55f,2.2f);
                Vector3 mouth=head.position+head.rotation*new Vector3(0,-.085f*scale,.065f*scale);
                near=(edge-mouth).sqrMagnitude<.0144f*scale*scale;
            }
            double drinking=LiquidRules.SipRequest(vessel,held,near,dot,dt);
            // Require enough tilt for liquid to reach the rim, not just mouth proximity.
            if(drinking>0 && vessel.Fill>LiquidRules.SpillThreshold(dot,radius/height))
            {
                var r=LiquidRules.Transfer(vessel,null,drinking,true);
                drunk+=r.DrunkMl; LiquidSimulation.Hide(stream); Refresh();
                if(sip!=null && now>=nextSip) { sip.Play(); nextSip=now+.65f; }
                return;
            }
            double ml=LiquidRules.CupRequest(vessel,dot,radius/height,100,dt);
            if(ml<=0) { LiquidSimulation.Hide(stream); return; }
            Vector3 outward=(edge-rim.position).normalized;
            var result=LiquidSimulation.Pour(vessel,transform,edge+outward*.003f,outward,stream,ml,splash);
            spilled+=result.SpilledMl; if(result.RemovedMl>0) Refresh();
        }
        internal void OnFreshSpawn()
        {
            if(!ready)return;
            vessel=new Vessel(mug?350:250,mug?.26:.16,Liquid.Water);
            spilled=drunk=0; nextSip=0; surface.Reset(); Refresh(); RuntimeScheduler.Add(this);
        }
        private void OnEnable()
        {
            if(!ready)return;
            if(!PoolLifecycle.Installed)OnFreshSpawn(); else RuntimeScheduler.Add(this);
        }
        private void OnDisable()
        {
            RuntimeScheduler.Remove(this); LiquidSimulation.Hide(stream);
            if(sip!=null)sip.Stop();
            if(splash!=null)splash.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        private void OnDestroy() { RuntimeScheduler.Remove(this); }
    }
}