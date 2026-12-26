using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    public static class WorldFeedbackSetup
    {
        const string Art="Assets/Lostshard/Art/Resources";
        static Material Material(string name,Color color)
        {
            var path=Art+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.name=name;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(m);return m;
        }
        static void Part(Transform parent,string name,Mesh mesh,Material material,Vector3 position,Vector3 scale,Quaternion rotation)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;go.transform.localRotation=rotation;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
        static Mesh Leaf()
        {
            var path=Art+"/Bush leaf.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh!=null)return mesh;
            mesh=new Mesh{name="Pointed berry leaf"};mesh.vertices=new[]{Vector3.zero,new Vector3(-.34f,0,.5f),Vector3.forward,new Vector3(.34f,0,.5f),new Vector3(0,.12f,.5f),new Vector3(0,-.04f,.5f)};
            mesh.triangles=new[]{0,1,4,1,2,4,2,3,4,3,0,4,0,5,1,1,5,2,2,5,3,3,5,0};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static GameObject Bush()
        {
            var root=new GameObject("Berry bush");var leaf=Leaf();var rock=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Stone outcrop.asset");
            var foliage=Material("Berry foliage",new Color(.23f,.43f,.15f));var tips=Material("Berry leaf tips",new Color(.35f,.58f,.22f));var wood=Material("Berry branches",new Color(.25f,.15f,.08f));var fruit=Material("Ripe berries",new Color(.48f,.035f,.055f));
            var cylinder=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            for(int stem=0;stem<7;stem++)
            {
                float angle=stem*Mathf.PI*2/7;var end=new Vector3(Mathf.Cos(angle)*.38f,.65f+stem%3*.1f,Mathf.Sin(angle)*.34f);var start=new Vector3(0,.04f,0);
                Part(root.transform,"Woody stem",cylinder,wood,(start+end)*.5f,new Vector3(.035f,Vector3.Distance(start,end)*.5f,.035f),Quaternion.FromToRotation(Vector3.up,end-start));
                for(int l=0;l<10;l++)
                {
                    float t=.27f+l*.067f;var point=Vector3.Lerp(start,end,t);var yaw=stem*51+l*137;var size=.35f+(l%3)*.04f;
                    Part(root.transform,"Pointed leaf",leaf,l%3==0?tips:foliage,point,new Vector3(size,size,size),Quaternion.Euler(-20-l%3*12,yaw,0));
                }
                for(int b=0;b<3;b++)Part(root.transform,"Berry cluster",rock,fruit,end*.78f+new Vector3((b-1)*.055f,-.06f,b%2*.04f),Vector3.one*.075f,Quaternion.Euler(0,b*37,0));
            }
            var collider=root.AddComponent<BoxCollider>();collider.center=new Vector3(0,.5f,0);collider.size=new Vector3(1.15f,1,1.1f);
            PrefabUtility.SaveAsPrefabAsset(root,Art+"/Berry bush.prefab");return root;
        }
        public static void PunchPosture(SkeletonCharacterVisual visual)
        {
            const string folder="Assets/Lostshard/Characters/Skeletons/Animations/Meshy";
            var path=folder+"/Punch running posture.mask";var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if(mask==null){mask=new AvatarMask{name="Running punch upper body"};AssetDatabase.CreateAsset(mask,path);}
            for(int p=0;p<(int)AvatarMaskBodyPart.LastBodyPart;p++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)p,false);
            foreach(var part in new[]{AvatarMaskBodyPart.Body,AvatarMaskBodyPart.Head,AvatarMaskBodyPart.LeftArm,AvatarMaskBodyPart.LeftFingers})mask.SetHumanoidBodyPartActive(part,true);
            var run=AssetDatabase.LoadAllAssetsAtPath(folder+"/Meshy action donor.fbx").OfType<AnimationClip>().First(c=>c.name=="Run_02");
            for(int v=0;v<3;v++)
            {
                var controller=(AnimatorController)visual.AnimatorForVariant(v).runtimeAnimatorController;
                var layer=controller.layers.FirstOrDefault(l=>l.name=="Punch posture");
                if(layer==null){var machine=new AnimatorStateMachine{name="Punch posture"};AssetDatabase.AddObjectToAsset(machine,controller);controller.AddLayer(new AnimatorControllerLayer{name="Punch posture",stateMachine=machine,avatarMask=mask,defaultWeight=0});layer=controller.layers.Last();}
                var state=layer.stateMachine.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Running upper body");if(state==null)state=layer.stateMachine.AddState("Running upper body");
                state.motion=run;state.speed=run.length/.48f;state.writeDefaultValues=false;layer.stateMachine.defaultState=state;EditorUtility.SetDirty(controller);
            }
            EditorUtility.SetDirty(mask);
        }
        [MenuItem("Lostshard/Characters/Record running punch framing")]
        public static void RecordPunchFraming()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            var path="Assets/Lostshard/Characters/Skeletons/Animations/Meshy/Running punch view.asset";
            var reference=AssetDatabase.LoadAssetAtPath<PunchViewReference>(path);if(reference==null){reference=ScriptableObject.CreateInstance<PunchViewReference>();AssetDatabase.CreateAsset(reference,path);}
            reference.variants=new PunchViewReference.Samples[3];
            var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab"));go.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                var visual=go.GetComponent<SkeletonCharacterVisual>();
                for(int v=0;v<3;v++)
                {
                    var animator=visual.AnimatorForVariant(v);animator.transform.parent.gameObject.SetActive(true);animator.Rebind();animator.SetFloat("Speed",6);animator.SetFloat("GaitRate",1);animator.SetBool("Grounded",true);
                    var sample=new PunchViewReference.Samples{positions=new Vector3[49],rotations=new Quaternion[49]};reference.variants[v]=sample;
                    for(int frame=0;frame<49;frame++)
                    {
                        float phase=frame/48f;animator.Play("Locomotion",0,phase);animator.Play("Punch",1,phase);animator.SetLayerWeight(1,1);var layer=animator.GetLayerIndex("Punch posture");animator.Play("Running upper body",layer,phase);animator.SetLayerWeight(layer,1);animator.Update(0);
                        var wrist=animator.GetBoneTransform(HumanBodyBones.RightHand);sample.positions[frame]=animator.transform.InverseTransformPoint(wrist.position);sample.rotations[frame]=Quaternion.Inverse(animator.transform.rotation)*wrist.rotation;
                    }
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(go);}
            var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>(FindObjectsInactive.Include);var serialized=new SerializedObject(hands);serialized.FindProperty("punchViewReference").objectReferenceValue=reference;serialized.ApplyModifiedProperties();EditorUtility.SetDirty(reference);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(hands.gameObject.scene);EditorSceneManager.SaveScene(hands.gameObject.scene);
        }
        [MenuItem("Lostshard/World/Apply approved resource and feel feedback")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            var visual=UnityEngine.Object.FindFirstObjectByType<SkeletonCharacterVisual>();PunchPosture(visual);
            var bush=Bush();
            try
            {
                foreach(var node in UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None))
                {
                    var kind=node.DisplayName;if(kind!="Berries"&&kind!="Stone"&&kind!="LooseStone"&&kind!="Copper"&&kind!="Iron"&&kind!="Coal"&&kind!="Clay")continue;
                    var root=node.transform.Find("Resource visual");
                    foreach(Transform child in root.Cast<Transform>().ToArray())Undo.DestroyObjectImmediate(child.gameObject);
                    if(kind=="Berries"){var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art+"/Berry bush.prefab"));instance.transform.SetParent(root,false);Undo.RegisterCreatedObjectUndo(instance,"Berry bush");continue;}
                    var color=kind switch{"Copper"=>new Color(.57f,.29f,.13f),"Iron"=>new Color(.39f,.45f,.50f),"Coal"=>new Color(.10f,.12f,.14f),"Clay"=>new Color(.50f,.27f,.18f),_=>new Color(.36f,.39f,.38f)};
                    var material=Material("Outcrop "+kind,color);var rock=new GameObject(kind+" outcrop",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));rock.transform.SetParent(root,false);
                    rock.transform.localPosition=new Vector3(0,.48f,0);rock.transform.localScale=kind=="LooseStone"?new Vector3(.65f,.48f,.60f):new Vector3(1.35f,.96f,1.10f);
                    rock.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Stone outcrop.asset");rock.GetComponent<MeshRenderer>().sharedMaterial=material;var collider=rock.GetComponent<MeshCollider>();collider.sharedMesh=rock.GetComponent<MeshFilter>().sharedMesh;collider.convex=true;
                    PrefabUtility.SaveAsPrefabAsset(rock,Art+"/"+kind+" outcrop.prefab");Undo.RegisterCreatedObjectUndo(rock,"Resource outcrop");
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(bush);}
            var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var boundary=session.GetComponent<PlotBoundaryNotifications>();if(boundary==null)boundary=Undo.AddComponent<PlotBoundaryNotifications>(session.gameObject);
            var data=new SerializedObject(boundary);data.FindProperty("session").objectReferenceValue=session;data.FindProperty("gameplay").objectReferenceValue=session.GetComponent<LostshardGameplay>();data.FindProperty("ui").objectReferenceValue=session.GetComponent<PlaytestInterface>();
            var areas=data.FindProperty("protectedAreas");areas.arraySize=2;
            var order=areas.GetArrayElementAtIndex(0);order.FindPropertyRelative("name").stringValue="Order";var regions=order.FindPropertyRelative("regions");regions.arraySize=4;
            regions.GetArrayElementAtIndex(0).rectValue=Rect.MinMaxRect(2.5f+(-23-2.5f)*1.68f,44.3f+(21-44.3f)*1.58f,2.5f+(30-2.5f)*1.68f,44.3f+(68-44.3f)*1.58f);
            var wards=new[]{new Vector4(-33,33,14,15),new Vector4(37,50,15,16),new Vector4(2.5f,79,24,13)};
            for(int i=0;i<3;i++){var w=wards[i];var x=2.5f+(w.x-2.5f)*1.68f;var z=44.3f+(w.y-44.3f)*1.58f;regions.GetArrayElementAtIndex(i+1).rectValue=new Rect(x-w.z*1.68f,z-w.w*1.58f,w.z*3.36f,w.w*3.16f);}
            var chaos=areas.GetArrayElementAtIndex(1);chaos.FindPropertyRelative("name").stringValue="Chaos";var cr=chaos.FindPropertyRelative("regions");cr.arraySize=1;cr.GetArrayElementAtIndex(0).rectValue=Rect.MinMaxRect(7,-57,55,-9);data.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(session.gameObject.scene);EditorSceneManager.SaveScene(session.gameObject.scene);
        }
    }
}
