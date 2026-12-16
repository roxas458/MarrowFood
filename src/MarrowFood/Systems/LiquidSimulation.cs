using MarrowFood.Components;
using MarrowFood.Core;
using UnityEngine;

namespace MarrowFood.Systems
{
    internal static class LiquidSimulation
    {
        private const int Segments=8;
        // Unity default raycast mask excludes built-in Ignore Raycast layer (2).
        private const int DefaultRayMask=~(1 << 2);
        private const float Step=.065f;
        internal static TransferResult Pour(Vessel source,Transform owner,Vector3 start,Vector3 direction,LineRenderer line,double ml,ParticleSystem splash)
        {
            if(ml<=0) { Hide(line); return default; }
            Vector3 velocity=direction.normalized*.65f;
            Vector3 gravity=Physics.gravity;
            Vector3 previous=start;
            GlassReceiver receiver=null;
            int count=1;
            bool impacted=false; Vector3 impact=Vector3.zero;
            if(line!=null)
            {
                line.enabled=true; line.positionCount=Segments+1;
                line.SetPosition(0,start);
                var c=source.Contents;
                var color=new Color((float)c.R,(float)c.G,(float)c.B,.82f);
                line.startColor=color; line.endColor=new Color(color.r,color.g,color.b,.55f);
                line.startWidth=Mathf.Clamp((float)ml*.0015f,.002f,.009f); line.endWidth=line.startWidth*.55f;
            }
            for(int i=1;i<=Segments;i++)
            {
                float t=i*Step;
                Vector3 point=start+velocity*t+gravity*(.5f*t*t);
                int status=CastSegment(owner,previous,point,out Vector3 hit,out receiver);
                if(status<0){Hide(line);return default;}
                if(status>0)
                {
                    impacted=true; impact=hit;
                    if(line!=null) line.SetPosition(count++,hit);
                    break;
                }
                if(line!=null) line.SetPosition(count++,point);
                previous=point;
            }
            if(line!=null) line.positionCount=count;
            var result=LiquidRules.Transfer(source,receiver==null?null:receiver.Contents,ml);
            if(receiver!=null && result.ReceivedMl>0) receiver.Refresh();
            if(impacted && splash!=null && result.SpilledMl>0)
            {
                splash.transform.position=impact;
                var c=source.Contents; var main=splash.main;
                main.startColor=new Color((float)c.R,(float)c.G,(float)c.B,.8f);
                splash.Emit(2);
            }
            return result;
        }

        // Bounded single-hit queries: skip own colliders and unrelated triggers.
        // No per-sample hit-array allocation.
        private static int CastSegment(Transform owner,Vector3 a,Vector3 b,out Vector3 endpoint,out GlassReceiver receiver)
        {
            endpoint=b; receiver=null;
            Vector3 delta=b-a;
            float remaining=delta.magnitude;
            if(remaining<.0001f) return 0;
            Vector3 dir=delta/remaining;
            for(int k=0;k<RuntimePolicy.RaysPerSegment && remaining>.0001f;k++)
            {
                if(!RuntimeScheduler.Queries.TrySpend()) return -1;
                if(!Physics.Raycast(a,dir,out RaycastHit hit,remaining,DefaultRayMask,QueryTriggerInteraction.Collide)) return 0;
                var col=hit.collider;
                if(col==null) return -1;
                var tr=col.transform;
                bool own=tr==owner || tr.IsChildOf(owner);
                if(!own && col.isTrigger && tr.name=="MF_Inlet")
                {
                    var root=tr.parent;
                    if(root!=null && root.Find("MF_Glass_v1")!=null &&
                        Vector3.Dot(dir,root.up)<-.15f)
                    {
                        receiver=root.GetComponent<GlassReceiver>();
                        if(receiver==null) receiver=root.gameObject.AddComponent<GlassReceiver>();
                        if(receiver.Prepare()) { endpoint=hit.point; return 1; }
                        receiver=null;
                    }
                }
                if(!own && !col.isTrigger) { endpoint=hit.point; return 1; }
                float advance=Mathf.Min(remaining,Mathf.Max(hit.distance+.002f,.002f));
                a+=dir*advance; remaining-=advance;
            }
            return remaining>.0001f?-1:0;
        }
        internal static void Hide(LineRenderer line) { if(line!=null && line.enabled) line.enabled=false; }
        internal static bool Held(Transform root,GameObject held)
        {
            if(held==null) return false;
            var t=held.transform;
            return t==root || t.IsChildOf(root);
        }
    }
}