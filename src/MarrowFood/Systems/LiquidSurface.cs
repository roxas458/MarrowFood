using MarrowFood.Core;
using UnityEngine;
namespace MarrowFood.Systems
{
    internal sealed class LiquidSurface
    {
        private static readonly int FillId=Shader.PropertyToID("_FillAmount");
        private static readonly int ColorId=Shader.PropertyToID("_Color");
        private static readonly int PlaneId=Shader.PropertyToID("_LiquidPlane");
        private readonly Transform mesh;
        private readonly Renderer renderer;
        private readonly Rigidbody body;
        private readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        private Vector3 previousVelocity, acceleration, lastPlane;
        private float lastFill=-1;
        private bool initialized;
        private readonly bool basic;
        private readonly Vector3 fullScale,fullPosition;
        private Color lastColor;
        internal bool Settling=>acceleration.sqrMagnitude>.0001f || previousVelocity.sqrMagnitude>.0001f;
        internal LiquidSurface(Transform mesh,Renderer renderer,Rigidbody body)
        { this.mesh=mesh; this.renderer=renderer; this.body=body; fullScale=mesh.localScale;fullPosition=mesh.localPosition; basic=!renderer.sharedMaterial.HasProperty(FillId);Reset(); }
        internal void Reset()
        { previousVelocity=body.velocity; acceleration=Vector3.zero; initialized=false; lastFill=-1; }
        internal void Render(Vessel vessel,float dt)
        {
            if(basic)
            {
                float f=(float)vessel.Fill;renderer.enabled=f>.0001f;
                mesh.localScale=new Vector3(fullScale.x,fullScale.y*Mathf.Max(.001f,f),fullScale.z);
                mesh.localPosition=fullPosition+Vector3.down*fullScale.y*(1-f);
                var basicColor=vessel.Contents;var tint=new Color((float)basicColor.R,(float)basicColor.G,(float)basicColor.B,1);
                block.SetColor("_BaseColor",tint);block.SetColor("_Color",tint);renderer.SetPropertyBlock(block);return;
            }
            Vector3 velocity=body.velocity;
            if(dt>0)
            {
                Vector3 target=Vector3.ClampMagnitude((velocity-previousVelocity)/dt,5f);
                acceleration=Vector3.Lerp(acceleration,target,1-Mathf.Exp(-dt*7f));
                previousVelocity=velocity;
            }
            float fill=(float)vessel.Fill;
            renderer.enabled=fill>.0001f;
            if(!renderer.enabled) { lastFill=0; return; }
            Vector3 local=mesh.InverseTransformDirection((Vector3.up*9.81f+acceleration).normalized);
            Vector3 s=mesh.lossyScale;
            Vector3 plane=new Vector3(local.x*Mathf.Abs(s.x)*.5f,local.y*Mathf.Abs(s.y),local.z*Mathf.Abs(s.z)*.5f).normalized;
            if(plane.sqrMagnitude<.5f) plane=Vector3.up;
            bool changed=!initialized || (plane-lastPlane).sqrMagnitude>.000025f || Mathf.Abs(fill-lastFill)>.0005f;
            if(changed)
            {
                double horizontal=Mathf.Sqrt(plane.x*plane.x+plane.z*plane.z);
                float offset=(float)SurfaceMath.Offset(horizontal,Mathf.Abs(plane.y),fill);
                block.SetVector(PlaneId,new Vector4(plane.x,plane.y,plane.z,offset));
                lastPlane=plane; lastFill=fill; initialized=true;
            }
            var c=vessel.Contents;
            var color=new Color((float)c.R,(float)c.G,(float)c.B,1);
            if(changed || color!=lastColor)
            { block.SetFloat(FillId,fill); block.SetColor(ColorId,color); renderer.SetPropertyBlock(block); lastColor=color; }
        }
    }
}