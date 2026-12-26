using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class WorldHierarchyOrganizer
    {
        public const string World="01 World - edit scenery";
        public const string Character="02 Character and camera";
        public const string Lighting="03 Lighting";
        public const string Interface="04 Interface - screens";
        public const string Systems="90 Game systems";
        public const string Markers="99 Reference markers - not town controls";
        public static GameObject Find(string name)=>SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.name==name)?.gameObject;
        static Dictionary<string,int> References(Scene scene)
        {
            var result=new Dictionary<string,int>();
            foreach(var behaviour in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>(true)).Where(b=>b!=null))
            {
                var iterator=new SerializedObject(behaviour).GetIterator();
                while(iterator.Next(true))if(iterator.propertyType==SerializedPropertyType.ObjectReference)
                    result[behaviour.GetInstanceID()+":"+iterator.propertyPath]=iterator.objectReferenceInstanceIDValue;
            }
            return result;
        }
        [MenuItem("Lostshard/World/Organize playable hierarchy")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before organizing saved objects.");
            var scene=SceneManager.GetActiveScene();
            if(scene.path!="Assets/Lostshard/Scenes/Lostshard Playtest.unity")throw new InvalidOperationException("Open Lostshard Playtest first.");
            var restore="Temp/restore/WorldOrganization";Directory.CreateDirectory(restore);
            if(!File.Exists(restore+"/before-current.unity")&&!EditorSceneManager.SaveScene(scene,restore+"/before-current.unity",true))throw new IOException("Could not preserve current scene.");
            var transforms=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            var matrices=transforms.ToDictionary(t=>t,t=>t.localToWorldMatrix);var active=transforms.ToDictionary(t=>t,t=>t.gameObject.activeInHierarchy);
            var references=References(scene);Undo.IncrementCurrentGroup();var undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Organize Lostshard hierarchy");
            var sections=new[]{
                (name:World,children:new[]{"Order - authored","Editable wilderness resources","World","Authored Lostshard districts","WorldPresentation"}),
                (name:Character,children:new[]{"Player","Main Camera"}),
                (name:Lighting,children:new[]{"Sun"}),
                (name:Interface,children:new[]{"LoginCanvas","GameHud","Editable Lostshard UI","EventSystem"}),
                (name:Systems,children:new[]{"GameSession"}),
                (name:Markers,children:new[]{"Order Anchor","Chaos Surface Anchor"})};
            try
            {
                for(int section=0;section<sections.Length;section++)
                {
                    var group=Find(sections[section].name);
                    if(group==null){group=new GameObject(sections[section].name);Undo.RegisterCreatedObjectUndo(group,"Create scene section");}
                    if(group.transform.position!=Vector3.zero||group.transform.rotation!=Quaternion.identity||group.transform.localScale!=Vector3.one)
                        throw new InvalidOperationException("Organization folders must have identity transforms: "+group.name);
                    group.transform.SetSiblingIndex(section);
                    foreach(var name in sections[section].children)
                    {
                        var child=Find(name);if(child==null)throw new InvalidOperationException("Expected existing object: "+name);
                        if(child.transform.parent!=group.transform)Undo.SetTransformParent(child.transform,group.transform,"Group "+name);
                    }
                }
                float maximum=0;
                foreach(var entry in matrices)
                {
                    var current=entry.Key.localToWorldMatrix;for(int i=0;i<16;i++)maximum=Mathf.Max(maximum,Mathf.Abs(current[i]-entry.Value[i]));
                    if(active[entry.Key]!=entry.Key.gameObject.activeInHierarchy)throw new InvalidOperationException("An object's active state changed: "+entry.Key.name);
                }
                if(maximum>.0001f)throw new InvalidOperationException("An existing world transform changed: "+maximum);
                var after=References(scene);
                if(references.Count!=after.Count||references.Any(p=>!after.TryGetValue(p.Key,out var value)||value!=p.Value))throw new InvalidOperationException("A serialized gameplay reference changed.");
                Undo.CollapseUndoOperations(undo);EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save organization.");
                Directory.CreateDirectory("../_codex_build/world-organization");
                File.WriteAllText("../_codex_build/world-organization/organization-check.json",JsonUtility.ToJson(new Check{transforms=transforms.Length,references=references.Count,maxWorldMatrixDelta=maximum},true));
                CleanSceneView();FrameOrder();
            }
            catch{Undo.RevertAllDownToGroup(undo);throw;}
        }
        [Serializable]class Check{public int transforms,references;public float maxWorldMatrixDelta;}
        [MenuItem("Lostshard/World/Clean scenery view")]
        public static void CleanSceneView()
        {
            // Editor visibility only: do not disable canvases, cameras, scripts, or gameplay objects.
            foreach(var name in new[]{Interface,"Main Camera"}){var go=Find(name);if(go!=null)SceneVisibilityManager.instance.Hide(go,true);}
            foreach(SceneView view in SceneView.sceneViews){view.in2DMode=false;view.drawGizmos=false;view.sceneLighting=true;}
            SceneView.RepaintAll();
        }
        [MenuItem("Lostshard/World/Show interface and editor helpers")]
        public static void ShowHelpers()
        {
            foreach(var name in new[]{Interface,"Main Camera"}){var go=Find(name);if(go!=null)SceneVisibilityManager.instance.Show(go,true);}
            foreach(SceneView view in SceneView.sceneViews)view.drawGizmos=true;
            SceneView.RepaintAll();
        }
        public static void Select(string name,bool frame=true)
        {
            var go=Find(name);if(go==null)return;
            SceneVisibilityManager.instance.Show(go,true);Selection.activeGameObject=go;
            if(frame)
            {
                var renderers=go.GetComponentsInChildren<Renderer>(true);var bounds=new Bounds(go.transform.position,Vector3.one*8);
                if(renderers.Length>0){bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);}
                var view=SceneView.lastActiveSceneView;if(view!=null){view.in2DMode=false;view.LookAt(bounds.center,Quaternion.Euler(48,-32,0),Mathf.Max(4,bounds.extents.magnitude*.9f),false,true);view.Repaint();}
            }
            EditorGUIUtility.PingObject(go);
        }
        [MenuItem("Lostshard/World/Frame Order")]
        public static void FrameOrder()=>Select("Order - authored");
        public static void FrameChaos()
        {
            Select("Chaos Surface Anchor",false);var view=SceneView.lastActiveSceneView;var marker=Find("Chaos Surface Anchor");
            if(view!=null&&marker!=null)view.LookAt(marker.transform.position,Quaternion.Euler(48,-32,0),38,false,true);
        }
        public static void SelectRock()
        {
            var root=Find("Editable wilderness resources");if(root==null)return;
            var node=root.GetComponentsInChildren<ResourceNodeView>(true).FirstOrDefault(n=>n.DisplayName=="Stone")??root.GetComponentsInChildren<ResourceNodeView>(true).FirstOrDefault();
            if(node!=null)Select(node.name);
        }
    }

    public sealed class WorldEditingGuide : EditorWindow
    {
        Vector2 scroll;
        [MenuItem("Lostshard/World Editing Guide")]
        public static void Open(){var window=GetWindow<WorldEditingGuide>("World Editing Guide");window.minSize=new Vector2(350,430);window.Show();}
        void Asset(string label,string path)
        {if(GUILayout.Button(label)){var asset=AssetDatabase.LoadMainAssetAtPath(path);Selection.activeObject=asset;if(asset!=null)EditorGUIUtility.PingObject(asset);}}
        void OnGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);
            GUILayout.Label("Lostshard: start here",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Edit saved objects outside Play Mode. Runtime-generated children usually disappear when Play stops. Keep the numbered folder transforms at zero position/rotation and unit scale.",MessageType.Info);
            if(GUILayout.Button("Clean scenery view"))WorldHierarchyOrganizer.CleanSceneView();
            if(GUILayout.Button("Show interface and editor helpers"))WorldHierarchyOrganizer.ShowHelpers();
            GUILayout.Space(8);GUILayout.Label("Find the thing you want to edit",EditorStyles.boldLabel);
            if(GUILayout.Button("Order town: select and frame"))WorldHierarchyOrganizer.FrameOrder();
            if(GUILayout.Button("Mineable resources: select an example"))WorldHierarchyOrganizer.SelectRock();
            if(GUILayout.Button("Terrain settings (World component)"))WorldHierarchyOrganizer.Select("World",false);
            Asset("Terrain material","Assets/Lostshard/Art/Order/Materials/Order and wilderness ground.mat");
            Asset("Tree / rock / ground-cover choices","Assets/Lostshard/Environment/Lostshard Environment Profile.asset");
            Asset("Skeleton prefab","Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab");
            Asset("Held tools catalog","Assets/Lostshard/Characters/Skeletons/Held Items/Held item catalog.asset");
            if(GUILayout.Button("Saved inventory and UI"))WorldHierarchyOrganizer.Select("Editable Lostshard UI");
            GUILayout.Space(8);GUILayout.Label("What are the anchors?",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Order Anchor and Chaos Surface Anchor are empty location markers, not parents or relocation controls. Moving them does not move towns, services or server collision. Chaos geometry is generated during Play; the marker alone has no editable town mesh.",MessageType.None);
            if(GUILayout.Button("Chaos location (generated in Play)"))WorldHierarchyOrganizer.FrameChaos();
            GUILayout.Space(8);GUILayout.Label("Safe changes / coordinated changes",EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Colors, textures, decorative detail and saved visual models are good first edits. Moving solid buildings, services, resource positions or whole towns needs matching server data/collision. Don't run old setup tools just to restyle something.",EditorStyles.wordWrappedLabel);
            GUILayout.Space(8);GUILayout.Label("Recommended next milestone",EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Review the B building plan, R rotation, crafted doors and walkable stairs outside town protection. The accepted rock family now covers stone/ore and berries have saved bushes. Check native punch/tool contact and creature recoil in first person and F5. See BUILDING-PLAN-GUIDE.md and phase 11 for controls and remaining acceptance.",EditorStyles.wordWrappedLabel);
            if(GUILayout.Button("Find the written editing guide"))EditorUtility.RevealInFinder(Path.GetFullPath("../docs/WORLD-EDITING-GUIDE.md"));
            if(GUILayout.Button("Find the staged visual plan"))EditorUtility.RevealInFinder(Path.GetFullPath("../docs/VISUAL-DEVELOPMENT-PLAN.md"));
            GUILayout.Space(8);using(new EditorGUI.DisabledScope(EditorApplication.isPlaying))if(GUILayout.Button("Organize existing playable scene"))WorldHierarchyOrganizer.Apply();
            EditorGUILayout.EndScrollView();
        }
    }
}
