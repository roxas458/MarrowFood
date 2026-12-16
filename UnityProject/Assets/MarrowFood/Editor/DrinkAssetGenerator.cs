using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MarrowFood.Editor
{
    public static class DrinkAssetGenerator
    {
        const string Root="Assets/MarrowFood/Generated";
        [MenuItem("MarrowFood/Generate Drink Prefabs")]
        public static void Generate()
        {
            Directory.CreateDirectory(Root); AssetDatabase.Refresh();
            Create("Water",new Vector3(.075f,.18f,.075f),.035f,.5f,.998f,true,new Color(.28f,.61f,.83f),new Color(.12f,.29f,.65f));
            Create("Juice",new Vector3(.065f,.13f,.055f),.025f,.33f,1.05f,false,new Color(.94f,.47f,.08f),new Color(.95f,.89f,.76f));
            Create("Milk",new Vector3(.09f,.19f,.075f),.045f,1f,1.03f,false,new Color(.94f,.95f,.88f),new Color(.25f,.52f,.8f));
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("Generated 3 drink prefab drafts. Configure Marrow grips, ImpactProperties and crates before Android packing.");
        }
        static Material Mat(string name,Color color)
        {
            string path=Root+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat!=null) return mat;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) throw new InvalidOperationException("URP Lit missing.");
            mat=new Material(shader); mat.SetColor("_BaseColor",color); mat.SetFloat("_Smoothness",.35f);
            AssetDatabase.CreateAsset(mat,path); return mat;
        }
        static Transform Child(Transform parent,string name,Vector3 position)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); t.localPosition=position; return t;
        }
        static void Part(Transform parent,PrimitiveType shape,string name,Vector3 position,Vector3 size,Material mat)
        {
            var g=GameObject.CreatePrimitive(shape); g.name=name; g.transform.SetParent(parent,false);
            g.transform.localPosition=position; g.transform.localScale=size;
            UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            g.GetComponent<MeshRenderer>().sharedMaterial=mat;
            if(name=="BodyVisual")
            {
                g.GetComponent<MeshFilter>().sharedMesh=shape==PrimitiveType.Cylinder?MobileGeometry.Bottle():MobileGeometry.RoundedBox();
                if(shape==PrimitiveType.Cylinder) g.transform.localScale=new Vector3(size.x,size.y*2,size.z);
            }
        }
        static void Create(string kind,Vector3 size,float emptyMass,float litres,float density,bool round,Color color,Color capColor)
        {
            var root=new GameObject("MF_"+kind);
            try
            {
                var rb=root.AddComponent<Rigidbody>(); rb.mass=emptyMass+litres*density;
                rb.interpolation=RigidbodyInterpolation.Interpolate;
                var collider=root.AddComponent<BoxCollider>(); collider.size=size;
                var bodyMat=Mat(kind+"Body",color); var lidMat=Mat(kind+"Lid",capColor);
                var shape=round?PrimitiveType.Cylinder:PrimitiveType.Cube;
                var scale=round?new Vector3(size.x,size.y*.5f,size.z):size;
                Part(root.transform,shape,"BodyVisual",Vector3.zero,scale,bodyMat);
                float top=size.y*.5f;
                Part(root.transform,PrimitiveType.Cylinder,"Neck",Vector3.up*(top+.006f),new Vector3(.026f,.006f,.026f),lidMat);
                var neck=root.AddComponent<BoxCollider>(); neck.center=Vector3.up*(top+.006f); neck.size=new Vector3(.026f,.012f,.026f);
                var marker=Child(root.transform,"MF_Drink_v1",Vector3.zero);
                Child(marker,kind,Vector3.zero);
                GlassAssetGenerator.AddStream(marker.gameObject);
                Child(marker,"PourPoint",Vector3.up*(top+.015f));
                var cap=Child(root.transform,"Cap",Vector3.up*(top+.018f));
                Part(cap,PrimitiveType.Cylinder,"CapVisual",Vector3.zero,new Vector3(.033f,.006f,.033f),lidMat);
                var capCollider=cap.gameObject.AddComponent<BoxCollider>(); capCollider.size=new Vector3(.033f,.012f,.033f);
                var capRb=cap.gameObject.AddComponent<Rigidbody>(); capRb.mass=.012f;
                capRb.interpolation=RigidbodyInterpolation.Interpolate;
                var joint=cap.gameObject.AddComponent<ConfigurableJoint>();
                joint.connectedBody=rb; joint.autoConfigureConnectedAnchor=false;
                joint.anchor=new Vector3(0,0,.014f);
                joint.connectedAnchor=cap.localPosition+joint.anchor;
                joint.axis=Vector3.right; joint.secondaryAxis=Vector3.up;
                joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Locked;
                joint.angularXMotion=ConfigurableJointMotion.Limited;
                joint.angularYMotion=joint.angularZMotion=ConfigurableJointMotion.Locked;
                joint.lowAngularXLimit=new SoftJointLimit{limit=0};
                joint.highAngularXLimit=new SoftJointLimit{limit=105};
                joint.rotationDriveMode=RotationDriveMode.XYAndZ;
                joint.angularXDrive=new JointDrive{positionSpring=1.6f,positionDamper=.14f,maximumForce=1.2f};
                joint.targetRotation=Quaternion.identity;
                joint.enableCollision=false;
                PrefabUtility.SaveAsPrefabAsset(root,Root+"/MF_"+kind+".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}