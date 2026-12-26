using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    // Updates the existing saved clips/controllers and framing; never rebuilds meshes, towns or source FBXs.
    public static class LocomotionReviewSetup
    {
        const string Folder="Assets/Lostshard/Characters/Skeletons";
        static void Constant(AnimationClip clip,string property,float value)
        { AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),property),AnimationCurve.Constant(0,clip.length,value)); }
        static AnimationClip Store(AnimationClip clip,string path)
        {
            var saved=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(saved==null){AssetDatabase.CreateAsset(clip,path);return clip;}
            EditorUtility.CopySerialized(clip,saved);UnityEngine.Object.DestroyImmediate(clip);EditorUtility.SetDirty(saved);return saved;
        }
        static AnimationClip Reverse(string name,AnimationClip source)
        {
            var clip=UnityEngine.Object.Instantiate(source);clip.name=name+" "+source.name+" Backward";
            foreach(var binding in AnimationUtility.GetCurveBindings(source))
            {
                var original=AnimationUtility.GetEditorCurve(source,binding);
                var keys=original.keys.Reverse().Select(k=>new Keyframe(source.length-k.time,k.value,-k.outTangent,-k.inTangent,k.outWeight,k.inWeight){weightedMode=k.weightedMode}).ToArray();
                AnimationUtility.SetEditorCurve(clip,binding,new AnimationCurve(keys){preWrapMode=original.postWrapMode,postWrapMode=original.preWrapMode});
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;settings.startTime=0;settings.stopTime=source.length;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());
            return Store(clip,Folder+"/Animations/"+clip.name+".anim");
        }
        static void Backward(string name,Animator animator)
        {
            var controller=(AnimatorController)animator.runtimeAnimatorController;
            if(!controller.parameters.Any(p=>p.name=="Backward"))controller.AddParameter("Backward",AnimatorControllerParameterType.Float);
            var state=controller.layers[0].stateMachine.states.First(s=>s.state.name=="Locomotion").state;
            var original=(BlendTree)state.motion;
            var forward=original.name=="Forward and backward"?(BlendTree)original.children[0].motion:original;
            var reverse=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)).OfType<BlendTree>().FirstOrDefault(b=>b.name=="Backward gaits");
            if(reverse==null){reverse=new BlendTree{name="Backward gaits"};AssetDatabase.AddObjectToAsset(reverse,controller);}
            reverse.blendType=BlendTreeType.Simple1D;reverse.blendParameter="Speed";reverse.useAutomaticThresholds=false;
            reverse.children=forward.children.Select(c=>{if(c.threshold>0)c.motion=Reverse(name,(AnimationClip)c.motion);return c;}).ToArray();
            var both=original.name=="Forward and backward"?original:new BlendTree{name="Forward and backward"};
            if(both!=original)AssetDatabase.AddObjectToAsset(both,controller);
            both.blendType=BlendTreeType.Simple1D;both.blendParameter="Backward";both.useAutomaticThresholds=false;
            both.children=new[]{new ChildMotion{motion=forward,threshold=0,timeScale=1},new ChildMotion{motion=reverse,threshold=1,timeScale=1}};
            state.motion=both;EditorUtility.SetDirty(reverse);EditorUtility.SetDirty(both);EditorUtility.SetDirty(controller);
        }
        static void SampleIdle(Animator animator)
        { animator.Rebind();animator.SetFloat("Speed",0);animator.SetFloat("Backward",0);animator.SetFloat("GaitRate",1);animator.SetBool("Grounded",true);animator.SetLayerWeight(1,0);animator.Play("Locomotion",0,0);animator.Update(0); }
        static void Idle(string name,Animator animator)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/Animations/"+name+" Idle.anim");
            var left=animator.GetBoneTransform(HumanBodyBones.LeftFoot);var right=animator.GetBoneTransform(HumanBodyBones.RightFoot);var hips=animator.GetBoneTransform(HumanBodyBones.Hips);
            SampleIdle(animator);var footRotation=left.rotation;
            // Calibrate the avatar's actual leg rest offsets, not just head-vs-hips alignment.
            float Error()=>((left.position.z+right.position.z)*.5f-hips.position.z);
            float best=0,error=float.MaxValue;
            for(int i=-40;i<=40;i++)
            {
                var value=i/50f;Constant(clip,"Left Upper Leg Front-Back",value);Constant(clip,"Right Upper Leg Front-Back",value);SampleIdle(animator);
                var candidate=Mathf.Abs(Error());if(candidate<error){error=candidate;best=value;}
            }
            Constant(clip,"Left Upper Leg Front-Back",best);Constant(clip,"Right Upper Leg Front-Back",best);
            var footBest=0f;error=float.MaxValue;
            for(int i=-40;i<=40;i++)
            {
                var value=i/40f;Constant(clip,"Left Foot Up-Down",value);Constant(clip,"Right Foot Up-Down",value);SampleIdle(animator);
                var candidate=Quaternion.Angle(left.rotation,footRotation);if(candidate<error){error=candidate;footBest=value;}
            }
            Constant(clip,"Left Foot Up-Down",footBest);Constant(clip,"Right Foot Up-Down",footBest);SampleIdle(animator);
            var minimum=float.MaxValue;
            foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh=new Mesh();skin.BakeMesh(mesh,true);foreach(var v in mesh.vertices)minimum=Mathf.Min(minimum,skin.transform.TransformPoint(v).y);UnityEngine.Object.DestroyImmediate(mesh);
            }
            var binding=AnimationUtility.GetCurveBindings(clip).First(b=>b.propertyName=="RootT.y");
            Constant(clip,"RootT.y",AnimationUtility.GetEditorCurve(clip,binding).Evaluate(0)-minimum/animator.humanScale);
            EditorUtility.SetDirty(clip);
        }
        static void Air(string name,Animator animator)
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/Animations/"+name+" In-place jump.anim");
            SampleIdle(animator);var handler=new HumanPoseHandler(animator.avatar,animator.transform);var rest=new HumanPose();handler.GetHumanPose(ref rest);
            float[] Pose(float drop,float reach)
            {
                handler.SetHumanPose(ref rest);
                foreach(var left in new[]{true,false})
                {
                    var upper=animator.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
                    var lower=animator.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
                    var wrist=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                    var a=upper.position;float first=Vector3.Distance(a,lower.position),second=Vector3.Distance(lower.position,wrist.position);
                    var offset=new Vector3(left?-.035f:.035f,drop,reach);var direction=offset.normalized;
                    var distance=Mathf.Min(offset.magnitude*animator.humanScale,first+second-.015f);
                    var target=a+direction*distance;var bend=Vector3.ProjectOnPlane(new Vector3(left?-.5f:.5f,-1,0),direction).normalized;
                    var along=(first*first+distance*distance-second*second)/(2*distance);var elbow=a+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,first*first-along*along));
                    upper.rotation=Quaternion.FromToRotation(lower.position-a,elbow-a)*upper.rotation;
                    lower.rotation=Quaternion.FromToRotation(wrist.position-lower.position,target-lower.position)*lower.rotation;
                }
                var pose=new HumanPose();handler.GetHumanPose(ref pose);return pose.muscles;
            }
            var takeoff=Pose(-.04f,.25f);var apex=Pose(0,.27f);handler.SetHumanPose(ref rest);handler.Dispose();
            for(int i=0;i<HumanTrait.MuscleCount;i++)
            {
                var key=HumanTrait.MuscleName[i];
                if(!new[]{"Left Shoulder ","Left Arm ","Left Forearm ","Left Hand ","Right Shoulder ","Right Arm ","Right Forearm ","Right Hand "}.Any(key.StartsWith))continue;
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),key),new AnimationCurve(
                    new Keyframe(0,rest.muscles[i]),new Keyframe(clip.length*.27f,takeoff[i]),new Keyframe(clip.length*.44f,apex[i]),
                    new Keyframe(clip.length*.63f,takeoff[i]),new Keyframe(clip.length,rest.muscles[i])));
            }
            EditorUtility.SetDirty(clip);
        }
        static void Punch(string name,Animator animator)
        {
            SampleIdle(animator);var handler=new HumanPoseHandler(animator.avatar,animator.transform);var rest=new HumanPose();handler.GetHumanPose(ref rest);
            var upper=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);var wrist=animator.GetBoneTransform(HumanBodyBones.RightHand);
            var index=animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            float[] Pose(Vector3 offset)
            {
                handler.SetHumanPose(ref rest);var a=upper.position;float first=Vector3.Distance(a,lower.position),second=Vector3.Distance(lower.position,wrist.position);
                var direction=offset.normalized;var distance=Mathf.Min(offset.magnitude*animator.humanScale,first+second-.015f);
                var target=a+direction*distance;var bend=Vector3.ProjectOnPlane(new Vector3(.5f,-1,0),direction).normalized;
                float along=(first*first+distance*distance-second*second)/(2*distance);var elbow=a+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,first*first-along*along));
                upper.rotation=Quaternion.FromToRotation(lower.position-a,elbow-a)*upper.rotation;
                lower.rotation=Quaternion.FromToRotation(wrist.position-lower.position,target-lower.position)*lower.rotation;
                if(index!=null)wrist.rotation=Quaternion.FromToRotation(index.position-wrist.position,Vector3.forward)*wrist.rotation;
                var pose=new HumanPose();handler.GetHumanPose(ref pose);return pose.muscles;
            }
            var chamber=Pose(new Vector3(.04f,-.12f,.12f));var extend=Pose(new Vector3(-.075f,-.10f,.34f));handler.SetHumanPose(ref rest);handler.Dispose();
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/Animations/"+name+" Punch.anim");
            foreach(var binding in AnimationUtility.GetCurveBindings(clip))AnimationUtility.SetEditorCurve(clip,binding,null);
            void Curve(string key,float a,float b,float c)
            { AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),key),new AnimationCurve(new Keyframe(0,a),new Keyframe(.07f,b),new Keyframe(.145f,c),new Keyframe(.18f,c),new Keyframe(.42f,a))); }
            for(int i=0;i<HumanTrait.MuscleCount;i++)
            {
                var key=HumanTrait.MuscleName[i];
                if(key.StartsWith("Right Shoulder ")||key.StartsWith("Right Arm ")||key.StartsWith("Right Forearm ")||key.StartsWith("Right Hand "))Curve(key,rest.muscles[i],chamber[i],extend[i]);
            }
            foreach(var finger in new[]{"Thumb","Index","Middle","Ring","Little"})
            {for(int j=1;j<=3;j++)Curve("RightHand."+finger+"."+j+" Stretched",0,-.7f,-.7f);Curve("RightHand."+finger+".Spread",0,0,0);}
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.stopTime=.42f;settings.loopTime=false;AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);
        }
        [MenuItem("Lostshard/Characters/Apply backward locomotion and stable skeleton arms")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring.");
            var path=Folder+"/Skeleton Avatar.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var visual=root.GetComponent<SkeletonCharacterVisual>();
                foreach(var index in Enumerable.Range(0,3))
                {
                    var name=new[]{"Blue","Grey","Red"}[index];var animator=visual.AnimatorForVariant(index);var variant=animator.transform.parent.gameObject;variant.SetActive(true);
                    Backward(name,animator);Idle(name,animator);Air(name,animator);Punch(name,animator);variant.SetActive(index==0);
                }
                var data=new SerializedObject(visual);data.FindProperty("punchSeconds").floatValue=.42f;data.FindProperty("fallingGraceSeconds").floatValue=.16f;data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>(FindObjectsInactive.Include);var framing=new SerializedObject(hands);
            framing.FindProperty("viewOffset").vector3Value=new Vector3(0,.45f,.35f);framing.ApplyModifiedPropertiesWithoutUndo();
            // Keep the native forearms and fingers; shoulder/cape geometry must never appear inside the view.
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<SkeletonCharacterVisual>();
            for(int index=0;index<3;index++)
            {
                var animator=source.AnimatorForVariant(index);var skins=animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var view=(GameObject)framing.FindProperty("poses").GetArrayElementAtIndex(index).FindPropertyRelative("root").objectReferenceValue;
                var targets=view.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for(int s=0;s<skins.Length;s++)
                {
                    var mesh=AnimatedArmsSetup.Arms(new[]{"Blue","Grey","Red"}[index],skins[s],animator,true);
                    var old=targets[s];var go=old.gameObject;var bones=old.bones;var rootBone=old.rootBone;var materials=old.sharedMaterials;var bounds=old.localBounds;
                    UnityEngine.Object.DestroyImmediate(old);var renderer=go.AddComponent<SkinnedMeshRenderer>();renderer.sharedMesh=mesh;renderer.bones=bones;renderer.rootBone=rootBone;
                    renderer.sharedMaterials=materials;renderer.localBounds=bounds;renderer.updateWhenOffscreen=true;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            var mount=(Transform)framing.FindProperty("hand").objectReferenceValue;mount.localRotation=Quaternion.identity;mount.localPosition=new Vector3(0,-.96f,.35f);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
