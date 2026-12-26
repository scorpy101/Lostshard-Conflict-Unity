using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace Lostshard.UnityGame.Editor
{
    public static class BuildingPlanSetup
    {
        const string Folder="Assets/Lostshard/Art/Construction";
        static Material Mat(string name,Color color,bool transparent=false)
        {
            var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.name=name;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.18f);
            if(transparent){m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType","Transparent");m.renderQueue=3000;}EditorUtility.SetDirty(m);return m;
        }
        static GameObject Rect(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=anchor;r.anchoredPosition=pos;r.sizeDelta=size;return go;
        }
        static Text Text(string name,Transform parent,string text,Vector2 anchor,Vector2 pos,Vector2 size,int fontSize)
        {
            var go=Rect(name,parent,anchor,pos,size);var label=go.AddComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=fontSize;label.text=text;label.color=new Color(.9f,.92f,.9f);label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return label;
        }
        static Button Button(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            var go=Rect(name,parent,new Vector2(.5f,1),pos,size);var image=go.AddComponent<Image>();image.color=new Color(.10f,.17f,.21f,.99f);var button=go.AddComponent<Button>();Text("Label",go.transform,name,new Vector2(.5f,.5f),Vector2.zero,size-Vector2.one*8,18);return button;
        }
        [MenuItem("Lostshard/World/Install building plan kit")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Lostshard/Art","Construction");
            var palette=AssetDatabase.LoadAssetAtPath<ConstructionPalette>(Folder+"/Construction palette.asset");if(palette==null){palette=ScriptableObject.CreateInstance<ConstructionPalette>();AssetDatabase.CreateAsset(palette,Folder+"/Construction palette.asset");}
            palette.timber=Mat("Warm structural timber",new Color(.37f,.25f,.14f));palette.stone=Mat("Building stone",new Color(.48f,.51f,.46f));palette.clay=Mat("Building terracotta",new Color(.53f,.29f,.19f));palette.glass=Mat("Window glass",new Color(.35f,.63f,.74f,.3f),true);palette.metal=Mat("Building fittings",new Color(.43f,.43f,.39f));palette.validPreview=Mat("Valid building preview",new Color(.16f,.85f,.53f,.32f),true);palette.blockedPreview=Mat("Blocked building preview",new Color(.94f,.18f,.13f,.35f),true);
            var plan=new GameObject("Building plan - replaceable model");var paper=GameObject.CreatePrimitive(PrimitiveType.Cube);paper.name="Blueprint paper";paper.transform.SetParent(plan.transform,false);paper.transform.localPosition=new Vector3(0,.20f,0);paper.transform.localScale=new Vector3(.20f,.24f,.012f);paper.GetComponent<Renderer>().sharedMaterial=Mat("Blueprint blue",new Color(.07f,.23f,.42f));UnityEngine.Object.DestroyImmediate(paper.GetComponent<Collider>());
            var ink=Mat("Blueprint lines",new Color(.7f,.87f,.9f));
            for(int i=0;i<4;i++){var line=GameObject.CreatePrimitive(PrimitiveType.Cube);line.name="Plan grid line";line.transform.SetParent(paper.transform,false);line.transform.localPosition=new Vector3(-.36f+i*.24f,0,-.6f);line.transform.localScale=new Vector3(.012f,.84f,.1f);line.GetComponent<Renderer>().sharedMaterial=ink;UnityEngine.Object.DestroyImmediate(line.GetComponent<Collider>());}
            for(int i=0;i<4;i++){var line=GameObject.CreatePrimitive(PrimitiveType.Cube);line.name="Horizontal plan grid";line.transform.SetParent(paper.transform,false);line.transform.localPosition=new Vector3(0,-.36f+i*.24f,-.6f);line.transform.localScale=new Vector3(.84f,.012f,.1f);line.GetComponent<Renderer>().sharedMaterial=ink;UnityEngine.Object.DestroyImmediate(line.GetComponent<Collider>());}
            palette.buildingPlan=PrefabUtility.SaveAsPrefabAsset(plan,Folder+"/Building plan.prefab");UnityEngine.Object.DestroyImmediate(plan);EditorUtility.SetDirty(palette);
            var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var controller=session.GetComponent<BuildingPlanController>();if(controller==null)controller=Undo.AddComponent<BuildingPlanController>(session.gameObject);
            var uiRoot=WorldHierarchyOrganizer.Find("Editable Lostshard UI");var old=uiRoot.transform.Find("Building plan menu");if(old!=null)Undo.DestroyObjectImmediate(old.gameObject);old=uiRoot.transform.Find("Building plan guidance");if(old!=null)Undo.DestroyObjectImmediate(old.gameObject);
            var menu=Rect("Building plan menu",uiRoot.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(460,590));menu.AddComponent<Image>().color=new Color(.035f,.075f,.09f,.98f);
            Text("Title",menu.transform,"BUILDING PLAN",new Vector2(.5f,1),new Vector2(0,-34),new Vector2(420,46),26);
            Text("Help",menu.transform,"Choose a part and material. R rotates the preview.\nPieces snap to a shared 2.25 m grid.",new Vector2(.5f,1),new Vector2(0,-82),new Vector2(420,50),15);
            for(int i=0;i<BuildingPlan.Names.Length;i++){var button=Button(BuildingPlan.Names[i],menu.transform,new Vector2(0,-135-i*45),new Vector2(400,39));UnityEventTools.AddIntPersistentListener(button.onClick,controller.Choose,i);}
            for(int i=0;i<3;i++){var button=Button(new[]{"Wood","Stone","Clay"}[i],menu.transform,new Vector2(-140+i*140,-512),new Vector2(125,37));UnityEventTools.AddIntPersistentListener(button.onClick,controller.SetMaterial,i);}
            var stop=Button("Close / stop building",menu.transform,new Vector2(0,-557),new Vector2(400,36));UnityEventTools.AddPersistentListener(stop.onClick,controller.Stop);menu.SetActive(false);
            var guide=Text("Building plan guidance",uiRoot.transform,"",new Vector2(.5f,0),new Vector2(0,150),new Vector2(760,65),19);guide.gameObject.SetActive(false);
            var data=new SerializedObject(controller);data.FindProperty("session").objectReferenceValue=session;data.FindProperty("gameplay").objectReferenceValue=session.GetComponent<LostshardGameplay>();data.FindProperty("ui").objectReferenceValue=session.GetComponent<PlaytestInterface>();data.FindProperty("cameraRig").objectReferenceValue=Camera.main.GetComponent<PlayerCameraRig>();data.FindProperty("aim").objectReferenceValue=Camera.main;data.FindProperty("palette").objectReferenceValue=palette;data.FindProperty("menu").objectReferenceValue=menu;data.FindProperty("guidance").objectReferenceValue=guide;data.ApplyModifiedProperties();
            foreach(var presenter in UnityEngine.Object.FindObjectsByType<PlacedBlockPresenter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){var p=new SerializedObject(presenter);p.FindProperty("palette").objectReferenceValue=palette;p.ApplyModifiedProperties();}
            void Held(SkeletonHeldItems held){var h=new SerializedObject(held);h.FindProperty("buildingPlanPrefab").objectReferenceValue=palette.buildingPlan;h.FindProperty("toolOrientationCorrection").vector3Value=new Vector3(0,-90,0);h.ApplyModifiedPropertiesWithoutUndo();}
            foreach(var held in UnityEngine.Object.FindObjectsByType<SkeletonHeldItems>(FindObjectsInactive.Include,FindObjectsSortMode.None))Held(held);
            var path="Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);try{Held(prefab.GetComponent<SkeletonHeldItems>());PrefabUtility.SaveAsPrefabAsset(prefab,path);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(session.gameObject.scene);EditorSceneManager.SaveScene(session.gameObject.scene);
        }
    }
}
