using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MarrowFood.Editor
{
    public static class FoodAssetGenerator
    {
        const string Root = "Assets/MarrowFood/Generated";
        [MenuItem("MarrowFood/Generate Food Prefabs")]
        public static void Generate()
        {
            Directory.CreateDirectory(Root);
            AssetDatabase.Refresh();
            var red = Mat("AppleSkin", new Color(.65f,.035f,.025f));
            var cream = Mat("AppleFlesh", new Color(.95f,.84f,.57f));
            var crust = Mat("Crust", new Color(.43f,.22f,.07f));
            var bread = Mat("Bread", new Color(.85f,.67f,.42f));
            var cheese = Mat("Cheese", new Color(.97f,.61f,.07f));
            var green = Mat("Lettuce", new Color(.23f,.58f,.12f));
            var sound = BiteClip();
            Create("Apple", .17f, new Vector3(.085f,.085f,.085f), red, cream, green, sound);
            Create("Bread", .42f, new Vector3(.19f,.095f,.105f), crust, bread, crust, sound);
            Create("Sandwich", .22f, new Vector3(.12f,.055f,.1f), bread, green, cheese, sound);
            Create("Cheese", .14f, new Vector3(.1f,.055f,.08f), cheese, cheese, cheese, sound);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Generated four food prefab drafts. Add Marrow grips, ImpactProperties and SpawnableCrates with matching SDK.");
        }
        static Material Mat(string name, Color color)
        {
            string path = Root + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader missing.");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", .25f);
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }
        static AudioClip BiteClip()
        {
            string path = Root + "/Bite.wav";
            const int rate=22050, count=4400;
            var rng=new System.Random(147);
            using (var stream=File.Create(path))
            using (var w=new BinaryWriter(stream))
            {
                w.Write(new[]{'R','I','F','F'}); w.Write(36+count*2);
                w.Write(new[]{'W','A','V','E','f','m','t',' '}); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate*2);
                w.Write((short)2); w.Write((short)16);
                w.Write(new[]{'d','a','t','a'}); w.Write(count*2);
                double prev=0;
                for(int i=0;i<count;i++)
                {
                    double t=(double)i/rate, n=rng.NextDouble()*2-1;
                    double attack=Math.Min(1,t/.004), envelope=Math.Exp(-t*24)*attack;
                    double sample=(n-prev)*.22*envelope + Math.Sin(t*2*Math.PI*180)*.12*envelope;
                    prev=n;
                    w.Write((short)(Math.Max(-1,Math.Min(1,sample))*32767));
                }
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); return t;
        }
        static void Part(Transform parent, PrimitiveType shape, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go=GameObject.CreatePrimitive(shape); go.name=name;
            go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=size;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            if(name=="Skin") go.GetComponent<MeshFilter>().sharedMesh=MobileGeometry.Apple();
            else if(shape==PrimitiveType.Cube || name=="Body") go.GetComponent<MeshFilter>().sharedMesh=MobileGeometry.RoundedBox();
        }
        static void Create(string kind,float mass,Vector3 size,Material outside,Material inside,Material extra,AudioClip clip)
        {
            var go=new GameObject("MF_"+kind);
            try
            {
                go.AddComponent<Rigidbody>().mass=mass;
                go.AddComponent<BoxCollider>().size=size;
                var marker=Child(go.transform,"MF_Food_v1");
                Child(marker,"BitePoint");
                var stages=Child(marker,"Stages");
                for(int i=0;i<3;i++)
                {
                    var s=Child(stages,"Stage"+i);
                    float f=1-i*.28f;
                    if(kind=="Apple")
                    {
                        if(i==0) Part(s,PrimitiveType.Sphere,"Skin",Vector3.zero,size,outside);
                        else
                        {
                            Part(s,PrimitiveType.Sphere,"Skin",Vector3.left*size.x*(1-f)*.2f,new Vector3(size.x*f,size.y,size.z*f),outside);
                            Part(s,PrimitiveType.Sphere,"Flesh",Vector3.right*size.x*f*.27f,new Vector3(size.x*.16f,size.y*.75f,size.z*f*.8f),inside);
                        }
                        Part(s,PrimitiveType.Cylinder,"Stem",Vector3.up*size.y*.48f,new Vector3(.009f,.012f,.009f),extra);
                    }
                    else if(kind=="Sandwich")
                    {
                        Vector3 layer=new Vector3(size.x*f,size.y*.32f,size.z);
                        Part(s,PrimitiveType.Cube,"Bottom",Vector3.down*size.y*.33f,layer,outside);
                        Part(s,PrimitiveType.Cube,"Filling",Vector3.zero,new Vector3(layer.x,layer.y*.7f,layer.z),inside);
                        Part(s,PrimitiveType.Cube,"Cheese",Vector3.up*size.y*.1f,new Vector3(layer.x,layer.y*.2f,layer.z),extra);
                        Part(s,PrimitiveType.Cube,"Top",Vector3.up*size.y*.33f,layer,outside);
                    }
                    else
                    {
                        var shape=kind=="Bread"?PrimitiveType.Sphere:PrimitiveType.Cube;
                        Part(s,shape,"Body",Vector3.zero,new Vector3(size.x*f,size.y,size.z),outside);
                        if(i>0 && kind=="Bread") Part(s,PrimitiveType.Sphere,"CutFace",Vector3.right*size.x*f*.39f,new Vector3(.02f,size.y*.7f,size.z*.7f),inside);
                    }
                    s.gameObject.SetActive(i==0);
                }
                var e=Child(marker,"Effects").gameObject;
                var audio=e.AddComponent<AudioSource>(); audio.clip=clip; audio.playOnAwake=false;
                audio.spatialBlend=1; audio.volume=.55f; audio.maxDistance=3;
                var ps=e.AddComponent<ParticleSystem>(); var main=ps.main;
                main.loop=false; main.playOnAwake=false; main.maxParticles=24;
                main.startLifetime=.35f; main.startSpeed=.7f; main.startSize=.008f;
                main.startColor=inside.GetColor("_BaseColor"); main.gravityModifier=.6f;
                var emission=ps.emission; emission.enabled=false;
                var shapeModule=ps.shape; shapeModule.shapeType=ParticleSystemShapeType.Sphere; shapeModule.radius=.035f;
                var pr=ps.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial=inside;
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                PrefabUtility.SaveAsPrefabAsset(go,Root+"/MF_"+kind+".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}