using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lostshard.UnityGame.Editor
{
    public static class SkeletonVariantSetup
    {
        private const string Folder = "Assets/Lostshard/Characters/Skeletons";
        private static void EnsureFolder(string path)
        { if (AssetDatabase.IsValidFolder(path)) return; EnsureFolder(Path.GetDirectoryName(path).Replace('\\','/'));AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\','/'),Path.GetFileName(path)); }
        private static T Save<T>(T asset,string path) where T:UnityEngine.Object
        {
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);
            if(existing!=null){EditorUtility.CopySerialized(asset,existing);UnityEngine.Object.DestroyImmediate(asset);EditorUtility.SetDirty(existing);return existing;}
            AssetDatabase.CreateAsset(asset,path);return asset;
        }
        private static void Ref(UnityEngine.Object obj,string field,UnityEngine.Object value)
        {var data=new SerializedObject(obj);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
        private static Bounds Bounds(GameObject root)
        {
            var b=new Bounds();var first=true;
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh=new Mesh();skin.BakeMesh(mesh,true);
                foreach(var p in mesh.vertices){var v=skin.transform.TransformPoint(p);if(first){b=new Bounds(v,Vector3.zero);first=false;}else b.Encapsulate(v);}
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            return b;
        }
        private static Material CharacterMaterial(string name,string directory)
        {
            var textures=Directory.GetFiles(directory,"*.png");
            var albedo=textures.First(p=>!p.Contains("_normal")&&!p.Contains("_roughness")&&!p.Contains("_metallic")).Replace('\\','/');
            var normal=textures.First(p=>p.Contains("_normal")).Replace('\\','/');
            var ni=(TextureImporter)AssetImporter.GetAtPath(normal);ni.textureType=TextureImporterType.NormalMap;ni.sRGBTexture=false;ni.SaveAndReimport();
            var rough=new Texture2D(2,2,TextureFormat.RGBA32,false,true);rough.LoadImage(File.ReadAllBytes(textures.First(p=>p.Contains("_roughness"))));
            var metal=new Texture2D(2,2,TextureFormat.RGBA32,false,true);metal.LoadImage(File.ReadAllBytes(textures.First(p=>p.Contains("_metallic"))));
            if(rough.width!=metal.width||rough.height!=metal.height)throw new InvalidOperationException("Map sizes differ for "+name);
            var r=rough.GetPixels32();var m=metal.GetPixels32();for(var i=0;i<m.Length;i++)m[i]=new Color32(m[i].r,0,0,(byte)(255-r[i].r));
            var packed=new Texture2D(metal.width,metal.height,TextureFormat.RGBA32,false,true);packed.SetPixels32(m);packed.Apply();
            var packedPath=Folder+"/Materials/"+name+" metallic smoothness.png";File.WriteAllBytes(packedPath,packed.EncodeToPNG());AssetDatabase.ImportAsset(packedPath);
            var pi=(TextureImporter)AssetImporter.GetAtPath(packedPath);pi.sRGBTexture=false;pi.alphaSource=TextureImporterAlphaSource.FromInput;pi.SaveAndReimport();
            UnityEngine.Object.DestroyImmediate(rough);UnityEngine.Object.DestroyImmediate(metal);UnityEngine.Object.DestroyImmediate(packed);
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name+" skeleton"};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.8f);
            mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath));mat.SetFloat("_Metallic",1);mat.SetFloat("_Smoothness",1);mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat=Save(mat,Folder+"/Materials/"+name+" skeleton.mat");
            foreach(var file in Directory.GetFiles(directory,"*.fbx"))
            {
                var path=file.Replace('\\','/');var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                foreach(var source in model.GetComponentsInChildren<Renderer>(true).SelectMany(x=>x.sharedMaterials).Where(x=>x!=null).Distinct())
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),source.name),mat);
                importer.SaveAndReimport();
            }
            return mat;
        }
        private static AnimationClip Idle(string name,AnimationClip walking)
        {
            var idle=UnityEngine.Object.Instantiate(walking);idle.name=name+" breathing idle";
            foreach(var binding in AnimationUtility.GetCurveBindings(walking))
            {
                var value=AnimationUtility.GetEditorCurve(walking,binding).Evaluate(0);
                if(binding.propertyName.Contains("Upper Leg") || binding.propertyName.Contains(" Foot ") || binding.propertyName.Contains(" Toes ")) value=0;
                if(binding.propertyName.Contains("Lower Leg Stretch"))value=.95f;
                if(binding.propertyName.Contains("Arm Front-Back"))value=0;
                var breathing=binding.propertyName=="Chest Front-Back"?.012f:0;
                AnimationUtility.SetEditorCurve(idle,binding,new AnimationCurve(new Keyframe(0,value),new Keyframe(1,value+breathing),new Keyframe(2,value)));
            }
            var settings=AnimationUtility.GetAnimationClipSettings(idle);settings.startTime=0;settings.stopTime=2;settings.loopTime=true;settings.loopBlend=true;
            AnimationUtility.SetAnimationClipSettings(idle,settings);return Save(idle,Folder+"/Animations/"+name+" Idle.anim");
        }
        private static RuntimeAnimatorController Controller(string name,AnimationClip[] clips)
        {
            var path=Folder+"/Animations/"+name+" Locomotion.controller";
            var idle=Idle(name,clips.First(c=>c.name=="Walking"));
            if(AssetDatabase.LoadAssetAtPath<AnimatorController>(path)!=null)return AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var controller=AnimatorController.CreateAnimatorControllerAtPath(path);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);controller.AddParameter("Grounded",AnimatorControllerParameterType.Bool);
            var machine=controller.layers[0].stateMachine;var locomotion=machine.AddState("Locomotion");machine.defaultState=locomotion;
            var tree=new BlendTree{name="Idle walk sprint",blendType=BlendTreeType.Simple1D,blendParameter="Speed",useAutomaticThresholds=false};AssetDatabase.AddObjectToAsset(tree,controller);
            tree.AddChild(idle,0);tree.AddChild(clips.First(c=>c.name=="Walking"),4);tree.AddChild(clips.First(c=>c.name=="Running"),6);tree.AddChild(clips.First(c=>c.name=="Run_02"),7.5f);locomotion.motion=tree;
            var jump=machine.AddState("Jump");jump.motion=clips.First(c=>c.name=="Regular_Jump");
            var up=locomotion.AddTransition(jump);up.hasExitTime=false;up.duration=.08f;up.AddCondition(AnimatorConditionMode.IfNot,0,"Grounded");
            var down=jump.AddTransition(locomotion);down.hasExitTime=false;down.duration=.12f;down.AddCondition(AnimatorConditionMode.If,0,"Grounded");
            return controller;
        }
        private static Material ParticleMaterial(bool smoke)
        {
            var path=Folder+"/Materials/"+(smoke?"Soft smoke.png":"Fire tongue.png");
            if(!File.Exists(path))
            {
                var height=smoke?64:128;var texture=new Texture2D(64,height,TextureFormat.RGBA32,false);var pixels=new Color[64*height];
                for(var y=0;y<height;y++)for(var x=0;x<64;x++)
                {
                    float alpha;
                    if(smoke){var d=Vector2.Distance(new Vector2(x+.5f,y+.5f),Vector2.one*32)/32;alpha=Mathf.Pow(Mathf.Clamp01(1-d),1.7f);}
                    else
                    {
                        var v=(y+.5f)/height;var u=(x+.5f)/64;var center=.5f+Mathf.Sin(v*8+.4f)*.08f*v;
                        var width=(.22f+.12f*Mathf.Sin(v*Mathf.PI))*Mathf.Pow(1-v,.7f)+.006f;
                        alpha=Mathf.Pow(Mathf.Clamp01(1-Mathf.Abs(u-center)/width),1.1f)*Mathf.SmoothStep(0,1,v*14)*Mathf.Pow(1-v,.3f);
                    }
                    pixels[y*64+x]=new Color(1,1,1,alpha);
                }
                texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
            }
            var material=new Material(Shader.Find("Lostshard/Skeleton Flame Particle")){name=smoke?"Smoke":"Head flame"};material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);material.SetFloat("_Brightness",smoke?1:1.6f);material.SetFloat("_DstBlend",smoke?10:1);
            return Save(material,Folder+"/Materials/"+material.name+".mat");
        }
        private static ParticleSystem Particles(Transform parent,string name,Color color,Material material,bool smoke)
        {
            var go=new GameObject(name,typeof(ParticleSystem));go.transform.SetParent(parent,false);var system=go.GetComponent<ParticleSystem>();system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;main.loop=true;main.playOnAwake=true;main.maxParticles=smoke?20:64;main.startLifetime=smoke?new ParticleSystem.MinMaxCurve(.6f,1.15f):new ParticleSystem.MinMaxCurve(.30f,.55f);
            main.startSpeed=smoke?new ParticleSystem.MinMaxCurve(.10f,.20f):new ParticleSystem.MinMaxCurve(.45f,.65f);main.startSize=smoke?new ParticleSystem.MinMaxCurve(.07f,.12f):new ParticleSystem.MinMaxCurve(.10f,.22f);
            main.startColor=Color.white;main.simulationSpace=smoke?ParticleSystemSimulationSpace.World:ParticleSystemSimulationSpace.Local;
            if(!smoke){main.startSize3D=true;main.startSizeX=new ParticleSystem.MinMaxCurve(.085f,.145f);main.startSizeY=new ParticleSystem.MinMaxCurve(.16f,.30f);main.startSizeZ=.1f;main.startRotation=new ParticleSystem.MinMaxCurve(-.18f,.18f);}
            var emission=system.emission;emission.rateOverTime=smoke?7:35;
            var shape=system.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.035f;shape.angle=smoke?18:10;shape.rotation=new Vector3(-90,0,0);
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(smoke?new Color(.32f,.35f,.39f):Color.Lerp(Color.white,color,.45f),0),new GradientColorKey(color,.10f),new GradientColorKey(color*.65f,1)},new[]{new GradientAlphaKey(smoke?.13f:.05f,0),new GradientAlphaKey(smoke?.11f:.65f,.12f),new GradientAlphaKey(0,1)});
            var over=system.colorOverLifetime;over.enabled=true;over.color=new ParticleSystem.MinMaxGradient(gradient);
            var size=system.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,smoke?.6f:1),new Keyframe(1,smoke?2.3f:0)));
            if(!smoke){var noise=system.noise;noise.enabled=true;noise.quality=ParticleSystemNoiseQuality.Low;noise.strength=.045f;noise.frequency=2.5f;noise.scrollSpeed=.35f;}
            var renderer=system.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.maxParticleSize=.08f;
            return system;
        }
        [MenuItem("Lostshard/Characters/Install supplied skeleton variants")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before installing models.");
            EnsureFolder(Folder+"/Materials");EnsureFolder(Folder+"/Animations");EnsureFolder(Folder+"/Meshes");
            var root=new GameObject("Skeleton Avatar");var visual=root.AddComponent<SkeletonCharacterVisual>();var data=new SerializedObject(visual);
            data.FindProperty("variants").arraySize=3;data.FindProperty("animators").arraySize=3;
            var fire=ParticleMaterial(false);var smoke=ParticleMaterial(true);var names=new[]{"Blue","Grey","Red"};var colors=new[]{new Color(.15f,.6f,1),new Color(1,.66f,.075f),new Color(1,.08f,.025f)};
            try
            {
                for(var i=0;i<3;i++)
                {
                    var directory="Assets/Skeleton_Variants/"+names[i];var material=CharacterMaterial(names[i],directory);
                    var path=Directory.GetFiles(directory,"*.fbx").First(p=>p.Contains("animated")).Replace('\\','/');
                    var container=new GameObject(names[i]+" skeleton");container.transform.SetParent(root.transform,false);
                    var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),container.transform);model.name="Meshy model";
                    var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
                    animator.avatar=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().First(a=>a.isValid&&a.isHuman);
                    animator.runtimeAnimatorController=Controller(names[i],AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray());
                    animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.Rebind();animator.SetBool("Grounded",true);animator.Update(0);
                    var bounds=Bounds(model);if(bounds.size.y<.0001f)throw new InvalidOperationException("Empty skeleton mesh: "+names[i]);
                    model.transform.localScale*=1.55f/bounds.size.y;bounds=Bounds(model);model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.sharedMaterial=material;skin.updateWhenOffscreen=true;}
                    CreateHandMesh(names[i],animator);
                    var head=animator.GetBoneTransform(HumanBodyBones.Head);
                    var effect=new GameObject("Burning crown and smoke");effect.transform.SetParent(container.transform,false);effect.transform.position=head.position+Vector3.up*.24f;
                    var flame=effect.AddComponent<SkeletonHeadFlame>();Ref(flame,"head",head);
                    var flameData=new SerializedObject(flame);flameData.FindProperty("headOffset").floatValue=Mathf.Max(.1f,Bounds(model).max.y-head.position.y-.04f);flameData.ApplyModifiedPropertiesWithoutUndo();
                    Particles(effect.transform,"Living flame",colors[i],fire,false);Particles(effect.transform,"Drifting smoke",new Color(.32f,.35f,.39f),smoke,true);
                    var light=new GameObject("Head glow",typeof(Light)).GetComponent<Light>();light.transform.SetParent(effect.transform,false);light.type=LightType.Point;light.range=1.7f;light.color=colors[i];light.intensity=.65f;light.shadows=LightShadows.None;Ref(flame,"glow",light);
                    data.FindProperty("variants").GetArrayElementAtIndex(i).objectReferenceValue=container;data.FindProperty("animators").GetArrayElementAtIndex(i).objectReferenceValue=animator;
                    container.SetActive(i==0);
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Skeleton Avatar.prefab");
                var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>(FindObjectsInactive.Include);var rig=UnityEngine.Object.FindFirstObjectByType<PlayerCameraRig>(FindObjectsInactive.Include);
                foreach(var old in player.GetComponentsInChildren<LostshardCharacterVisual>(true))old.enabled=false;
                foreach(var old in player.GetComponentsInChildren<PrototypeAvatarMotion>(true))old.enabled=false;
                foreach(var renderer in player.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
                var previous=player.transform.Find("Playable skeleton");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,player.transform);instance.name="Playable skeleton";
                var local=instance.GetComponent<SkeletonCharacterVisual>();local.ConfigureLocal(UnityEngine.Object.FindFirstObjectByType<GameplaySession>(),player.GetComponent<CharacterController>(),rig);PrefabUtility.RecordPrefabInstancePropertyModifications(local);
                Ref(rig,"worldAvatar",null);
                InstallHands(rig);
                var plate=NameplatePrefab();
                foreach(var remote in UnityEngine.Object.FindObjectsByType<RemoteCharacterPresenter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                {Ref(remote,"skeletonPrefab",prefab);Ref(remote,"nameplatePrefab",plate);}
                foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(t!=null&&t.name=="Species selection")UnityEngine.Object.DestroyImmediate(t.gameObject);
                var workspace=UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
                if(workspace!=null)
                {
                    foreach(var text in workspace.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                        if(text.text.Contains("Drag: distribute"))text.text="Drag and release: move / merge / swap\nRight-drag: half stack  ·  Shift-click: quick transfer";
                    PrefabUtility.ApplyPrefabInstance(workspace.gameObject,InteractionMode.AutomatedAction);
                }
                var scene=player.gameObject.scene;EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        private static void CreateHandMesh(string name,Animator animator)
        {
            var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);var elbow=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var skin=animator.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();skin.BakeMesh(mesh,true);
            var weights=skin.sharedMesh.boneWeights;var accepted=new bool[mesh.vertexCount];
            for(var i=0;i<weights.Length;i++)
            {
                var w=weights[i];float amount=0;
                if(skin.bones[w.boneIndex0].IsChildOf(elbow))amount+=w.weight0;
                if(skin.bones[w.boneIndex1].IsChildOf(elbow))amount+=w.weight1;
                if(skin.bones[w.boneIndex2].IsChildOf(elbow))amount+=w.weight2;
                if(skin.bones[w.boneIndex3].IsChildOf(elbow))amount+=w.weight3;
                accepted[i]=amount>.4f;
            }
            var rotate=Quaternion.FromToRotation((hand.position-elbow.position).normalized,Vector3.forward);
            var original=mesh.vertices;var normals=mesh.normals;var originalUv=mesh.uv;var indices=new System.Collections.Generic.Dictionary<int,int>();
            var vertices=new System.Collections.Generic.List<Vector3>();var ns=new System.Collections.Generic.List<Vector3>();var uv=new System.Collections.Generic.List<Vector2>();var triangles=new System.Collections.Generic.List<int>();
            var sourceTriangles=mesh.triangles;
            for(var i=0;i<sourceTriangles.Length;i+=3)
            {
                if(!accepted[sourceTriangles[i]]||!accepted[sourceTriangles[i+1]]||!accepted[sourceTriangles[i+2]])continue;
                for(var j=0;j<3;j++)
                {
                    var old=sourceTriangles[i+j];
                    if(!indices.TryGetValue(old,out var index))
                    {
                        index=vertices.Count;indices[old]=index;vertices.Add(rotate*(skin.transform.TransformPoint(original[old])-hand.position));
                        ns.Add(rotate*skin.transform.TransformDirection(normals[old]));uv.Add(originalUv[old]);
                    }
                    triangles.Add(index);
                }
            }
            UnityEngine.Object.DestroyImmediate(mesh);
            if(vertices.Count<10)throw new InvalidOperationException("Could not extract supplied arm: "+name);
            var result=new Mesh{name=name+" first person arm"};result.SetVertices(vertices);result.SetNormals(ns);result.SetUVs(0,uv);result.SetTriangles(triangles,0);result.RecalculateBounds();result.RecalculateTangents();
            Save(result,Folder+"/Meshes/"+name+" first person arm.asset");
        }
        private static void InstallHands(PlayerCameraRig rig) => AnimatedArmsSetup.InstallHands(rig);
        private static GameObject NameplatePrefab()
        {
            var root=new GameObject("Player nameplate",typeof(TextMesh),typeof(PlayerNameplate));
            var text=root.GetComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=64;text.characterSize=.022f;text.fontStyle=FontStyle.Bold;text.richText=false;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
            text.font.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-",64,FontStyle.Bold);
            var material=new Material(Shader.Find("Lostshard/World Sign")){name="Player names"};material.mainTexture=text.font.material.mainTexture;material=Save(material,Folder+"/Materials/Player names.mat");
            root.GetComponent<Renderer>().sharedMaterial=material;root.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;Ref(root.GetComponent<PlayerNameplate>(),"label",text);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Player Nameplate.prefab");UnityEngine.Object.DestroyImmediate(root);return prefab;
        }
    }
}
