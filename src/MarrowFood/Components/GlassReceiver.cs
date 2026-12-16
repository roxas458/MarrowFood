using System;
using BoneLib;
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
        private MaterialPropertyBlock block;
        private AudioSource sip;
        private Vector3 liquidFullScale, liquidFullPosition;
        private float radius, height, nextSample,lastSample, nextSip;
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
            liquidFullScale=liquid.localScale; liquidFullPosition=liquid.localPosition;
            radius=liquidFullScale.x*.5f; height=liquidFullScale.y*2;
            if(height<=0 || radius<=0) return false;
            bool mug=marker.Find("Mug")!=null;
            vessel=new Vessel(mug?350:250,mug?.26:.16,Liquid.Water);
            block=new MaterialPropertyBlock();
            ready=true; lastSample=Time.time; Refresh(); LiquidSimulation.Hide(stream);
            return true;
        }
        internal void Refresh()
        {
            if(!ready) return;
            body.mass=(float)vessel.MassKg;
            float fill=(float)vessel.Fill;
            liquidRenderer.enabled=fill>.0001f;
            liquid.localScale=new Vector3(liquidFullScale.x,liquidFullScale.y*Mathf.Max(.001f,fill),liquidFullScale.z);
            liquid.localPosition=liquidFullPosition+Vector3.down*(height*.5f*(1-fill));
            var c=vessel.Contents;
            block.SetColor("_BaseColor",new Color((float)c.R,(float)c.G,(float)c.B,.78f));
            liquidRenderer.SetPropertyBlock(block);
        }
        private void Update()
        {
            if(!ready) return;
            float now=Time.time;
            if(now<nextSample) return;
            float dt=Mathf.Clamp(now-lastSample,0,.15f); lastSample=now; nextSample=now+.05f;
            if(vessel.VolumeMl<=0) { LiquidSimulation.Hide(stream); return; }
            bool held=LiquidSimulation.Held(transform,Player.GetObjectInHand(Player.LeftHand)) ||
                      LiquidSimulation.Held(transform,Player.GetObjectInHand(Player.RightHand));
            Vector3 up=transform.up;
            float dot=Mathf.Clamp(Vector3.Dot(up,Vector3.up),-1f,1f);
            Vector3 downInPlane=Vector3.ProjectOnPlane(Vector3.down,up);
            Vector3 edge=rim.position+(downInPlane.sqrMagnitude>.0001f?downInPlane.normalized:transform.forward)*radius;
            var head=Player.Head;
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
            var result=LiquidSimulation.Pour(vessel,transform,edge+outward*.003f,outward,stream,ml);
            spilled+=result.SpilledMl; Refresh();
        }
        private void OnEnable() { lastSample=Time.time; nextSample=0; }
        private void OnDisable() { LiquidSimulation.Hide(stream); }
    }
}