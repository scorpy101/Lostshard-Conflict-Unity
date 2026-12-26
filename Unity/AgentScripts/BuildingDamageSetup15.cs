using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
using Object=UnityEngine.Object;
public static class BuildingDamageSetup15
{
    static Sprite rounded;
    static GameObject Rect(string name,Transform parent,Vector2 pos,Vector2 size)
    {var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return go;}
    static Image Plate(string name,Transform parent,Vector2 pos,Vector2 size,Color color)
    {var image=Rect(name,parent,pos,size).AddComponent<Image>();image.sprite=rounded;image.type=Image.Type.Sliced;image.color=color;return image;}
    static Text Label(string name,Transform parent,string text,Vector2 pos,Vector2 size,int font=18)
    {var label=Rect(name,parent,pos,size).AddComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=font;label.alignment=TextAnchor.MiddleCenter;label.color=new Color(.92f,.94f,.91f);label.raycastTarget=false;label.text=text;return label;}
    static Button Button(string name,Transform parent,Vector2 pos,Vector2 size)
    {var image=Plate(name,parent,pos,size,new Color(.13f,.23f,.28f));var button=image.gameObject.AddComponent<Button>();Label("Label",button.transform,name,Vector2.zero,size-Vector2.one*8,17);return button;}
    static void Set(Object target,string field,Object value){var s=new SerializedObject(target);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    public static string Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");var scene=EditorSceneManager.GetActiveScene();if(!scene.path.EndsWith("Lostshard Playtest.unity"))throw new Exception("Use playable scene");
        var uiRoot=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name=="Editable Lostshard UI");if(uiRoot.Find("View settings overlay")!=null)throw new Exception("Already installed: edit saved UI in place");
        rounded=uiRoot.GetComponentsInChildren<Image>(true).FirstOrDefault(i=>i.sprite!=null&&i.type==Image.Type.Sliced)?.sprite;
        var session=Object.FindFirstObjectByType<GameplaySession>();var ui=session.GetComponent<PlaytestInterface>();var rig=Object.FindFirstObjectByType<PlayerCameraRig>();var settings=session.gameObject.AddComponent<PlayerViewSettings>();
        var overlay=Plate("View settings overlay",uiRoot,Vector2.zero,Vector2.zero,new Color(0,0,0,.48f)).gameObject;var root=(RectTransform)overlay.transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        var panel=Plate("Settings panel",overlay.transform,Vector2.zero,new Vector2(480,300),new Color(.035f,.065f,.085f)).transform;
        Label("Title",panel,"VIEW SETTINGS",new Vector2(0,108),new Vector2(430,40),28).color=new Color(1,.80f,.39f);
        Label("Field of view",panel,"Field of view",new Vector2(-80,50),new Vector2(240,40),22);
        var value=Label("FOV value",panel,"75°",new Vector2(145,50),new Vector2(100,40),26);
        var sliderRoot=Rect("Field of view slider",panel,new Vector2(0,3),new Vector2(370,38));var slider=sliderRoot.AddComponent<Slider>();slider.minValue=55;slider.maxValue=100;slider.wholeNumbers=true;slider.value=75;
        Plate("Track",sliderRoot.transform,Vector2.zero,new Vector2(370,8),new Color(.15f,.21f,.24f)).raycastTarget=false;
        var fillArea=Rect("Fill area",sliderRoot.transform,Vector2.zero,new Vector2(346,8));var fill=Plate("Fill",fillArea.transform,Vector2.zero,new Vector2(346,8),new Color(.82f,.65f,.32f));fill.raycastTarget=false;slider.fillRect=(RectTransform)fill.transform;slider.fillRect.sizeDelta=Vector2.zero;
        var handleArea=Rect("Handle area",sliderRoot.transform,Vector2.zero,new Vector2(346,32));var handle=Plate("Handle",handleArea.transform,Vector2.zero,new Vector2(24,32),new Color(.93f,.87f,.68f));slider.handleRect=(RectTransform)handle.transform;slider.handleRect.sizeDelta=new Vector2(24,0);slider.targetGraphic=handle;
        Label("Help",panel,"Higher values show more of the room.\nSaved on this computer. Default: 75°.",new Vector2(0,-47),new Vector2(430,56),17);
        var reset=Button("Reset to 75°",panel,new Vector2(-110,-111),new Vector2(185,40));UnityEventTools.AddPersistentListener(reset.onClick,settings.ResetView);
        var close=Button("Done",panel,new Vector2(110,-111),new Vector2(185,40));UnityEventTools.AddPersistentListener(close.onClick,settings.Close);UnityEventTools.AddPersistentListener(slider.onValueChanged,settings.Changed);
        Set(settings,"panel",overlay);Set(settings,"slider",slider);Set(settings,"value",value);Set(settings,"cameraRig",rig);Set(settings,"session",session);Set(settings,"inventory",ui);
        var rigData=new SerializedObject(rig);rigData.FindProperty("fieldOfView").floatValue=75;rigData.ApplyModifiedPropertiesWithoutUndo();rig.GetComponent<Camera>().fieldOfView=75;
        var workspace=Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);var w=new SerializedObject(workspace);var window=(GameObject)w.FindProperty("window").objectReferenceValue;var rail=window.transform.Find("Workspace layout/Side tabs");if(rail==null)throw new Exception("Saved side tab rail missing");
        var view=Button("View / FOV",rail,new Vector2(48,-412),new Vector2(96,44));var viewRect=(RectTransform)view.transform;viewRect.anchorMin=viewRect.anchorMax=new Vector2(0,1);UnityEventTools.AddPersistentListener(view.onClick,settings.Open);
        var login=Object.FindFirstObjectByType<LocalLoginView>(FindObjectsInactive.Include);var data=new SerializedObject(login);var home=(GameObject)data.FindProperty("homePage").objectReferenceValue;var main=Button("View settings",home.transform,new Vector2(0,-175),new Vector2(340,54));UnityEventTools.AddPersistentListener(main.onClick,settings.Open);
        var owner=(GameObject)w.FindProperty("ownerServices").objectReferenceValue;var controls=owner.GetComponent<OwnerReputationControls>();var ownerRect=(RectTransform)owner.transform;ownerRect.sizeDelta=new Vector2(ownerRect.sizeDelta.x,425);
        var title=Label("Building tests",owner.transform,"BUILDING TESTS  /  ADMIN ONLY",new Vector2(171,-278),new Vector2(320,28),17);var titleRect=(RectTransform)title.transform;titleRect.anchorMin=titleRect.anchorMax=new Vector2(0,1);
        var free=Button("Unlimited building ON",owner.transform,new Vector2(171,-322),new Vector2(316,38));((RectTransform)free.transform).anchorMin=((RectTransform)free.transform).anchorMax=new Vector2(0,1);UnityEventTools.AddPersistentListener(free.onClick,controls.UnlimitedBuilding);
        var survival=Button("Normal costs / survival",owner.transform,new Vector2(171,-371),new Vector2(316,38));((RectTransform)survival.transform).anchorMin=((RectTransform)survival.transform).anchorMax=new Vector2(0,1);UnityEventTools.AddPersistentListener(survival.onClick,controls.SurvivalBuilding);
        overlay.SetActive(false);System.IO.Directory.CreateDirectory("Assets/Lostshard/UI/Settings");AssetDatabase.Refresh();PrefabUtility.SaveAsPrefabAsset(overlay,"Assets/Lostshard/UI/Settings/View settings.prefab");AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Saved FOV controls, title/backpack links and admin building controls";
    }
}
