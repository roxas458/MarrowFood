using System;
using System.Collections.Generic;
using BoneLib;
using BoneLib.BoneMenu;
using MarrowFood.Components;
using MarrowFood.Core;
using UnityEngine;

namespace MarrowFood.Systems
{
    // Alternative code-only prototype. No native crate or editor asset is required.
    // Only objects created here participate in the custom proximity grip.
    internal static class RuntimeProps
    {
        private sealed class Prop
        {
            internal GameObject Root;
            internal Rigidbody Body;
            internal Collider[] Solid;
            internal DrinkContainer Drink;
            internal bool Held;
        }
        private sealed class HandSlot
        {
            internal Prop Prop;
            internal bool WasPressed;
            internal Vector3 Offset;
            internal Quaternion Rotation;
        }
        private static readonly List<Prop> props=new List<Prop>();
        private static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        private static readonly HandSlot left=new HandSlot(),right=new HandSlot();
        private static Action<string> log;
        private static bool menuReady;
        internal static void TryMenu(Action<string> logger)
        {
            log=logger;
            if(menuReady || Page.Root==null)return;
            var page=Page.Root.CreatePage("MarrowFood (runtime)",Color.green);
            foreach(string name in new[]{"Apple","Bread","Sandwich","Cheese","Water","Juice","Milk","Glass","Mug"})
            {
                string kind=name;
                page.CreateFunction("Spawn "+kind,Color.white,()=>Safe(()=>Spawn(kind)));
            }
            page.CreateFunction("Toggle held drink cap",Color.cyan,()=>Safe(ToggleCap));
            page.CreateFunction("Remove runtime food and drinks",Color.yellow,()=>Safe(Clear));
            menuReady=true;
            log("Runtime food menu registered; experimental proximity grip.");
        }
        private static void Safe(Action action)
        { try{action();}catch(Exception e){log?.Invoke("Runtime props: "+e.Message);} }
        private static Material Mat(string key,Color color)
        {
            if(materials.TryGetValue(key,out var existing)&&existing!=null)return existing;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)shader=Shader.Find("Unlit/Color");
            if(shader==null)throw new InvalidOperationException("No compatible loaded prop shader.");
            var m=new Material(shader);m.color=color;
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
            materials[key]=m;return m;
        }
        private static Transform Child(Transform parent,string name,Vector3 position)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;
        }
        private static GameObject Part(Transform parent,PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;
            go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=scale;
            var col=go.GetComponent<Collider>();if(col!=null){col.enabled=false;UnityEngine.Object.Destroy(col);}
            go.GetComponent<Renderer>().sharedMaterial=material;return go;
        }
        private static void Box(GameObject go,Vector3 size,Vector3 center)
        {var box=go.AddComponent<BoxCollider>();box.size=size;box.center=center;}
        private static void Stream(GameObject host)
        {
            var line=host.AddComponent<LineRenderer>();
            line.useWorldSpace=true;line.startWidth=.008f;line.endWidth=.004f;line.positionCount=2;
            var shader=Shader.Find("Sprites/Default");
            if(shader==null)shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if(shader!=null)
            {
                if(!materials.TryGetValue("stream",out var mat)||mat==null)
                {mat=new Material(shader);materials["stream"]=mat;}
                line.sharedMaterial=mat;
            }
            else line.sharedMaterial=Mat("streamFallback",Color.white);
            line.enabled=false;
        }
        private static void Spawn(string kind)
        {
            if(Player.Head==null)throw new InvalidOperationException("Load a level first.");
            for(int i=props.Count-1;i>=0;i--)
                if(props[i].Root==null||!props[i].Root.activeSelf&&!props[i].Held)
                {if(props[i].Root!=null)UnityEngine.Object.Destroy(props[i].Root);props.RemoveAt(i);}
            if(props.Count>=24)throw new InvalidOperationException("Runtime limit 24; remove old props first.");
            var root=new GameObject("MF_Runtime_"+kind);
            root.SetActive(false);
            try
            {
                root.transform.position=Player.Head.position+Player.Head.forward*.55f+Vector3.down*.25f;
                root.transform.rotation=Quaternion.identity;
                var rb=root.AddComponent<Rigidbody>();rb.interpolation=RigidbodyInterpolation.Interpolate;
                var prop=new Prop{Root=root,Body=rb};
                switch(kind)
                {
                    case "Apple":case "Bread":case "Sandwich":case "Cheese": Food(root,rb,kind);break;
                    case "Water":case "Juice":case "Milk": Drink(root,rb,kind);break;
                    default: Cup(root,rb,kind=="Mug");break;
                }
                var solid=new List<Collider>();
                foreach(var collider in root.GetComponentsInChildren<Collider>(true))
                    if(collider.enabled&&!collider.isTrigger&&collider.attachedRigidbody==rb)solid.Add(collider);
                prop.Solid=solid.ToArray();
                root.SetActive(true);
                if(root.transform.Find("MF_Food_v1")!=null)
                {if(!root.AddComponent<EdibleItem>().Prepare())throw new InvalidOperationException("Food contract failed");}
                else if(root.transform.Find("MF_Drink_v1")!=null)
                {prop.Drink=root.AddComponent<DrinkContainer>();if(!prop.Drink.Prepare())throw new InvalidOperationException("Drink contract failed");}
                else if(!root.AddComponent<GlassReceiver>().Prepare())throw new InvalidOperationException("Cup contract failed");
                props.Add(prop);
                log?.Invoke("Spawned runtime "+kind);
            }
            catch{UnityEngine.Object.Destroy(root);throw;}
        }
        private static void Food(GameObject root,Rigidbody rb,string kind)
        {
            bool apple=kind=="Apple",bread=kind=="Bread",sandwich=kind=="Sandwich";
            Vector3 size=apple?new Vector3(.085f,.085f,.085f):bread?new Vector3(.19f,.095f,.105f):sandwich?new Vector3(.12f,.055f,.1f):new Vector3(.1f,.055f,.08f);
            rb.mass=apple?.17f:bread?.42f:sandwich?.22f:.14f;
            Box(root,size,Vector3.zero);
            var marker=Child(root.transform,"MF_Food_v1",Vector3.zero);
            Child(marker,"BitePoint",Vector3.zero);Child(marker,"Effects",Vector3.zero);
            var stages=Child(marker,"Stages",Vector3.zero);
            var outside=Mat(kind,apple?new Color(.72f,.06f,.04f):bread?new Color(.58f,.33f,.12f):new Color(.96f,.72f,.28f));
            var inside=Mat("flesh",new Color(.95f,.84f,.57f));
            var green=Mat("lettuce",new Color(.26f,.64f,.16f));
            for(int i=0;i<3;i++)
            {
                var stage=Child(stages,"Stage"+i,Vector3.zero);
                var s=new Vector3(size.x*(1-i*.28f),size.y,size.z);
                if(sandwich)
                {
                    Part(stage,PrimitiveType.Cube,"Bottom",Vector3.down*s.y*.33f,new Vector3(s.x,s.y*.32f,s.z),outside);
                    Part(stage,PrimitiveType.Cube,"Filling",Vector3.zero,new Vector3(s.x,s.y*.2f,s.z),green);
                    Part(stage,PrimitiveType.Cube,"Top",Vector3.up*s.y*.33f,new Vector3(s.x,s.y*.32f,s.z),outside);
                }
                else
                {
                    Part(stage,apple||bread?PrimitiveType.Sphere:PrimitiveType.Cube,"Body",Vector3.zero,s,outside);
                    if(i>0&&(apple||bread))Part(stage,PrimitiveType.Sphere,"Flesh",Vector3.right*s.x*.38f,new Vector3(s.x*.15f,s.y*.65f,s.z*.65f),inside);
                }
                stage.gameObject.SetActive(i==0);
            }
        }
        private static void Drink(GameObject root,Rigidbody rb,string kind)
        {
            bool water=kind=="Water",milk=kind=="Milk";
            Vector3 size=water?new Vector3(.075f,.18f,.075f):milk?new Vector3(.09f,.19f,.075f):new Vector3(.065f,.13f,.055f);
            var body=Mat(kind,water?new Color(.23f,.58f,.86f):milk?new Color(.94f,.95f,.88f):new Color(.95f,.47f,.08f));
            var lid=Mat("lid"+kind,water||milk?new Color(.15f,.35f,.7f):new Color(.9f,.85f,.7f));
            Box(root,size,Vector3.zero);
            Part(root.transform,water?PrimitiveType.Cylinder:PrimitiveType.Cube,"BodyVisual",Vector3.zero,water?new Vector3(size.x,size.y*.5f,size.z):size,body);
            float top=size.y*.5f;
            var marker=Child(root.transform,"MF_Drink_v1",Vector3.zero);
            Child(marker,kind,Vector3.zero);Child(marker,"PourPoint",Vector3.up*(top+.015f));Stream(marker.gameObject);
            var cap=Child(root.transform,"Cap",Vector3.up*(top+.018f));
            Part(cap,PrimitiveType.Cylinder,"CapVisual",Vector3.zero,new Vector3(.033f,.006f,.033f),lid);
            var capBody=cap.gameObject.AddComponent<Rigidbody>();capBody.mass=.012f;
            capBody.isKinematic=true; // Runtime variant uses menu-controlled cap, not native independent hand grip.
            var joint=cap.gameObject.AddComponent<ConfigurableJoint>();joint.connectedBody=rb;
            joint.autoConfigureConnectedAnchor=false;joint.anchor=new Vector3(0,0,.014f);joint.connectedAnchor=cap.localPosition+joint.anchor;
            joint.axis=Vector3.right;joint.secondaryAxis=Vector3.up;
            joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Locked;
            joint.angularXMotion=ConfigurableJointMotion.Limited;joint.angularYMotion=joint.angularZMotion=ConfigurableJointMotion.Locked;
            joint.lowAngularXLimit=new SoftJointLimit{limit=0};joint.highAngularXLimit=new SoftJointLimit{limit=105};
            joint.enableCollision=false;
        }
        private static void Cup(GameObject root,Rigidbody rb,bool mug)
        {
            float r=mug?.044f:.037f,h=mug?.105f:.085f;
            rb.mass=mug?.26f:.16f;
            var wallMat=Mat(mug?"mug":"glass",mug?new Color(.85f,.88f,.93f):new Color(.62f,.81f,.9f));
            Part(root.transform,PrimitiveType.Cylinder,"Bottom",Vector3.down*(h/2-.003f),new Vector3(r*2,.003f,r*2),wallMat);
            Box(root,new Vector3(r*1.8f,.006f,r*1.8f),Vector3.down*(h/2-.003f));
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;var wall=Child(root.transform,"Wall"+i,new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r));
                wall.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
                Part(wall,PrimitiveType.Cube,"WallVisual",Vector3.zero,new Vector3(.004f,h,r*.55f),wallMat);
                Box(wall.gameObject,new Vector3(.004f,h,r*.55f),Vector3.zero);
            }
            if(mug)Part(root.transform,PrimitiveType.Cube,"Handle",Vector3.right*(r+.012f),new Vector3(.018f,.045f,.014f),wallMat);
            var inlet=Child(root.transform,"MF_Inlet",Vector3.up*(h/2+.002f));
            var trigger=inlet.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;
            trigger.size=new Vector3((r-.005f)*1.414f,.008f,(r-.005f)*1.414f);
            var marker=Child(root.transform,"MF_Glass_v1",Vector3.zero);
            Child(marker,mug?"Mug":"Glass",Vector3.zero);Child(marker,"Rim",Vector3.up*h/2);
            Part(marker,PrimitiveType.Cylinder,"Liquid",Vector3.up*.0025f,new Vector3((r-.004f)*2,(h-.009f)/2,(r-.004f)*2),Mat("runtimeLiquid",Color.white));
            Stream(marker.gameObject);
        }
        private static void ToggleCap()
        {
            var prop=right.Prop??left.Prop;
            if(prop==null||prop.Drink==null)throw new InvalidOperationException("Hold a runtime drink first.");
            prop.Drink.ToggleRuntimeCap();
        }
        private static void Release(HandSlot slot)
        {
            var p=slot.Prop;slot.Prop=null;if(p==null)return;
            p.Held=false;if(p.Root==null)return;
            p.Body.isKinematic=false;
            foreach(var c in p.Solid)if(c!=null)c.enabled=true;
        }
        private static GameObject HandTick(HandSlot slot,Transform hand,bool pressed,GameObject nativeHeld)
        {
            if(hand==null||!pressed||nativeHeld!=null)Release(slot);
            if(hand!=null&&pressed&&!slot.WasPressed&&nativeHeld==null)
            {
                Prop best=null;float d=.13f*.13f;
                foreach(var p in props)
                {
                    if(p.Held||p.Root==null||!p.Root.activeSelf)continue;
                    float dist=(hand.position-p.Root.transform.position).sqrMagnitude;
                    if(dist<d){best=p;d=dist;}
                }
                if(best!=null)
                {
                    slot.Prop=best;best.Held=true;
                    slot.Offset=Quaternion.Inverse(hand.rotation)*(best.Root.transform.position-hand.position);
                    slot.Rotation=Quaternion.Inverse(hand.rotation)*best.Root.transform.rotation;
                    best.Body.isKinematic=true;
                    foreach(var c in best.Solid)if(c!=null)c.enabled=false;
                }
            }
            slot.WasPressed=pressed;
            if(slot.Prop==null||slot.Prop.Root==null)return null;
            var prop=slot.Prop;
            prop.Body.position=hand.position+hand.rotation*slot.Offset;
            prop.Body.rotation=hand.rotation*slot.Rotation;
            return prop.Root;
        }
        internal static void Update(ref GameObject l,ref GameObject r)
        {
            var lh=Player.LeftHand;var rh=Player.RightHand;
            var lc=Player.LeftController;var rc=Player.RightController;
            var a=HandTick(left,lh==null?null:lh.transform,lc!=null&&lc.IsGrabbed(),l);
            var b=HandTick(right,rh==null?null:rh.transform,rc!=null&&rc.IsGrabbed(),r);
            if(l==null)l=a;if(r==null)r=b;
        }
        internal static void Clear()
        {
            Release(left);Release(right);
            foreach(var p in props)if(p.Root!=null)UnityEngine.Object.Destroy(p.Root);
            props.Clear();
        }
    }
}