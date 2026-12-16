using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using SLZ.Marrow;
using SLZ.Marrow.Interaction;
using SLZ.Marrow.Pool;
using SLZ.Marrow.Warehouse;
using SLZ.MarrowEditor;

namespace MarrowFood.Editor
{
    // Requires Extended Marrow SDK package and its matching companion scripts.
    public static class MarrowIntegration
    {
        const string Generated="Assets/MarrowFood/Generated/";
        const string Authored="Assets/MarrowFood/Authored/";
        const string PalletPath=Authored+"MarrowFood.asset";
        static readonly string[] Names={"Apple","Bread","Sandwich","Cheese","Water","Juice","Milk","Glass","Mug"};

        [MenuItem("MarrowFood/SDK/Prepare Pallet")]
        public static void Prepare()
        {
            AllAssetGenerator.Generate();
            Directory.CreateDirectory(Authored); AssetDatabase.Refresh();
            var pallet=AssetDatabase.LoadAssetAtPath<Pallet>(PalletPath);
            if(pallet==null)
            {
                pallet=Pallet.CreatePallet("MarrowFood","roxas458");
                AssetDatabase.CreateAsset(pallet,PalletPath);
            }
            pallet.Version="0.8.3";
            foreach(string name in Names)
            {
                string dst=Authored+"MF_"+name+".prefab";
                // Keep authored copies and user tuning on subsequent runs.
                if(AssetDatabase.LoadAssetAtPath<GameObject>(dst)==null &&
                    !AssetDatabase.CopyAsset(Generated+"MF_"+name+".prefab",dst))
                    throw new InvalidOperationException("Could not copy "+name);
                var root=PrefabUtility.LoadPrefabContents(dst);
                try
                {
                    Configure(root,name);
                    PrefabUtility.SaveAsPrefabAsset(root,dst);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
                var crate=pallet.Crates.OfType<SpawnableCrate>().FirstOrDefault(c=>c.Title==name);
                if(crate==null)
                {
                    crate=Crate.CreateCrateT<SpawnableCrate>(pallet,name,new MarrowGameObject(AssetDatabase.AssetPathToGUID(dst)));
                    AssetDatabase.CreateAsset(crate,Authored+name+".crate.asset");
                    pallet.Crates.Add(crate);
                }
                crate.Pallet=pallet;
                crate.MainAsset=new MarrowGameObject(AssetDatabase.AssetPathToGUID(dst));
                EditorUtility.SetDirty(crate);
            }
            EditorUtility.SetDirty(pallet);AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Selection.activeObject=pallet;
            Debug.Log("MF_QUEST_PREPARE_COMPLETE: nine crates authored; validate surfaces and grips before packing.");
        }
        static T Ensure<T>(GameObject go) where T:Component
        { var found=go.GetComponent<T>();return found!=null?found:go.AddComponent<T>(); }
        static void Configure(GameObject root,string name)
        {
            var entity=Ensure<MarrowEntity>(root); Ensure<Poolee>(root);
            // Bind each native joint explicitly; the upstream population helper
            // can loop indefinitely on an existing MarrowJoint in this revision.
            foreach(var rb in root.GetComponentsInChildren<Rigidbody>(true))
            {
                Ensure<MarrowBody>(rb.gameObject);
                var native=rb.GetComponents<ConfigurableJoint>();
                var wrappers=rb.GetComponents<MarrowJoint>();
                if(wrappers.Length>native.Length)
                    throw new InvalidOperationException("Unexpected extra MarrowJoint on "+rb.name);
                for(int i=0;i<native.Length;i++)
                {
                    var wrapper=i<wrappers.Length?wrappers[i]:rb.gameObject.AddComponent<MarrowJoint>();
                    var serialized=new SerializedObject(wrapper);
                    var field=serialized.FindProperty("_configurableJoint");
                    if(field==null)throw new InvalidOperationException("Unsupported SDK: missing MarrowJoint._configurableJoint");
                    field.objectReferenceValue=native[i];
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            foreach(var rb in root.GetComponentsInChildren<Rigidbody>(true))
            {
                var host=Ensure<InteractableHost>(rb.gameObject);
                var impact=Ensure<ImpactProperties>(rb.gameObject);
                impact.decalType=ImpactProperties.DecalType.None;
                var grip=rb.GetComponent<SphereGrip>();
                if(grip==null)
                {
                    grip=rb.gameObject.AddComponent<SphereGrip>();
                    grip.autoConfigure=true; grip.targetTransform=rb.transform;
                    grip.primaryMovementAxis=Vector3.up; grip.secondaryMovementAxis=Vector3.forward;
                    grip.gripOptions=InteractionOptions.MultipleHands|InteractionOptions.SwitchHands;
                    grip.priority=1; grip.isThrowable=true;
                    grip.minBreakForce=100;grip.maxBreakForce=500;
                    grip.defaultGripDistance=.06f;grip.radius=rb.transform==root.transform?.045f:.017f;
                    grip.handleAmplifyCurve=AnimationCurve.Linear(0,1,1,1);
                }
                if(grip.handPose==null)
                    grip.handPose=LoadPose(rb.transform==root.transform?"SphereGrip":"PinchGrip");
                grip.gripColliders=rb.GetComponentsInChildren<Collider>(true)
                    .Where(c=>!c.isTrigger && c.attachedRigidbody==rb).ToArray();
                if(grip.gripColliders.Length==0)throw new InvalidOperationException("No grip colliders on "+rb.name);
                // Only apply user-selected, resolvable surface cards; never invent a barcode.
                string env=Environment.GetEnvironmentVariable("MF_SURFACE_"+name.ToUpperInvariant());
                if(!string.IsNullOrWhiteSpace(env))
                {
                    var card=new DataCardReference<SurfaceDataCard>(env);
                    if(!card.TryGetDataCard(out var data)||data==null)
                        throw new InvalidOperationException("Unknown surface card for "+name+": "+env);
                    impact.SurfaceDataCard=card;
                    foreach(var collider in grip.gripColliders)
                        collider.sharedMaterial=data.PhysicsMaterial.EditorAsset;
                }
                EditorUtility.SetDirty(host);EditorUtility.SetDirty(grip);EditorUtility.SetDirty(impact);
            }
            entity.ValidateComponent();
        }

        static HandPose LoadPose(string name)
        {
            string exact="Assets/ExtendedSDK/Data/HandPose/"+name+".asset";
            var pose=AssetDatabase.LoadAssetAtPath<HandPose>(exact);
            if(pose!=null)return pose;
            var matches=AssetDatabase.FindAssets(name+" t:HandPose")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p=>Path.GetFileNameWithoutExtension(p)==name)
                .Select(AssetDatabase.LoadAssetAtPath<HandPose>).Where(p=>p!=null).ToArray();
            if(matches.Length!=1)
                throw new InvalidOperationException("Expected exactly one SDK hand pose: "+name);
            return matches[0];
        }

        [MenuItem("MarrowFood/SDK/List Surface Cards")]
        public static void ListSurfaceCards()
        {
            if(!AssetWarehouse.ready)
                throw new InvalidOperationException("Load the Marrow warehouse in Unity first.");
            foreach(var card in AssetWarehouse.Instance.GetDataCards().OfType<SurfaceDataCard>().OrderBy(c=>c.Title))
                Debug.Log(card.Title+" | "+card.Barcode.ID);
        }

        [MenuItem("MarrowFood/SDK/Validate Pallet")]
        public static void Validate()
        {
            var pallet=AssetDatabase.LoadAssetAtPath<Pallet>(PalletPath);
            if(pallet==null||pallet.Crates.Count!=Names.Length)throw new InvalidOperationException("Prepare all nine crates first.");
            var barcodes=new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach(string name in Names)
            {
                var crate=pallet.Crates.OfType<SpawnableCrate>().Single(c=>c.Title==name);
                if(string.IsNullOrEmpty(crate.Barcode.ID)||!barcodes.Add(crate.Barcode.ID))throw new InvalidOperationException("Missing/duplicate crate barcode: "+name);
                var root=crate.MainGameObject.EditorAsset;
                if(root==null||root.GetComponent<MarrowEntity>()==null||root.GetComponent<Poolee>()==null)
                    throw new InvalidOperationException("Missing entity/poolee: "+name);
                foreach(var rb in root.GetComponentsInChildren<Rigidbody>(true))
                {
                    var grip=rb.GetComponent<SphereGrip>();var impact=rb.GetComponent<ImpactProperties>();
                    if(grip==null||grip.handPose==null||grip.gripColliders==null||grip.gripColliders.Length==0||
                        rb.GetComponent<InteractableHost>()==null||rb.GetComponent<MarrowBody>()==null)
                        throw new InvalidOperationException("Incomplete grip/body: "+rb.name);
                    if(rb.GetComponents<ConfigurableJoint>().Length!=rb.GetComponents<MarrowJoint>().Length)
                        throw new InvalidOperationException("Joint metadata mismatch: "+rb.name);
                    if(impact==null||impact.SurfaceDataCard==null||!impact.SurfaceDataCard.TryGetDataCard(out var card)||card==null)
                        throw new InvalidOperationException("Assign a valid SurfaceDataCard to "+name+"/"+rb.name);
                }
            }
        }

        [MenuItem("MarrowFood/SDK/Check Shaders")]
        public static void ValidateShaders()
        {
            foreach(string name in new[]{"MarrowFood/MobileLiquid","MarrowFood/MobileStream"})
            {
                var shader=Shader.Find(name);
                if(shader==null||ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException("Shader missing or has import errors: "+name);
            }
            Debug.Log("Mobile shaders present; final Android variants still require successful bundle packing.");
        }

        [MenuItem("MarrowFood/SDK/Pack Quest")]
        public static void PackQuest()
        {
            Validate();
            ValidateShaders();
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new InvalidOperationException("Switch Unity build target to Android first (batch: -buildTarget Android).");
            var pallet=AssetDatabase.LoadAssetAtPath<Pallet>(PalletPath);
            if(!PalletPackerEditor.PackPallet(pallet,out var result)||result==null||!string.IsNullOrEmpty(result.Error))
                throw new InvalidOperationException("Marrow pack failed: "+result?.Error);
            string packed=Path.GetFullPath(AddressablesManager.EvaluateProfileValueBuildPathForPallet(pallet,AddressablesManager.ProfilePalletID)).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if(!Directory.Exists(packed)||!File.Exists(Path.Combine(packed,"pallet.json")))
                throw new InvalidOperationException("Packed pallet.json not found: "+packed);
            string output=Environment.GetEnvironmentVariable("MF_PALLET_OUTPUT");
            if(!string.IsNullOrWhiteSpace(output))
            {
                Directory.CreateDirectory(output);
                foreach(var f in Directory.GetFiles(packed,"*",SearchOption.AllDirectories))
                {
                    string target=Path.Combine(output,f.Substring(packed.Length+1));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(f,target,true);
                }
            }
            Debug.Log("MF_QUEST_PACK_COMPLETE: "+packed);
        }
    }
}