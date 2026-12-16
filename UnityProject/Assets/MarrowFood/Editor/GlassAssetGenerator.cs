using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MarrowFood.Editor
{
    public static class GlassAssetGenerator
    {
        const string Root="Assets/MarrowFood/Generated";
        [MenuItem("MarrowFood/Generate Glassware")]
        public static void Generate()
        {
            Directory.CreateDirectory(Root); AssetDatabase.Refresh();
            Create(false,.037f,.085f);
            Create(true,.044f,.105f);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        }
        internal static LineRenderer AddStream(GameObject host)
        {
            var lr=host.AddComponent<LineRenderer>();
            var path=Root+"/Stream.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat==null)
            {
                var shader=Shader.Find("MarrowFood/MobileStream");
                if(shader==null) throw new InvalidOperationException("URP particle shader missing.");
                mat=new Material(shader); AssetDatabase.CreateAsset(mat,path);
            }
            var streamShader=Shader.Find("MarrowFood/MobileStream");
            if(streamShader==null) throw new InvalidOperationException("MobileStream shader missing.");
            mat.shader=streamShader; EditorUtility.SetDirty(mat);
            var splash=Child(host.transform,"Splash",Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            var main=splash.main;main.loop=false;main.playOnAwake=false;main.maxParticles=24;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.startLifetime=.28f;
            main.startSpeed=.5f;main.startSize=.006f;main.gravityModifier=.8f;
            var emission=splash.emission;emission.enabled=false;
            var shape=splash.shape;shape.shapeType=ParticleSystemShapeType.Hemisphere;shape.radius=.005f;
            splash.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
            splash.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            lr.sharedMaterial=mat; lr.useWorldSpace=true; lr.startWidth=.008f; lr.endWidth=.004f;
            lr.positionCount=2; lr.numCapVertices=2; lr.numCornerVertices=1;
            lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows=false; lr.enabled=false;
            return lr;
        }
        static Material Mat(string name,Color c,bool transparent)
        {
            string path=Root+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat!=null) return mat;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) throw new InvalidOperationException("URP Lit missing.");
            mat=new Material(shader); mat.SetColor("_BaseColor",c); mat.SetFloat("_Smoothness",.65f);
            if(transparent)
            {
                mat.SetFloat("_Surface",1); mat.SetFloat("_Blend",0);
                mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite",0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType","Transparent"); mat.renderQueue=3010; mat.SetFloat("_Cull",2);
            }
            AssetDatabase.CreateAsset(mat,path); return mat;
        }
        static Transform Child(Transform p,string name,Vector3 pos)
        {
            var t=new GameObject(name).transform; t.SetParent(p,false); t.localPosition=pos; return t;
        }
        static void MeshPart(Transform p,string name,Mesh mesh,Material mat)
        {
            var t=Child(p,name,Vector3.zero); t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        static Mesh Shell(string name,float r,float h)
        {
            string path=Root+"/"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path); if(existing!=null) return existing;
            const int n=32; var vertices=new List<Vector3>(); var indices=new List<int>();
            float inner=r-.003f;
            // Rings: outer base, outer rim, inner rim, inner base. Connect profile.
            float[] rs={r,r,inner,inner}; float[] ys={-h/2,h/2,h/2,-h/2+.005f};
            for(int k=0;k<4;k++) for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n; vertices.Add(new Vector3(Mathf.Cos(a)*rs[k],ys[k],Mathf.Sin(a)*rs[k]));
            }
            for(int k=0;k<3;k++) for(int i=0;i<n;i++)
            {
                int a=k*n+i,b=k*n+(i+1)%n,c=b+n,d=a+n;
                indices.Add(a);indices.Add(d);indices.Add(b);indices.Add(b);indices.Add(d);indices.Add(c);
            }
            int bottom=vertices.Count; vertices.Add(new Vector3(0,-h/2,0));
            int inside=vertices.Count; vertices.Add(new Vector3(0,-h/2+.005f,0));
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n; indices.Add(bottom);indices.Add(i);indices.Add(j);
                indices.Add(inside);indices.Add(3*n+j);indices.Add(3*n+i);
            }
            var m=new Mesh{name=name}; m.SetVertices(vertices);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
            AssetDatabase.CreateAsset(m,path);return m;
        }
        static void Create(bool mug,float r,float h)
        {
            string name=mug?"Mug":"Glass"; var root=new GameObject("MF_"+name);
            try
            {
                root.AddComponent<Rigidbody>().mass=mug?.26f:.16f;
                MeshPart(root.transform,"Shell",Shell(name+"Shell",r,h),
                    Mat(name+"MaterialV5",mug?new Color(.83f,.88f,.92f):new Color(.73f,.9f,.98f,.16f),!mug));
                var floor=root.AddComponent<BoxCollider>();floor.size=new Vector3(r*1.8f,.006f,r*1.8f);floor.center=Vector3.down*(h/2-.003f);
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.PI/4;var wall=Child(root.transform,"Wall"+i,new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r));
                    wall.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
                    var box=wall.gameObject.AddComponent<BoxCollider>(); box.size=new Vector3(.004f,h,r*.83f);
                }
                if(mug)
                {
                    var handle=Child(root.transform,"Handle",new Vector3(r+.012f,0,0));
                    var mat=Mat(name+"MaterialV5",Color.white,false);
                    for(int i=0;i<8;i++)
                    {
                        float a=i*Mathf.PI/4;var part=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        part.transform.SetParent(handle,false);part.transform.localPosition=new Vector3(Mathf.Cos(a)*.019f,Mathf.Sin(a)*.025f,0);
                        part.transform.localScale=Vector3.one*.013f;part.GetComponent<MeshRenderer>().sharedMaterial=mat;
                    }
                }
                var inlet=Child(root.transform,"MF_Inlet",Vector3.up*(h/2+.002f));
                // Inscribed square prevents acceptance outside the circular opening.
                var trigger=inlet.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;
                trigger.size=new Vector3((r-.005f)*1.414f,.008f,(r-.005f)*1.414f);
                var marker=Child(root.transform,"MF_Glass_v1",Vector3.zero);
                Child(marker,name,Vector3.zero); Child(marker,"Rim",Vector3.up*h/2);
                var liquid=GameObject.CreatePrimitive(PrimitiveType.Cylinder);liquid.name="Liquid";
                liquid.transform.SetParent(marker,false);liquid.transform.localPosition=Vector3.up*.0025f;
                liquid.transform.localScale=new Vector3((r-.004f)*2,(h-.009f)/2,(r-.004f)*2);
                UnityEngine.Object.DestroyImmediate(liquid.GetComponent<Collider>());
                liquid.GetComponent<MeshFilter>().sharedMesh=MobileGeometry.Liquid();
                var liquidShader=Shader.Find("MarrowFood/MobileLiquid");
                if(liquidShader==null) throw new InvalidOperationException("MobileLiquid shader missing.");
                string liquidPath=Root+"/LiquidV5.mat";
                var liquidMat=AssetDatabase.LoadAssetAtPath<Material>(liquidPath);
                if(liquidMat==null){liquidMat=new Material(liquidShader);AssetDatabase.CreateAsset(liquidMat,liquidPath);}
                liquid.GetComponent<MeshRenderer>().sharedMaterial=liquidMat;
                liquid.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                liquid.GetComponent<MeshRenderer>().enabled=false;
                AddStream(marker.gameObject);
                var audio=marker.gameObject.AddComponent<AudioSource>();audio.clip=SipClip();audio.playOnAwake=false;audio.spatialBlend=1;audio.volume=.5f;
                PrefabUtility.SaveAsPrefabAsset(root,Root+"/MF_"+name+".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        static AudioClip SipClip()
        {
            string path=Root+"/Sip.wav"; var existing=AssetDatabase.LoadAssetAtPath<AudioClip>(path); if(existing!=null) return existing;
            const int rate=22050,count=6600; var rng=new System.Random(451);
            using(var w=new BinaryWriter(File.Create(path)))
            {
                w.Write(new[]{'R','I','F','F'});w.Write(36+count*2);w.Write(new[]{'W','A','V','E','f','m','t',' '});w.Write(16);
                w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);
                w.Write(new[]{'d','a','t','a'});w.Write(count*2);
                double low=0;
                for(int i=0;i<count;i++)
                {
                    double t=(double)i/rate;low=.91*low+.09*(rng.NextDouble()*2-1);
                    double env=Math.Sin(Math.PI*i/count)*Math.Exp(-3*t);
                    double sample=(low*.6+Math.Sin(2*Math.PI*(190*t-160*t*t))*.09)*env;
                    w.Write((short)(Math.Max(-1,Math.Min(1,sample))*32767));
                }
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}