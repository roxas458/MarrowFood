using System;
using MelonLoader;
using MarrowFood.Core;
using UnityEngine;
using MarrowFood.Systems;

namespace MarrowFood.Components
{
    [RegisterTypeInIl2Cpp]
    public sealed class DrinkContainer : MonoBehaviour
    {
        public DrinkContainer(IntPtr ptr) : base(ptr) { }
        private Rigidbody body;
        private Transform nozzle;
        private InteractiveCap cap;
        private PackageDefinition definition;
        private Vessel vessel;
        private bool ready;
        private bool runtimeCapOpen;
        private bool runtimeCap;
        private Transform runtimeLid;
        
        private LineRenderer stream;
        private ParticleSystem splash;
        private double spilled;
        internal bool IsOpen => ready && (runtimeCap?runtimeCapOpen:cap.Valid && cap.IsOpen);
        internal double VolumeMl => ready?vessel.VolumeMl:0;
        internal double Fill => ready?vessel.Fill:0;
        internal float NozzleUpDot { get; private set; }=1;
        internal Transform PourPoint => nozzle;
        internal bool Prepare()
        {
            if(ready) return true;
            var marker=transform.Find("MF_Drink_v1");
            if(marker==null) return false;
            body=GetComponent<Rigidbody>();
            nozzle=marker.Find("PourPoint");
            stream=marker.GetComponent<LineRenderer>();
            var splashNode=marker.Find("Splash"); if(splashNode!=null) splash=splashNode.GetComponent<ParticleSystem>();
            var lid=transform.Find("Cap");
            if(body==null || nozzle==null || lid==null) return false;
            var joint=lid.GetComponent<ConfigurableJoint>();
            var capBody=lid.GetComponent<Rigidbody>();
            if(joint==null || capBody==null || joint.connectedBody!=body) return false;
            DrinkKind kind;
            if(marker.Find("Water")!=null) kind=DrinkKind.Water;
            else if(marker.Find("Juice")!=null) kind=DrinkKind.Juice;
            else if(marker.Find("Milk")!=null) kind=DrinkKind.Milk;
            else return false;
            definition=PackageDefinition.For(kind);
            cap=new InteractiveCap(transform,lid,joint,capBody);
            runtimeCap=capBody.isKinematic && gameObject.name.StartsWith("MF_Runtime_"); runtimeLid=lid;
            vessel=definition.CreateFull();
            ApplyMass();
            ready=true; LiquidSimulation.Hide(stream); RuntimeScheduler.Add(this);
            return true;
        }
        internal void Tick(GameObject left,GameObject right,float dt)
        {
            if(!ready || !cap.Valid) { LiquidSimulation.Hide(stream); return; }
            bool capHeld=cap.IsHeld(left)||cap.IsHeld(right);
            bool held=capHeld||LiquidSimulation.Held(transform,left)||LiquidSimulation.Held(transform,right);
            if(!RuntimePolicy.NeedsPackageWork(held,body.IsSleeping(),IsOpen,
                vessel.VolumeMl>0 && NozzleUpDot<0,cap.NeedsMotion))
            { LiquidSimulation.Hide(stream); return; }
            if(!runtimeCap)cap.Sample(capHeld);
            // Remains active after release; sleeping inverted packages remain eligible.
            NozzleUpDot=Mathf.Clamp(Vector3.Dot(nozzle.up,Vector3.up),-1f,1f);
            double ml=RequestedPour(dt);
            if(ml<=0 || stream==null) { LiquidSimulation.Hide(stream); return; }
            var result=LiquidSimulation.Pour(vessel,transform,nozzle.position+nozzle.up*.006f,nozzle.up,stream,ml,splash);
            spilled+=result.SpilledMl; if(result.RemovedMl>0) ApplyMass();
        }
        internal void ToggleRuntimeCap()
        {
            if(!ready||!runtimeCap)return;
            runtimeCapOpen=!runtimeCapOpen;
            runtimeLid.localRotation=Quaternion.AngleAxis(runtimeCapOpen?105:0,Vector3.right);
            body.WakeUp();
        }
        internal double RequestedPour(double dt)
        {
            if(!ready) return 0;
            return PackageFlow.Request(vessel,definition,IsOpen,NozzleUpDot,dt);
        }
        private void ApplyMass() { body.mass=(float)Math.Max(.01,vessel.MassKg); }
        internal void OnFreshSpawn()
        {
            if(!ready)return;
            vessel=definition.CreateFull(); spilled=0; NozzleUpDot=1;
            if(runtimeCap){runtimeCapOpen=false;runtimeLid.localRotation=Quaternion.identity;}else cap.Reset(); ApplyMass(); RuntimeScheduler.Add(this);
        }
        private void OnEnable()
        {
            if(!ready)return;
            if(!PoolLifecycle.Installed)OnFreshSpawn(); else RuntimeScheduler.Add(this);
        }
        private void OnDisable()
        {
            RuntimeScheduler.Remove(this); LiquidSimulation.Hide(stream);
            if(splash!=null)splash.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        private void OnDestroy() { RuntimeScheduler.Remove(this); }
    }
}