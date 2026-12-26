using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lostshard.UnityGame.Editor
{
    public static class AnimatedArmsSetup
    {
        const string Folder="Assets/Lostshard/Characters/Skeletons";
        static readonly string[] Names={"Blue","Grey","Red"};
        static T Save<T>(T value,string path) where T:UnityEngine.Object
        {
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(existing==null){AssetDatabase.CreateAsset(value,path);return value;}
            // Mesh APIs notify the skinning/GPU buffers; CopySerialized alone leaves stale vertex strides.
            if(value is Mesh mesh && existing is Mesh stored)
            {
                stored.Clear();stored.indexFormat=mesh.indexFormat;stored.vertices=mesh.vertices;stored.normals=mesh.normals;stored.uv=mesh.uv;stored.tangents=mesh.tangents;
                stored.bindposes=mesh.bindposes;stored.boneWeights=mesh.boneWeights;stored.triangles=mesh.triangles;stored.bounds=mesh.bounds;stored.UploadMeshData(false);
                stored.ClearBlendShapes();
                for(int shape=0;shape<mesh.blendShapeCount;shape++)for(int frame=0;frame<mesh.GetBlendShapeFrameCount(shape);frame++)
                {
                    var dv=new Vector3[mesh.vertexCount];var dn=new Vector3[mesh.vertexCount];var dt=new Vector3[mesh.vertexCount];mesh.GetBlendShapeFrameVertices(shape,frame,dv,dn,dt);
                    stored.AddBlendShapeFrame(mesh.GetBlendShapeName(shape),mesh.GetBlendShapeFrameWeight(shape,frame),dv,dn,dt);
                }
                UnityEngine.Object.DestroyImmediate(value);EditorUtility.SetDirty(existing);return existing;
            }
            EditorUtility.CopySerialized(value,existing);UnityEngine.Object.DestroyImmediate(value);EditorUtility.SetDirty(existing);return existing;
        }
        static void Constant(AnimationClip clip,string name,float value,float breathe=0)
        {
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),name),
                new AnimationCurve(new Keyframe(0,value),new Keyframe(1,value+breathe),new Keyframe(2,value)));
        }
        static void Idle(string name,Animator animator)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/Animations/"+name+" Idle.anim");
            clip.name=name+" Idle";
            foreach(var binding in AnimationUtility.GetCurveBindings(clip))
            {
                var key=binding.propertyName;
                if(key.StartsWith("Spine ")||key.StartsWith("Chest ")||key.StartsWith("UpperChest ")||key.Contains("Lower Leg Twist")||key.StartsWith("Neck ")||key.StartsWith("Head "))Constant(clip,key,0,key=="Chest Front-Back"?.006f:0);
            }
            Constant(clip,"RootT.x",0);Constant(clip,"RootT.z",0);
            Constant(clip,"RootQ.x",0);Constant(clip,"RootQ.y",0);Constant(clip,"RootQ.z",0);Constant(clip,"RootQ.w",1);
            Constant(clip,"Left Shoulder Front-Back",0);Constant(clip,"Right Shoulder Front-Back",0);
            // Symmetric relaxed arms, without retaining the first frame of a walking stride.
            foreach(var side in new[]{"Left","Right"})
            {
                Constant(clip,side+" Shoulder Down-Up",0);Constant(clip,side+" Arm Down-Up",-.72f);
                Constant(clip,side+" Arm Front-Back",0);Constant(clip,side+" Arm Twist In-Out",-.2f);
                Constant(clip,side+" Forearm Stretch",.75f);Constant(clip,side+" Forearm Twist In-Out",0);
                Constant(clip,side+" Hand Down-Up",0);Constant(clip,side+" Hand In-Out",0);
            }
            EditorUtility.SetDirty(clip);
            animator.Rebind();animator.SetBool("Grounded",true);animator.SetFloat("GaitRate",1);animator.SetFloat("Speed",0);animator.Play("Locomotion",0,0);animator.Update(0);
            var min=float.MaxValue;
            foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh=new Mesh();skin.BakeMesh(mesh,true);
                foreach(var v in mesh.vertices)min=Mathf.Min(min,skin.transform.TransformPoint(v).y);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            var root=AnimationUtility.GetCurveBindings(clip).First(b=>b.propertyName=="RootT.y");
            var height=AnimationUtility.GetEditorCurve(clip,root).Evaluate(0);
            Constant(clip,"RootT.y",height-min/animator.humanScale);EditorUtility.SetDirty(clip);
        }
        static void Punch(string name,Animator animator)
        {
            animator.Rebind();animator.SetBool("Grounded",true);animator.SetFloat("Speed",0);animator.SetFloat("GaitRate",1);
            if(animator.layerCount>1)animator.SetLayerWeight(1,0);animator.Play("Locomotion",0,0);animator.Update(0);
            var handler=new HumanPoseHandler(animator.avatar,animator.transform);var neutral=new HumanPose();handler.GetHumanPose(ref neutral);
            var upper=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);var wrist=animator.GetBoneTransform(HumanBodyBones.RightHand);
            float[] Pose(Vector3 offset)
            {
                handler.SetHumanPose(ref neutral);
                var a=upper.position;float first=Vector3.Distance(a,lower.position),second=Vector3.Distance(lower.position,wrist.position);
                var target=a+offset*animator.humanScale;var direction=(target-a).normalized;var distance=Mathf.Min(Vector3.Distance(a,target),first+second-.003f);target=a+direction*distance;
                var bend=Vector3.ProjectOnPlane(Vector3.right,direction).normalized;
                float along=(first*first+distance*distance-second*second)/(2*distance),height=Mathf.Sqrt(Mathf.Max(0,first*first-along*along));
                var elbow=a+direction*along+bend*height;
                upper.rotation=Quaternion.FromToRotation(lower.position-a,elbow-a)*upper.rotation;
                lower.rotation=Quaternion.FromToRotation(wrist.position-lower.position,target-lower.position)*lower.rotation;
                var pose=new HumanPose();handler.GetHumanPose(ref pose);return pose.muscles;
            }
            var chamberPose=Pose(new Vector3(.08f,-.18f,-.06f));var extendPose=Pose(new Vector3(-.10f,-.035f,.48f));
            handler.SetHumanPose(ref neutral);handler.Dispose();
            var clip=new AnimationClip{name=name+" Punch",frameRate=60};
            void Muscle(string muscle,float rest,float chamber,float extend)
            {
                var curve=new AnimationCurve(new Keyframe(0,rest),new Keyframe(.065f,chamber),new Keyframe(.15f,extend),new Keyframe(.19f,extend),new Keyframe(.36f,rest));
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),muscle),curve);
            }
            for(int i=0;i<HumanTrait.MuscleCount;i++)
            {
                var muscle=HumanTrait.MuscleName[i];
                if(muscle.StartsWith("Right Shoulder ")||muscle.StartsWith("Right Arm ")||muscle.StartsWith("Right Forearm ")||muscle.StartsWith("Right Hand "))Muscle(muscle,neutral.muscles[i],chamberPose[i],extendPose[i]);
            }
            foreach(var finger in new[]{"Thumb","Index","Middle","Ring","Little"})
            {
                for(int joint=1;joint<=3;joint++)Muscle("RightHand."+finger+"."+joint+" Stretched",0,-.80f,-.80f);
                Muscle("RightHand."+finger+".Spread",0,0,0);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=false;settings.startTime=0;settings.stopTime=.36f;AnimationUtility.SetAnimationClipSettings(clip,settings);
            clip=Save(clip,Folder+"/Animations/"+name+" Punch.anim");
            var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(Folder+"/Animations/Right arm mask.mask");
            if(mask==null)
            {
                mask=new AvatarMask{name="Right arm only"};
                for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
                mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm,true);mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers,true);
                AssetDatabase.CreateAsset(mask,Folder+"/Animations/Right arm mask.mask");
            }
            var controller=(AnimatorController)animator.runtimeAnimatorController;
            var layer=controller.layers.FirstOrDefault(l=>l.name=="Right arm strike");
            if(layer==null)
            {
                var machine=new AnimatorStateMachine{name="Right arm strike"};AssetDatabase.AddObjectToAsset(machine,controller);
                layer=new AnimatorControllerLayer{name="Right arm strike",stateMachine=machine,defaultWeight=0,blendingMode=AnimatorLayerBlendingMode.Override,avatarMask=mask};controller.AddLayer(layer);
            }
            var state=layer.stateMachine.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Punch");if(state==null)state=layer.stateMachine.AddState("Punch");
            state.motion=clip;state.writeDefaultValues=false;layer.stateMachine.defaultState=state;EditorUtility.SetDirty(controller);
        }
        internal static Mesh Arms(string name,SkinnedMeshRenderer skin,Animator animator,bool forearmsOnly=false)
        {
            var original=skin.sharedMesh;var weights=original.boneWeights;var bones=skin.bones;
            var left=animator.GetBoneTransform(forearmsOnly?HumanBodyBones.LeftLowerArm:HumanBodyBones.LeftUpperArm);var right=animator.GetBoneTransform(forearmsOnly?HumanBodyBones.RightLowerArm:HumanBodyBones.RightUpperArm);
            bool IsArm(int bone)=>bones[bone].IsChildOf(left)||bones[bone].IsChildOf(right);
            var accepted=weights.Select(w=>(IsArm(w.boneIndex0)?w.weight0:0)+(IsArm(w.boneIndex1)?w.weight1:0)+(IsArm(w.boneIndex2)?w.weight2:0)+(IsArm(w.boneIndex3)?w.weight3:0)>.45f).ToArray();
            var old=original.triangles;var indices=new Dictionary<int,int>();var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var tangents=new List<Vector4>();var bw=new List<BoneWeight>();var tri=new List<int>();
            var vertices=original.vertices;var normals=original.normals;var uvs=original.uv;var ts=original.tangents;
            for(int i=0;i<old.Length;i+=3)
            {
                if(!accepted[old[i]]||!accepted[old[i+1]]||!accepted[old[i+2]])continue;
                for(int j=0;j<3;j++)
                {
                    int source=old[i+j];if(!indices.TryGetValue(source,out int index))
                    {
                        index=v.Count;indices.Add(source,index);v.Add(vertices[source]);n.Add(normals[source]);uv.Add(uvs[source]);bw.Add(weights[source]);if(ts.Length>source)tangents.Add(ts[source]);
                    }
                    tri.Add(index);
                }
            }
            if(v.Count<100)throw new InvalidOperationException("No skinned arms in "+name);
            var mesh=new Mesh{name=name+" animated forearms"};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.boneWeights=bw.ToArray();mesh.bindposes=original.bindposes;mesh.SetTriangles(tri,0);mesh.RecalculateBounds();
            if(tangents.Count==v.Count)mesh.SetTangents(tangents);else mesh.RecalculateTangents();
            if(forearmsOnly)
            {
                // Continue only the view's proximal forearm beyond the screen during a strike.
                // Hand geometry, weights, and every source/world bone pose remain unchanged.
                var deltas=new Vector3[v.Count];var bind=original.bindposes;
                var leftIndex=Array.IndexOf(bones,left);var rightIndex=Array.IndexOf(bones,right);
                var leftWrist=Array.IndexOf(bones,animator.GetBoneTransform(HumanBodyBones.LeftHand));var rightWrist=Array.IndexOf(bones,animator.GetBoneTransform(HumanBodyBones.RightHand));
                foreach(var entry in indices)
                {
                    var weight=weights[entry.Key];float lw=(bones[weight.boneIndex0].IsChildOf(left)?weight.weight0:0)+(bones[weight.boneIndex1].IsChildOf(left)?weight.weight1:0)+(bones[weight.boneIndex2].IsChildOf(left)?weight.weight2:0)+(bones[weight.boneIndex3].IsChildOf(left)?weight.weight3:0);
                    if(lw>.4f)continue; // The left arm keeps locomotion; only the striking right forearm needs continuation.
                    var elbow=bind[lw>.4f?leftIndex:rightIndex].inverse.MultiplyPoint3x4(Vector3.zero);var wrist=bind[lw>.4f?leftWrist:rightWrist].inverse.MultiplyPoint3x4(Vector3.zero);
                    var length=Vector3.Distance(elbow,wrist);var direction=(wrist-elbow).normalized;var along=Vector3.Dot(v[entry.Value]-elbow,direction);
                    deltas[entry.Value]=-direction*length*1.8f*(1-Mathf.Clamp01(along/Mathf.Max(.001f,length*.35f)));
                }
                mesh.AddBlendShapeFrame("Offscreen forearm continuation",100,deltas,new Vector3[v.Count],new Vector3[v.Count]);
            }
            return Save(mesh,Folder+"/Meshes/"+name+" animated forearms.asset");
        }
        public static void InstallHands(PlayerCameraRig rig)
        {
            var presentation=rig.transform.Find("First person presentation");
            if(presentation==null){presentation=new GameObject("First person presentation").transform;presentation.SetParent(rig.transform,false);}
            foreach(Transform child in presentation.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
            var driver=presentation.GetComponent<FirstPersonHands>();if(driver==null)driver=presentation.gameObject.AddComponent<FirstPersonHands>();
            var root=new GameObject("Animated Meshy arms");root.transform.SetParent(presentation,false);
            root.transform.localPosition=new Vector3(0,-.96f,.35f);root.transform.localRotation=Quaternion.identity;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Skeleton Avatar.prefab").GetComponent<SkeletonCharacterVisual>();
            var data=new SerializedObject(driver);data.FindProperty("hand").objectReferenceValue=root.transform;data.FindProperty("cameraRig").objectReferenceValue=rig;
            data.FindProperty("session").objectReferenceValue=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();data.FindProperty("poses").arraySize=3;
            data.FindProperty("viewOffset").vector3Value=new Vector3(0,.45f,.35f);
            for(int i=0;i<3;i++)
            {
                var model=source.AnimatorForVariant(i);var clone=UnityEngine.Object.Instantiate(model.gameObject,root.transform);clone.name=Names[i]+" animated arms";
                clone.transform.localPosition=model.transform.localPosition;clone.transform.localRotation=model.transform.localRotation;clone.transform.localScale=model.transform.localScale;
                var animator=clone.GetComponent<Animator>();
                foreach(var skin in clone.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh=Arms(Names[i],skin,animator);var bones=skin.bones;var rootBone=skin.rootBone;var materials=skin.sharedMaterials;var go=skin.gameObject;
                    UnityEngine.Object.DestroyImmediate(skin);
                    var renderer=go.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.bones=bones;renderer.rootBone=rootBone;renderer.sharedMaterials=materials;
                    renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.updateWhenOffscreen=true;
                    renderer.localBounds=new Bounds(Vector3.zero,Vector3.one*(4/Mathf.Max(.001f,rootBone.lossyScale.x)));
                }
                UnityEngine.Object.DestroyImmediate(animator);
                var transforms=clone.GetComponentsInChildren<Transform>(true).Where(t=>t!=clone.transform).ToArray();foreach(var t in clone.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
                var pose=data.FindProperty("poses").GetArrayElementAtIndex(i);pose.FindPropertyRelative("root").objectReferenceValue=clone;
                var bs=pose.FindPropertyRelative("bones");var paths=pose.FindPropertyRelative("paths");bs.arraySize=paths.arraySize=transforms.Length;
                for(int b=0;b<transforms.Length;b++){bs.GetArrayElementAtIndex(b).objectReferenceValue=transforms[b];paths.GetArrayElementAtIndex(b).stringValue=AnimationUtility.CalculateTransformPath(transforms[b],clone.transform);}
                clone.SetActive(i==0);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        [MenuItem("Lostshard/Characters/Apply animated arms, grounded idle and punch")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring.");
            var path=Folder+"/Skeleton Avatar.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var visual=root.GetComponent<SkeletonCharacterVisual>();
                for(int i=0;i<3;i++)
                {
                    var animator=visual.AnimatorForVariant(i);var variant=animator.transform.parent.gameObject;variant.SetActive(true);
                    Idle(Names[i],animator);Punch(Names[i],animator);variant.SetActive(i==0);
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            InstallHands(UnityEngine.Object.FindFirstObjectByType<PlayerCameraRig>(FindObjectsInactive.Include));
            AssetDatabase.SaveAssets();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
    }
}
