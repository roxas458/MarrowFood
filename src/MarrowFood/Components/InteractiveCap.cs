using MarrowFood.Core;
using UnityEngine;

namespace MarrowFood.Components
{
    // Managed helper owned by the injected DrinkContainer; never serialized in the pallet.
    internal sealed class InteractiveCap
    {
        private readonly Transform root, cap;
        private readonly ConfigurableJoint joint;
        private readonly Rigidbody body;
        private readonly CapState seal = new CapState();
        private readonly CapLatch latch = new CapLatch();
        private bool driveReady;
        internal InteractiveCap(Transform root, Transform cap, ConfigurableJoint joint, Rigidbody body)
        { this.root=root; this.cap=cap; this.joint=joint; this.body=body; }
        internal bool IsOpen { get; private set; }
        internal bool Valid => root != null && cap != null && joint != null && body != null;
        internal bool IsHeld(GameObject held)
        {
            if (held == null || cap == null) return false;
            var t=held.transform;
            return t==cap || t.IsChildOf(cap);
        }
        internal void Sample(bool held)
        {
            if (!Valid) { IsOpen=false; return; }
            // Prefab contract: closed cap shares root rotation; hinge local +X.
            Vector3 f=Quaternion.Inverse(root.rotation)*cap.forward;
            float angle=Mathf.Clamp(Mathf.Atan2(-f.y,f.z)*Mathf.Rad2Deg,0,110);
            IsOpen=seal.Update(angle);
            bool changed=latch.Update(angle,held);
            if (!driveReady || changed)
            {
                JointDrive drive=joint.angularXDrive;
                drive.positionSpring=held?0f:1.6f;
                drive.positionDamper=held?.025f:.14f;
                drive.maximumForce=held?.05f:1.2f;
                joint.angularXDrive=drive;
                joint.targetRotation=Quaternion.AngleAxis(-(float)latch.TargetDegrees,Vector3.right);
                body.WakeUp();
                driveReady=true;
            }
        }
    }
}