using System;
using BoneLib;
using MelonLoader;
using MarrowFood.Core;
using UnityEngine;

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
        private float nextSample;
        internal bool IsOpen => ready && cap.Valid && cap.IsOpen;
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
            vessel=definition.CreateFull();
            ApplyMass();
            ready=true;
            return true;
        }
        private void Update()
        {
            if(!ready || !cap.Valid) return;
            float now=Time.unscaledTime;
            if(now<nextSample) return;
            nextSample=now+.05f;
            var left=Player.GetObjectInHand(Player.LeftHand);
            var right=Player.GetObjectInHand(Player.RightHand);
            cap.Sample(cap.IsHeld(left)||cap.IsHeld(right));
            // Remains active after release; sleeping inverted packages remain eligible.
            NozzleUpDot=Mathf.Clamp(Vector3.Dot(nozzle.up,Vector3.up),-1f,1f);
        }
        internal double RequestedPour(double dt)
        {
            if(!ready) return 0;
            return PackageFlow.Request(vessel,definition,IsOpen,NozzleUpDot,dt);
        }
        // Explicit transaction for the upcoming stream/receiver system.
        // No invisible draining during this milestone.
        internal double Transfer(Vessel receiver,double dt)
        {
            if(!ready) return 0;
            double requested=RequestedPour(dt);
            if(requested<=0) return 0;
            double spill=vessel.PourInto(receiver,requested);
            ApplyMass();
            return spill;
        }
        private void ApplyMass() { body.mass=(float)Math.Max(.01,vessel.MassKg); }
        private void OnEnable() { nextSample=0; }
    }
}