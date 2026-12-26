using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Lostshard.UnityGame.Editor
{
    // Scoped follow-up: does not regenerate the town, inventory or imported models.
    public static class MovementPolishSetup
    {
        const string Folder="Assets/Lostshard/Characters/Skeletons";
        static readonly string[] Names={"Blue","Grey","Red"};
        static readonly Color[] Colors={new(.15f,.6f,1),new(1,.66f,.075f),new(1,.08f,.025f)};
        static void Ref(UnityEngine.Object obj,string name,UnityEngine.Object value)
        {var data=new SerializedObject(obj);data.FindProperty(name).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
        static AnimationCurve Curve(AnimationClip clip,string name)
        {var binding=AnimationUtility.GetCurveBindings(clip).First(b=>b.propertyName==name);return AnimationUtility.GetEditorCurve(clip,binding);}
        static float NaturalSpeed(AnimationClip clip,float scale)
        {
            var values=new List<float>();
            foreach(var foot in new[]{"LeftFootT","RightFootT"})
            {
                var y=Curve(clip,foot+".y");var z=Curve(clip,foot+".z");var rootY=Curve(clip,"RootT.y");var rootZ=Curve(clip,"RootT.z");
                float dt=clip.length/120,lowest=Enumerable.Range(0,120).Min(i=>y.Evaluate(i*dt)+rootY.Evaluate(i*dt));
                for(int i=1;i<119;i++)
                {
                    var t=i*dt;
                    if(y.Evaluate(t)+rootY.Evaluate(t)>lowest+.045f)continue;
                    var speed=-(z.Evaluate(t+dt)+rootZ.Evaluate(t+dt)-z.Evaluate(t-dt)-rootZ.Evaluate(t-dt))/(2*dt)*scale;
                    if(speed>.1f)values.Add(speed);
                }
            }
            if(values.Count==0)throw new InvalidOperationException("No planted-foot samples: "+clip.name);
            values.Sort();return values[values.Count/2];
        }
        static Vector3 Motion(string name,Animator animator)
        {
            var source=Directory.GetFiles("Assets/Skeleton_Variants/"+name,"*.fbx").First(p=>p.Contains("animated")).Replace('\\','/');
            var clips=AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
            var gaits=new[]{"Walking","Running","Run_02"}.Select(n=>clips.First(c=>c.name==n)).Select(c=>new {clip=c,speed=NaturalSpeed(c,animator.humanScale)}).OrderBy(x=>x.speed).ToArray();
            var controller=(AnimatorController)animator.runtimeAnimatorController;
            if(!controller.parameters.Any(p=>p.name=="GaitRate"))controller.AddParameter("GaitRate",AnimatorControllerParameterType.Float);
            if(!controller.parameters.Any(p=>p.name=="JumpPhase"))controller.AddParameter("JumpPhase",AnimatorControllerParameterType.Float);
            var machine=controller.layers[0].stateMachine;var locomotion=machine.states.First(s=>s.state.name=="Locomotion").state;
            var tree=(BlendTree)locomotion.motion;
            tree.children=new[]{new ChildMotion{motion=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/Animations/"+name+" Idle.anim"),threshold=0,timeScale=1}}.Concat(gaits.Select(g=>new ChildMotion{motion=g.clip,threshold=g.speed,timeScale=1})).ToArray();
            tree.useAutomaticThresholds=false;locomotion.speedParameter="GaitRate";locomotion.speedParameterActive=true;
            var jump=machine.states.First(s=>s.state.name=="Jump").state;
            var original=clips.First(c=>c.name=="Regular_Jump");var clone=UnityEngine.Object.Instantiate(original);clone.name=name+" In-place jump";
            var binding=AnimationUtility.GetCurveBindings(clone).First(b=>b.propertyName=="RootT.y");
            var root=AnimationUtility.GetEditorCurve(clone,binding);var baseline=root.Evaluate(original.length*.27f);
            var keys=Enumerable.Range(0,225).Select(i=>{var t=original.length*i/224;return new Keyframe(t,Mathf.Min(baseline,root.Evaluate(t)));}).ToArray();
            AnimationUtility.SetEditorCurve(clone,binding,new AnimationCurve(keys));
            var path=Folder+"/Animations/"+name+" In-place jump.anim";var stored=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(stored!=null){EditorUtility.CopySerialized(clone,stored);UnityEngine.Object.DestroyImmediate(clone);EditorUtility.SetDirty(stored);}else{AssetDatabase.CreateAsset(clone,path);stored=clone;}
            jump.motion=stored;jump.timeParameter="JumpPhase";jump.timeParameterActive=true;
            foreach(var transition in locomotion.transitions){transition.duration=.04f;transition.hasFixedDuration=true;}
            foreach(var transition in jump.transitions){transition.duration=.06f;transition.hasFixedDuration=true;transition.hasExitTime=false;}
            EditorUtility.SetDirty(tree);EditorUtility.SetDirty(controller);
            return new Vector3(gaits[0].speed,gaits[1].speed,gaits[2].speed);
        }
        static void Character()
        {
            var path=Folder+"/Skeleton Avatar.prefab";var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var visual=root.GetComponent<SkeletonCharacterVisual>();var data=new SerializedObject(visual);data.FindProperty("gaitSpeeds").arraySize=3;
                for(int i=0;i<3;i++)
                {
                    var variant=root.transform.GetChild(i);var animator=variant.GetComponentInChildren<Animator>(true);
                    data.FindProperty("gaitSpeeds").GetArrayElementAtIndex(i).vector3Value=Motion(Names[i],animator);
                    var fire=variant.GetComponentsInChildren<ParticleSystem>(true).First(p=>p.name=="Living flame");
                    var gradient=fire.colorOverLifetime.color.gradient;var keys=gradient.colorKeys;
                    for(int k=0;k<keys.Length;k++)keys[k].color=k==0?Color.Lerp(Color.white,Colors[i],.45f):Colors[i]*(k==keys.Length-1?.65f:1);
                    gradient.colorKeys=keys;var over=fire.colorOverLifetime;over.color=new ParticleSystem.MinMaxGradient(gradient);
                    variant.GetComponentInChildren<Light>(true).color=Colors[i];
                }
                data.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>(FindObjectsInactive.Include);
            var hand=(Transform)new SerializedObject(hands).FindProperty("hand").objectReferenceValue;
            hand.localPosition=new Vector3(.31f,-.255f,.48f);hand.localRotation=Quaternion.Euler(-12,-12,-12);
        }
        static RectTransform Box(Transform parent,string name,Vector2 position,Vector2 size)
        {
            var rect=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;rect.sizeDelta=size;
            rect.GetComponent<Image>().color=new Color(.12f,.17f,.20f);return rect;
        }
        static Text Label(Transform parent,string value,Vector2 position,Vector2 size,int fontSize=16)
        {
            var rect=new GameObject(value,typeof(RectTransform),typeof(Text)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;rect.sizeDelta=size;
            var text=rect.GetComponent<Text>();text.text=value;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=fontSize;text.color=new Color(.92f,.95f,.92f);text.raycastTarget=false;return text;
        }
        static void Button(Transform parent,string label,Vector2 pos,Vector2 size,OwnerReputationControls controls,string value)
        {
            var rect=Box(parent,label,pos,size);var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=rect.GetComponent<Image>();
            Label(rect,label,new Vector2(5,-4),size-new Vector2(10,6)).alignment=TextAnchor.MiddleCenter;
            UnityEventTools.AddStringPersistentListener(button.onClick,controls.Preview,value);
        }
        static void OwnerUI()
        {
            var workspace=UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
            var content=workspace.transform.Find("Workspace layout/Right extension/Services/Service list/Viewport/Content");
            var previous=content.Find("Owner reputation preview");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var panel=Box(content,"Owner reputation preview",new Vector2(0,-1110),new Vector2(342,280));
            panel.GetComponent<Image>().color=new Color(.075f,.105f,.12f);var controls=panel.gameObject.AddComponent<OwnerReputationControls>();
            Label(panel,"OWNER  /  APPEARANCE TEST",new Vector2(12,-12),new Vector2(320,25),17);
            Label(panel,"Temporary count preview. No saved murders.\nClear or reconnect to restore actual reputation.",new Vector2(12,-44),new Vector2(318,48),14);
            Button(panel,"Blue · 0",new Vector2(12,-103),new Vector2(100,38),controls,"0");
            Button(panel,"Gray · 5",new Vector2(120,-103),new Vector2(100,38),controls,"5");
            Button(panel,"Red · 10",new Vector2(228,-103),new Vector2(100,38),controls,"10");
            var field=Box(panel,"Test count",new Vector2(12,-153),new Vector2(100,38));var input=field.gameObject.AddComponent<InputField>();
            input.textComponent=Label(field,"",new Vector2(8,-6),new Vector2(84,28));input.contentType=InputField.ContentType.IntegerNumber;input.characterLimit=3;input.text="5";
            Ref(controls,"count",input);Button(panel,"Apply count",new Vector2(120,-153),new Vector2(208,38),controls,"input");
            Button(panel,"Clear — actual reputation",new Vector2(12,-207),new Vector2(316,42),controls,"clear");
            Ref(workspace,"ownerServices",panel.gameObject);Ref(workspace,"serviceContent",content);panel.gameObject.SetActive(false);
            PrefabUtility.ApplyPrefabInstance(workspace.gameObject,InteractionMode.AutomatedAction);
        }
        static readonly Vector3 Center=new(2.5f,0,44.3f);
        static Vector3 Point(float radius,float angle,float y)=>Center+new Vector3(radius*Mathf.Cos(angle),y,radius*Mathf.Sin(angle));
        static void Barrier(Transform parent,string name,Vector3 a,Vector3 b)
        {
            var go=new GameObject(name,typeof(BoxCollider));go.transform.SetParent(parent,false);
            go.transform.position=(a+b)*.5f+Vector3.up*.45f;go.transform.rotation=Quaternion.LookRotation(b-a);
            go.GetComponent<BoxCollider>().size=new Vector3(.14f,.9f,Vector3.Distance(a,b)+.025f);
        }
        static void Tube(List<Vector3> vertices,List<int> triangles,Vector3 a,Vector3 b,float radius)
        {
            var axis=(b-a).normalized;var side=Vector3.Cross(axis,Vector3.up);if(side.sqrMagnitude<.01f)side=Vector3.right;side.Normalize();var up=Vector3.Cross(axis,side);int start=vertices.Count;
            for(int i=0;i<6;i++){var offset=(side*Mathf.Cos(i*Mathf.PI/3)+up*Mathf.Sin(i*Mathf.PI/3))*radius;vertices.Add(a+offset);vertices.Add(b+offset);}
            for(int i=0;i<6;i++){int n=(i+1)%6;triangles.AddRange(new[]{start+2*i,start+2*n,start+2*i+1,start+2*n,start+2*n+1,start+2*i+1});}
        }
        public static void Railings()
        {
            var town=GameObject.Find("Order - authored");var previous=town.transform.Find("Solid spiral railings");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var root=new GameObject("Solid spiral railings");root.transform.SetParent(town.transform,false);
            foreach(var renderer in town.GetComponentsInChildren<MeshRenderer>(true))if(renderer.name.StartsWith("Spiral handrail"))renderer.enabled=false;
            var v=new List<Vector3>();var tri=new List<int>();
            for(int dark=0;dark<2;dark++)foreach(float radius in new[]{1.22f,3.12f})
                for(int i=0;i<192;i++)
                {
                    if(radius>2 && i>=188)continue; // Open onto the final landing bridge.
                    float a=-Mathf.PI/2+dark*Mathf.PI+6*Mathf.PI*i/192,b=-Mathf.PI/2+dark*Mathf.PI+6*Mathf.PI*(i+1)/192;
                    var p=Point(radius,a,Mathf.Lerp(.72f,14.6f,i/192f));var q=Point(radius,b,Mathf.Lerp(.72f,14.6f,(i+1)/192f));
                    Barrier(root.transform,"Spiral guard barrier "+dark+" "+radius+" "+i,p,q);
                    Tube(v,tri,p+Vector3.up*.85f,q+Vector3.up*.85f,.035f);
                    if(i%6==0)Tube(v,tri,p,p+Vector3.up*.85f,.028f);
                }
            foreach(float radius in new[]{5.3f,8.05f})for(int i=0;i<128;i++)
            {
                var p=Point(radius,2*Mathf.PI*i/128,14.6f);var q=Point(radius,2*Mathf.PI*(i+1)/128,14.6f);
                if(radius<6 && Mathf.Abs(((p+q)*.5f).x-Center.x)<1.18f)continue;
                Barrier(root.transform,"Terrace guard barrier "+radius+" "+i,p,q);Tube(v,tri,p+Vector3.up*.85f,q+Vector3.up*.85f,.04f);
                if(i%4==0)Tube(v,tri,p,p+Vector3.up*.85f,.03f);
            }
            // The short bridges also need side rails; leave both ends open.
            foreach(int sign in new[]{-1,1})foreach(float side in new[]{-.95f,.95f})
            {
                var p=Center+new Vector3(side,14.6f,sign*2.95f);var q=Center+new Vector3(side,14.6f,sign*5.4f);
                Barrier(root.transform,"Landing guard barrier "+sign+" "+side,p,q);Tube(v,tri,p+Vector3.up*.85f,q+Vector3.up*.85f,.035f);
            }
            var mesh=new Mesh{name="Smooth spiral safety rails",vertices=v.ToArray(),triangles=tri.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();
            var path="Assets/Lostshard/Art/Order/Spiral safety rails.asset";var stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(stored!=null){EditorUtility.CopySerialized(mesh,stored);UnityEngine.Object.DestroyImmediate(mesh);mesh=stored;EditorUtility.SetDirty(mesh);}else AssetDatabase.CreateAsset(mesh,path);
            var art=new GameObject("Gold rails and balusters",typeof(MeshFilter),typeof(MeshRenderer));art.transform.SetParent(root.transform,false);art.GetComponent<MeshFilter>().sharedMesh=mesh;
            art.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lostshard/Art/Order/Materials/Gold.mat");
            OrderFeelSetup.ExportDecorCollision(town);PrefabUtility.ApplyPrefabInstance(town,InteractionMode.AutomatedAction);
        }
        [MenuItem("Lostshard/Polish/Apply movement, owner previews and safety rails")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            Character();OwnerUI();Railings();AssetDatabase.SaveAssets();
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
    }
}
