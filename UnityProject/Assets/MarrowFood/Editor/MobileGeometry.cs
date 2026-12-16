using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace MarrowFood.Editor
{
    internal static class MobileGeometry
    {
        const string Root="Assets/MarrowFood/Generated/";
        // Reusable lathe mesh, profile x=radius,y=height, normalized dimensions.
        internal static Mesh Lathe(string name,Vector2[] profile,int segments=20)
        {
            var v=new List<Vector3>(); var uv=new List<Vector2>(); var t=new List<int>();
            for(int j=0;j<profile.Length;j++) for(int i=0;i<=segments;i++)
            {
                float a=i*2*Mathf.PI/segments;
                v.Add(new Vector3(profile[j].x*Mathf.Cos(a),profile[j].y,profile[j].x*Mathf.Sin(a)));
                uv.Add(new Vector2((float)i/segments,(float)j/(profile.Length-1)));
            }
            for(int j=0;j<profile.Length-1;j++) for(int i=0;i<segments;i++)
            {
                int a=j*(segments+1)+i,b=a+1,c=b+segments+1,d=a+segments+1;
                t.Add(a);t.Add(d);t.Add(b);t.Add(b);t.Add(d);t.Add(c);
            }
            return Save(name,v,t,uv);
        }
        internal static Mesh Apple()
        {
            return Lathe("AppleProfileV5",new[]{new Vector2(0,-.43f),new Vector2(.16f,-.5f),new Vector2(.36f,-.4f),new Vector2(.46f,-.2f),new Vector2(.5f,.08f),new Vector2(.47f,.31f),new Vector2(.34f,.48f),new Vector2(.18f,.5f),new Vector2(0,.39f)});
        }
        internal static Mesh Bottle()
        {
            return Lathe("BottleProfileV5",new[]{new Vector2(0,-.5f),new Vector2(.44f,-.5f),new Vector2(.5f,-.44f),new Vector2(.5f,-.3f),new Vector2(.47f,-.27f),new Vector2(.5f,-.24f),new Vector2(.5f,.18f),new Vector2(.46f,.29f),new Vector2(.29f,.42f),new Vector2(.18f,.5f),new Vector2(0,.5f)});
        }
        internal static Mesh RoundedBox()
        {
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            Vector3[] normals={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            const int n=6;
            foreach(var normal in normals)
            {
                Vector3 axis=Mathf.Abs(normal.y)>.5f?Vector3.right:Vector3.up;
                Vector3 u=Vector3.Cross(axis,normal),w=Vector3.Cross(normal,u);
                int start=v.Count;
                for(int y=0;y<=n;y++) for(int x=0;x<=n;x++)
                {
                    Vector3 p=normal*.5f+u*(x/(float)n-.5f)+w*(y/(float)n-.5f);
                    Vector3 inner=new Vector3(Mathf.Clamp(p.x,-.4f,.4f),Mathf.Clamp(p.y,-.4f,.4f),Mathf.Clamp(p.z,-.4f,.4f));
                    v.Add(inner+(p-inner).normalized*.1f);uv.Add(new Vector2(x/(float)n,y/(float)n));
                }
                for(int y=0;y<n;y++) for(int x=0;x<n;x++)
                {
                    int a=start+y*(n+1)+x,b=a+1,d=a+n+1,c=d+1;
                    t.Add(a);t.Add(b);t.Add(d);t.Add(b);t.Add(c);t.Add(d);
                }
            }
            return Save("RoundedBoxV5",v,t,uv);
        }
        internal static Mesh Liquid()
        {
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            const int n=32;
            for(int j=0;j<2;j++) for(int i=0;i<n;i++)
            {
                float a=i*2*Mathf.PI/n;
                v.Add(new Vector3(.5f*Mathf.Cos(a),j==0?-1:1,.5f*Mathf.Sin(a)));uv.Add(Vector2.zero);
            }
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;t.Add(i);t.Add(i+n);t.Add(j);t.Add(j);t.Add(i+n);t.Add(j+n);
            }
            int center=v.Count;v.Add(Vector3.down);uv.Add(Vector2.zero);
            for(int i=0;i<n;i++){t.Add(center);t.Add(i);t.Add((i+1)%n);}
            int q=v.Count;
            v.Add(new Vector3(-1,0,-1));v.Add(new Vector3(-1,0,1));v.Add(new Vector3(1,0,1));v.Add(new Vector3(1,0,-1));
            for(int i=0;i<4;i++) uv.Add(Vector2.right);
            t.Add(q);t.Add(q+1);t.Add(q+2);t.Add(q);t.Add(q+2);t.Add(q+3);
            return Save("LiquidCylinderV5",v,t,uv);
        }
        static Mesh Save(string name,List<Vector3> v,List<int> t,List<Vector2> uv)
        {
            string path=Root+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old!=null)return old;
            var m=new Mesh{name=name};m.SetVertices(v);m.SetTriangles(t,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateBounds();
            AssetDatabase.CreateAsset(m,path);return m;
        }
    }
}