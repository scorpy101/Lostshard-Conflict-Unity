using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    // Scoped pilot only. Original FBX files, server resources and town layout stay intact.
    public static class AnimationMiningPilotSetup
    {
        const string Folder="Assets/Lostshard/Characters/Skeletons/Animations/Meshy";
        static T Save<T>(T asset,string path) where T:UnityEngine.Object
        {
            var previous=AssetDatabase.LoadAssetAtPath<T>(path);
            if(previous==null){AssetDatabase.CreateAsset(asset,path);return asset;}
            EditorUtility.CopySerialized(asset,previous);UnityEngine.Object.DestroyImmediate(asset);EditorUtility.SetDirty(previous);return previous;
        }
        static AnimationClip Crop(AnimationClip source,string name,float start,float end,float duration)
        {
            var clip=new AnimationClip{name=name,frameRate=60};
            foreach(var binding in AnimationUtility.GetCurveBindings(source))
            {
                if(binding.type!=typeof(Animator))continue;
                var original=AnimationUtility.GetEditorCurve(source,binding);
                var curve=new AnimationCurve();
                for(int i=0;i<=60;i++)curve.AddKey(duration*i/60f,original.Evaluate(Mathf.Lerp(start,end,i/60f)));
                AnimationUtility.SetEditorCurve(clip,binding,curve);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=false;settings.startTime=0;settings.stopTime=duration;
            settings.keepOriginalPositionY=true;settings.keepOriginalPositionXZ=true;settings.keepOriginalOrientation=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            return Save(clip,Folder+"/"+name+".anim");
        }
        static void State(AnimatorStateMachine machine,string name,Motion clip)
        {
            var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==name)??machine.AddState(name);
            state.motion=clip;state.writeDefaultValues=false;state.speed=1;
        }
        static AnimationClip WorkClip(Animator donor,string name,bool mining)
        {
            var root=UnityEngine.Object.Instantiate(donor.gameObject);root.SetActive(true);
            try
            {
                var animator=root.GetComponent<Animator>();animator.Rebind();
                AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Lostshard/Characters/Skeletons/Animations/Blue Idle.anim").SampleAnimation(root,0);
                using var handler=new HumanPoseHandler(animator.avatar,animator.transform);var rest=new HumanPose();handler.GetHumanPose(ref rest);
                var upper=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);var lower=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);var wrist=animator.GetBoneTransform(HumanBodyBones.RightHand);
                float[] Pose(Vector3 offset,Vector3 toolAxis)
                {
                    handler.SetHumanPose(ref rest);var a=upper.position;var first=Vector3.Distance(a,lower.position);var second=Vector3.Distance(lower.position,wrist.position);
                    var target=a+animator.transform.rotation*offset*animator.humanScale;var direction=(target-a).normalized;var distance=Mathf.Clamp(Vector3.Distance(a,target),.01f,first+second-.003f);target=a+direction*distance;
                    var bend=Vector3.ProjectOnPlane(animator.transform.right,direction).normalized;
                    var along=(first*first+distance*distance-second*second)/(2*distance);var height=Mathf.Sqrt(Mathf.Max(0,first*first-along*along));var elbow=a+direction*along+bend*height;
                    upper.rotation=Quaternion.FromToRotation(lower.position-a,elbow-a)*upper.rotation;
                    lower.rotation=Quaternion.FromToRotation(wrist.position-lower.position,target-lower.position)*lower.rotation;
                    var heldAxis=wrist.rotation*Quaternion.Euler(0,0,90)*Vector3.up;
                    wrist.rotation=Quaternion.FromToRotation(heldAxis,animator.transform.rotation*toolAxis.normalized)*wrist.rotation;
                    var pose=new HumanPose();handler.GetHumanPose(ref pose);return pose.muscles;
                }
                var chamber=Pose(new Vector3(.1f,.08f,.12f),new Vector3(0,1,.25f));
                var contact=Pose(new Vector3(.02f,mining?-.34f:-.18f,.43f),mining?new Vector3(0,-.6f,.8f):Vector3.forward);
                var clip=new AnimationClip{name=name,frameRate=60};
                for(int i=0;i<HumanTrait.MuscleCount;i++)
                {
                    var property=HumanTrait.MuscleName[i];
                    if(!property.StartsWith("Right Shoulder ")&&!property.StartsWith("Right Arm ")&&!property.StartsWith("Right Forearm ")&&!property.StartsWith("Right Hand "))continue;
                    var curve=new AnimationCurve(new Keyframe(0,rest.muscles[i]),new Keyframe(.16f,chamber[i]),new Keyframe(.38f,contact[i]),new Keyframe(.46f,contact[i]),new Keyframe(.8f,rest.muscles[i]));
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),property),curve);
                }
                return Save(clip,Folder+"/"+name+".anim");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        [MenuItem("Lostshard/Characters/Extend pilot view forearm boundaries")]
        public static void ExtendViewBoundaries()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>(FindObjectsInactive.Include);
            var poses=new SerializedObject(hands).FindProperty("poses");
            var visual=UnityEngine.Object.FindFirstObjectByType<SkeletonCharacterVisual>();
            for(int p=0;p<3;p++)
            {
                var root=(GameObject)poses.GetArrayElementAtIndex(p).FindPropertyRelative("root").objectReferenceValue;
                foreach(var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh=UnityEngine.Object.Instantiate(renderer.sharedMesh);mesh.name=new[]{"Blue","Grey","Red"}[p]+" pilot forearms";mesh.ClearBlendShapes();
                    var v=mesh.vertices;var weights=mesh.boneWeights;var bind=mesh.bindposes;var bones=renderer.bones;
                    var animator=visual.AnimatorForVariant(p);var lowerName=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm).name;
                    var left=Array.FindIndex(bones,b=>b.name==lowerName);var right=Array.FindIndex(bones,b=>b.name==animator.GetBoneTransform(HumanBodyBones.RightLowerArm).name);
                    var leftWrist=Array.FindIndex(bones,b=>b.name==animator.GetBoneTransform(HumanBodyBones.LeftHand).name);var rightWrist=Array.FindIndex(bones,b=>b.name==animator.GetBoneTransform(HumanBodyBones.RightHand).name);
                    var delta=new Vector3[v.Length];
                    for(int i=0;i<v.Length;i++)
                    {
                        var w=weights[i];var lw=(bones[w.boneIndex0].IsChildOf(bones[left])?w.weight0:0)+(bones[w.boneIndex1].IsChildOf(bones[left])?w.weight1:0)+(bones[w.boneIndex2].IsChildOf(bones[left])?w.weight2:0)+(bones[w.boneIndex3].IsChildOf(bones[left])?w.weight3:0);
                        var elbow=bind[lw>.4f?left:right].inverse.MultiplyPoint3x4(Vector3.zero);var wrist=bind[lw>.4f?leftWrist:rightWrist].inverse.MultiplyPoint3x4(Vector3.zero);
                        var length=Vector3.Distance(elbow,wrist);var direction=(wrist-elbow).normalized;var along=Vector3.Dot(v[i]-elbow,direction);
                        delta[i]=lw>.4f?Vector3.zero:-direction*length*3.6f*(1-Mathf.Clamp01(along/Mathf.Max(.001f,length*.35f)));
                    }
                    mesh.AddBlendShapeFrame("Offscreen forearm continuation",100,delta,new Vector3[v.Length],new Vector3[v.Length]);
                    var path=Folder+"/"+mesh.name+".asset";
                    // Only blend-shape data changes; retain native vertex layout and weights.
                    var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing!=null){existing.ClearBlendShapes();existing.AddBlendShapeFrame("Offscreen forearm continuation",100,delta,new Vector3[v.Length],new Vector3[v.Length]);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;EditorUtility.SetDirty(mesh);}else AssetDatabase.CreateAsset(mesh,path);
                    var go=renderer.gameObject;var rootBone=renderer.rootBone;var materials=renderer.sharedMaterials;var bounds=renderer.localBounds;
                    UnityEngine.Object.DestroyImmediate(renderer);var fresh=go.AddComponent<SkinnedMeshRenderer>();fresh.sharedMesh=mesh;fresh.bones=bones;fresh.rootBone=rootBone;fresh.sharedMaterials=materials;fresh.localBounds=bounds;fresh.updateWhenOffscreen=true;fresh.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
        static void Crouch(AnimatorController controller,Dictionary<string,AnimationClip> source)
        {
            foreach(var parameter in new[]{"CrouchX","CrouchZ"})if(!controller.parameters.Any(p=>p.name==parameter))controller.AddParameter(parameter,AnimatorControllerParameterType.Float);
            if(!controller.parameters.Any(p=>p.name=="Crouched"))controller.AddParameter("Crouched",AnimatorControllerParameterType.Bool);
            var machine=controller.layers[0].stateMachine;
            var tree=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)).OfType<BlendTree>().FirstOrDefault(t=>t.name=="Crouch directions");
            if(tree==null){tree=new BlendTree{name="Crouch directions"};AssetDatabase.AddObjectToAsset(tree,controller);}
            tree.blendType=BlendTreeType.FreeformDirectional2D;tree.blendParameter="CrouchX";tree.blendParameterY="CrouchZ";
            var names=new[]{"Forward","Backward","Left","Right"};var points=new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right};
            var children=new List<ChildMotion>();
            for(int i=0;i<4;i++)
            {
                var original=source["Cautious_Crouch_Walk_"+names[i]+"_inplace"];
                var clip=Crop(original,"Pilot Crouch "+names[i],0,original.length,original.length);
                var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);
                children.Add(new ChildMotion{motion=clip,position=points[i],timeScale=1});
            }
            var idle=Crop(source["Cautious_Crouch_Walk_Forward_inplace"],"Pilot Crouch Idle",.12f,.12f,1);
            children.Add(new ChildMotion{motion=idle,position=Vector2.zero,timeScale=1});tree.children=children.ToArray();EditorUtility.SetDirty(tree);
            State(machine,"Crouch",tree);
            var state=machine.states.First(s=>s.state.name=="Crouch").state;
            var locomotion=machine.states.First(s=>s.state.name=="Locomotion").state;
            if(!locomotion.transitions.Any(t=>t.destinationState==state))
            {
                var enter=locomotion.AddTransition(state);enter.hasExitTime=false;enter.duration=.12f;enter.AddCondition(AnimatorConditionMode.If,0,"Crouched");enter.AddCondition(AnimatorConditionMode.If,0,"Grounded");
                var exit=state.AddTransition(locomotion);exit.hasExitTime=false;exit.duration=.12f;exit.AddCondition(AnimatorConditionMode.IfNot,0,"Crouched");
                var jump=state.AddTransition(machine.states.First(s=>s.state.name=="Jump").state);jump.hasExitTime=false;jump.duration=.1f;jump.AddCondition(AnimatorConditionMode.IfNot,0,"Grounded");
            }
        }
        [MenuItem("Lostshard/Characters/Install approved animation pilot")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            var source=AssetDatabase.LoadAllAssetsAtPath(Folder+"/Meshy action donor.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToDictionary(c=>c.name);
            var punch=Crop(source["Right_Jab_from_Guard"],"Pilot Punch",.24f,1.18f,.48f);
            var sword=Crop(source["Right_Hand_Sword_Slash"],"Pilot Sword",.1f,1.32f,.68f);
            var mask=new AvatarMask{name="Tool action right arm"};
            for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
            foreach(var part in new[]{AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.RightFingers})mask.SetHumanoidBodyPartActive(part,true);
            mask=Save(mask,Folder+"/Tool action upper body.mask");
            var visual=UnityEngine.Object.FindFirstObjectByType<SkeletonCharacterVisual>();
            // Keep the downloaded charged attack for comparison; use practical work arcs on the actual rig.
            var chop=WorkClip(visual.AnimatorForVariant(0),"Pilot Chop",false);
            var mine=WorkClip(visual.AnimatorForVariant(0),"Pilot Mine",true);
            for(int i=0;i<3;i++)
            {
                var animator=visual.AnimatorForVariant(i);var controller=(AnimatorController)animator.runtimeAnimatorController;
                var layers=controller.layers;layers[1].avatarMask=mask;controller.layers=layers;
                var machine=layers[1].stateMachine;
                State(machine,"Punch",punch);State(machine,"Sword",sword);State(machine,"Chop",chop);State(machine,"Mine",mine);
                Crouch(controller,source);
                animator.applyRootMotion=false;EditorUtility.SetDirty(controller);
            }
            var serialized=new SerializedObject(visual);serialized.FindProperty("useToolActions").boolValue=true;serialized.ApplyModifiedProperties();
            // Existing scene and remote instances share this saved prefab and controller family.
            var path="Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(path);
            try{var value=prefab.GetComponentInChildren<SkeletonCharacterVisual>(true);var data=new SerializedObject(value);data.FindProperty("useToolActions").boolValue=true;data.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(prefab,path);}
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
        [MenuItem("Lostshard/World/Install stone rock pilot")]
        public static void Rock()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            const string folder="Assets/Lostshard/Art/Resources";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Lostshard/Art","Resources");
            var vertices=new List<Vector3>();var triangles=new List<int>();
            var rings=new[]{(-.5f,.55f),(-.3f,.96f),(.08f,1f),(.36f,.7f),(.5f,.2f)};
            var points=new Vector3[rings.Length,9];
            for(int r=0;r<rings.Length;r++)for(int j=0;j<9;j++)
            {
                var angle=(j/9f*Mathf.PI*2)+r*.09f;var variation=1+.11f*Mathf.Sin(j*2.4f+r*1.7f);
                points[r,j]=new Vector3(Mathf.Cos(angle)*.5f*rings[r].Item2*variation,rings[r].Item1,Mathf.Sin(angle)*.5f*rings[r].Item2*variation);
            }
            void Face(Vector3 a,Vector3 b,Vector3 c){int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);}
            for(int r=0;r<rings.Length-1;r++)for(int j=0;j<9;j++){int k=(j+1)%9;Face(points[r,j],points[r+1,j],points[r+1,k]);Face(points[r,j],points[r+1,k],points[r,k]);}
            for(int j=0;j<9;j++){int k=(j+1)%9;Face(new Vector3(0,-.5f,0),points[0,j],points[0,k]);Face(new Vector3(0,.5f,0),points[4,k],points[4,j]);}
            var mesh=new Mesh{name="Faceted stone outcrop"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();mesh=Save(mesh,folder+"/Stone outcrop.asset");
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Outcrop stone"};material.SetColor("_BaseColor",new Color(.36f,.39f,.38f));material.SetFloat("_Smoothness",.12f);material=Save(material,folder+"/Outcrop stone.mat");
            var node=UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None).First(n=>n.name=="Stone node 4");
            var filter=node.GetComponentInChildren<MeshFilter>(true);Undo.RecordObject(filter,"Replace stone visual");filter.sharedMesh=mesh;
            var renderer=filter.GetComponent<MeshRenderer>();Undo.RecordObject(renderer,"Stone material");renderer.sharedMaterial=material;
            foreach(var collider in filter.GetComponents<Collider>()){Undo.RecordObject(collider,"Replace resource hit area");collider.enabled=false;}
            var hit=filter.GetComponent<MeshCollider>();if(hit==null)hit=Undo.AddComponent<MeshCollider>(filter.gameObject);hit.sharedMesh=mesh;hit.convex=true;hit.enabled=true;
            PrefabUtility.SaveAsPrefabAsset(filter.gameObject,folder+"/Stone outcrop.prefab");
            EditorUtility.SetDirty(filter);EditorUtility.SetDirty(renderer);EditorUtility.SetDirty(hit);
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Selection.activeGameObject=node.gameObject;
        }
    }
}
