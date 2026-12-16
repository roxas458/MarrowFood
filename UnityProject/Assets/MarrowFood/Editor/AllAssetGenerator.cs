using System;
using UnityEditor;
using UnityEngine;
namespace MarrowFood.Editor
{
    public static class AllAssetGenerator
    {
        static readonly string[] Names={"Apple","Bread","Sandwich","Cheese","Water","Juice","Milk","Glass","Mug"};
        [MenuItem("MarrowFood/Generate All Nine Items")]
        public static void Generate()
        {
            // Generated prefabs are overwritten: use copies for authored SDK grips.
            FoodAssetGenerator.Generate(); DrinkAssetGenerator.Generate(); GlassAssetGenerator.Generate(); Validate();
        }
        [MenuItem("MarrowFood/Validate Generated Prefabs")]
        public static void Validate()
        {
            int errors=0;
            for(int i=0;i<Names.Length;i++)
            {
                string name=Names[i];
                var go=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MarrowFood/Generated/MF_"+name+".prefab");
                if(go==null){Debug.LogError("Missing "+name);errors++;continue;}
                bool valid=go.GetComponent<Rigidbody>()!=null && go.GetComponentsInChildren<Collider>(true).Length>0;
                var marker=go.transform.Find(i<4?"MF_Food_v1":i<7?"MF_Drink_v1":"MF_Glass_v1");
                valid &= marker!=null;
                if(marker!=null)
                {
                    if(i<4) valid &= marker.Find("BitePoint")!=null && marker.Find("Stages/Stage0")!=null && marker.Find("Stages/Stage1")!=null && marker.Find("Stages/Stage2")!=null && marker.Find("Effects")!=null;
                    else
                    {
                        valid &= marker.GetComponent<LineRenderer>()!=null && marker.Find("Splash")!=null;
                        if(i<7)
                        {
                            var cap=go.transform.Find("Cap");
                            valid &= marker.Find("PourPoint")!=null && cap!=null && cap.GetComponent<ConfigurableJoint>()!=null && cap.GetComponent<Rigidbody>()!=null;
                        }
                        else
                        {
                            var inlet=go.transform.Find("MF_Inlet");var liquid=marker.Find("Liquid");
                            valid &= inlet!=null && inlet.GetComponent<Collider>()!=null && inlet.GetComponent<Collider>().isTrigger && marker.Find("Rim")!=null && liquid!=null;
                            if(liquid!=null)
                            {
                                var renderer=liquid.GetComponent<Renderer>();
                                valid &= renderer!=null && renderer.sharedMaterial!=null && renderer.sharedMaterial.shader.name=="MarrowFood/MobileLiquid";
                            }
                        }
                    }
                }
                if(!valid){Debug.LogError("Invalid generated prefab: "+name,go);errors++;}
                else Debug.Log("Generated contract OK: "+name,go);
            }
            if(errors>0)throw new InvalidOperationException(errors+" generated prefabs failed validation.");
            Debug.Log("Nine generated prefab contracts passed. Marrow Grip, ImpactProperties and crates still require authoring/validation.");
        }
    }
}