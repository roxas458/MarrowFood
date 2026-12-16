using BoneLib;
using MelonLoader;
using UnityEngine;
using MarrowFood.Components;
using MarrowFood.Systems;
using MarrowFood.Core;

[assembly: MelonInfo(typeof(MarrowFood.Main), "MarrowFood", "0.8.3", "MarrowFood contributors")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace MarrowFood
{
    public sealed class Main : MelonMod
    {
        private GameObject leftObject, rightObject;
        private EdibleItem leftFood, rightFood;
        private float nextSample, lastSample;
        private readonly RuntimeDiagnostics diagnostics=new RuntimeDiagnostics();
        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("MarrowFood 0.8.3 — food, packaging and liquid runtime");
            if(!PoolLifecycle.Install(HarmonyInstance)) LoggerInstance.Warning("Pool hooks unavailable; using lazy binding and activation resets.");
        }

        public override void OnUpdate()
        {
            diagnostics.Frame(Time.unscaledDeltaTime);
            string report=diagnostics.Report(); if(report!=null) LoggerInstance.Msg(report);
            RuntimeProps.TryMenu(message=>LoggerInstance.Msg(message));
            var l = Player.GetObjectInHand(Player.LeftHand);
            var r = Player.GetObjectInHand(Player.RightHand);
            RuntimeProps.Update(ref l,ref r);
            float now = Time.time;
            if (now < nextSample) return;
            float dt = (float)RuntimePolicy.ClampDelta(Mathf.Max(0,now-lastSample));
            lastSample = now;
            nextSample = now + (float)RuntimePolicy.StepSeconds;
            var previousLeft = leftFood;
            var previousRight = rightFood;
            Resolve(l, ref leftObject, ref leftFood);
            Resolve(r, ref rightObject, ref rightFood);
            if (previousLeft != null && previousLeft != leftFood && previousLeft != rightFood) previousLeft.Release();
            if (previousRight != null && previousRight != previousLeft && previousRight != leftFood && previousRight != rightFood) previousRight.Release();
            var head = Player.Head;
            RuntimeScheduler.Tick(l,r,head,now,dt);
            diagnostics.Sample(RuntimeScheduler.Queries.Used);
            if (head == null) return;
            float scale = Mathf.Clamp(Mathf.Abs(head.lossyScale.y), .55f, 2.2f);
            Vector3 mouth = head.position + head.rotation * new Vector3(0, -.085f*scale, .065f*scale);
            if (leftFood != null) leftFood.Sample(mouth, scale, dt);
            if (rightFood != null && rightFood != leftFood) rightFood.Sample(mouth, scale, dt);
        }

        public override void OnSceneWasLoaded(int buildIndex,string sceneName)
        {
            RuntimeProps.Clear();
            leftObject=rightObject=null; leftFood=rightFood=null;
            lastSample=Time.time; nextSample=0;
            // Do not clear active registries blindly: additive scenes and persistent
            // objects survive. Disable/destroy callbacks remove outgoing objects.
        }

        private static void Resolve(GameObject held, ref GameObject cached, ref EdibleItem food)
        {
            if (held == null) { cached = null; food = null; return; }
            if (held == cached) return;
            cached = held;
            food = null;
            // A direct named child is the serialized marker; no custom scripts in the pallet.
            for (Transform t = held.transform; t != null; t = t.parent)
            {
                if (t.Find("MF_Glass_v1") != null)
                {
                    var glass=t.GetComponent<GlassReceiver>();
                    if(glass==null) glass=t.gameObject.AddComponent<GlassReceiver>();
                    glass.Prepare();
                    return;
                }
                if (t.Find("MF_Drink_v1") != null)
                {
                    var drink=t.GetComponent<DrinkContainer>();
                    if(drink==null) drink=t.gameObject.AddComponent<DrinkContainer>();
                    drink.Prepare();
                    return;
                }
                if (t.Find("MF_Food_v1") == null) continue;
                food = t.GetComponent<EdibleItem>();
                if (food == null) food = t.gameObject.AddComponent<EdibleItem>();
                if (!food.Prepare()) food = null;
                return;
            }
        }
    }
}