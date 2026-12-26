using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
using Object=UnityEngine.Object;

public static class ModularBuildingSetup
{
    const string Root="Assets/Lostshard/Art/BuildingV2";
    static GameObject Rect(string name,Transform parent,Vector2 position,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=size;return go;
    }
    static Text Label(string name,Transform parent,string content,Vector2 position,Vector2 size,int fontSize=18)
    {
        var go=Rect(name,parent,position,size);var text=go.AddComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=fontSize;text.alignment=TextAnchor.MiddleCenter;text.color=new Color(.92f,.93f,.89f);text.text=content;text.raycastTarget=false;return text;
    }
    static Image Plate(string name,Transform parent,Vector2 position,Vector2 size,Color color)
    {
        var image=Rect(name,parent,position,size).AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;
    }
    static void Set(UnityEngine.Object component,string field,UnityEngine.Object value){var so=new SerializedObject(component);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    public static string Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
        var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Lostshard/Scenes/Lostshard Playtest.unity")throw new Exception("Open current playtest scene");
        var session=Object.FindFirstObjectByType<GameplaySession>();var gameplay=session.GetComponent<LostshardGameplay>();var ui=session.GetComponent<PlaytestInterface>();var camera=Object.FindFirstObjectByType<PlayerCameraRig>();
        var parent=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name=="Editable Lostshard UI");
        if(parent.Find("Modular building picker")!=null)throw new Exception("Picker already installed; edit saved objects in place");
        string catPath=Root+"/Modular building catalog.asset";var catalog=AssetDatabase.LoadAssetAtPath<ModularBuildingCatalog>(catPath);if(catalog==null){catalog=ScriptableObject.CreateInstance<ModularBuildingCatalog>();AssetDatabase.CreateAsset(catalog,catPath);}
        catalog.entries=(from BuildingKind kind in Enum.GetValues(typeof(BuildingKind)) from BuildingTier tier in Enum.GetValues(typeof(BuildingTier)) select new ModularBuildingCatalog.Entry{kind=kind,tier=tier,prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+kind+" "+tier+".prefab"),icon=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Icons/"+kind+" "+tier+".png")}).ToArray();
        if(catalog.entries.Any(e=>e.prefab==null||e.icon==null))throw new Exception("Generate and render the complete library first");
        catalog.validPreview=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Preview blue.mat");catalog.invalidPreview=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Preview red.mat");catalog.buildingPlan=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/BuildingPlan/Building Plan.prefab");catalog.planIcon=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/BuildingPlan/Building Plan.png");EditorUtility.SetDirty(catalog);
        var presenter=session.GetComponent<ModularBuildingPresenter>();if(presenter==null)presenter=session.gameObject.AddComponent<ModularBuildingPresenter>();Set(presenter,"catalog",catalog);Set(presenter,"session",session);Set(presenter,"gameplay",gameplay);
        var controller=session.GetComponent<ModularBuildingController>();if(controller==null)controller=session.gameObject.AddComponent<ModularBuildingController>();
        var picker=Rect("Modular building picker",parent,Vector2.zero,new Vector2(640,680));
        // Ring cutout keeps the surrounding world visible. Authored images/labels remain editable.
        var ringTexture=new Texture2D(256,256,TextureFormat.RGBA32,false);var pixels=new Color[256*256];for(int y=0;y<256;y++)for(int x=0;x<256;x++){float radius=Vector2.Distance(new Vector2(x+.5f,y+.5f),Vector2.one*128);pixels[y*256+x]=radius>71&&radius<124?new Color(.035f,.075f,.10f,.88f):Color.clear;}ringTexture.SetPixels(pixels);ringTexture.Apply();string ringPath=Root+"/Icons/Picker ring.png";File.WriteAllBytes(ringPath,ringTexture.EncodeToPNG());Object.DestroyImmediate(ringTexture);AssetDatabase.ImportAsset(ringPath);var importer=(TextureImporter)AssetImporter.GetAtPath(ringPath);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.SaveAndReimport();
        var ring=Plate("Circular surround",picker.transform,Vector2.zero,new Vector2(550,550),Color.white);ring.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ringPath);
        Plate("Center backing",picker.transform,Vector2.zero,new Vector2(235,195),new Color(.025f,.055f,.075f,.96f));
        var title=Label("Selected piece",picker.transform,"Square foundation",new Vector2(0,48),new Vector2(225,56),22);title.fontStyle=FontStyle.Bold;
        var cost=Label("Tier and resources",picker.transform,"Wood",new Vector2(0,-13),new Vector2(225,66),18);
        var help=Label("Picker controls",picker.transform,"Release RMB to choose",new Vector2(0,-69),new Vector2(230,40),14);
        var icons=new Image[7];var highlights=new Image[7];var labels=new Text[7];
        for(int i=0;i<7;i++){var slot=Rect("Piece "+(i+1),picker.transform,Vector2.zero,new Vector2(126,116));highlights[i]=slot.AddComponent<Image>();highlights[i].raycastTarget=false;icons[i]=Plate("Prefab icon",slot.transform,new Vector2(0,13),new Vector2(82,76),Color.white);icons[i].preserveAspect=true;labels[i]=Label("Piece name",slot.transform,"Piece",new Vector2(0,-38),new Vector2(124,36),14);}
        var categoryLabels=new Text[5];string[] names={"Decks","Walls","Roofs","Access","Inserts"};for(int i=0;i<5;i++){var category=Rect(names[i],picker.transform,new Vector2(-240+i*120,-310),new Vector2(112,36));category.AddComponent<Image>().color=new Color(.05f,.09f,.12f,.97f);var button=category.AddComponent<Button>();categoryLabels[i]=Label("Category",category.transform,names[i],Vector2.zero,new Vector2(112,36),17);UnityEventTools.AddIntPersistentListener(button.onClick,controller.SetCategory,i);}
        var guide=Label("Modular building guidance",parent,"",new Vector2(0,-280),new Vector2(920,64),18);guide.gameObject.SetActive(false);var outline=guide.gameObject.AddComponent<Outline>();outline.effectColor=new Color(0,0,0,.95f);outline.effectDistance=new Vector2(1,-1);
        foreach(var pair in new[]{("session",(Object)session),("gameplay",gameplay),("ui",ui),("cameraRig",camera),("aim",camera.GetComponent<Camera>()),("presenter",presenter),("picker",picker),("title",title),("costLabel",cost),("help",help),("guidance",guide)})Set(controller,pair.Item1,pair.Item2);
        var serialized=new SerializedObject(controller);void Array(string name,Object[] values){var property=serialized.FindProperty(name);property.arraySize=values.Length;for(int i=0;i<values.Length;i++)property.GetArrayElementAtIndex(i).objectReferenceValue=values[i];}Array("icons",icons);Array("highlights",highlights);Array("labels",labels);Array("categoryLabels",categoryLabels);serialized.ApplyModifiedPropertiesWithoutUndo();
        Directory.CreateDirectory("Assets/Lostshard/UI/Building");AssetDatabase.Refresh();picker.SetActive(false);PrefabUtility.SaveAsPrefabAsset(picker,"Assets/Lostshard/UI/Building/Building picker.prefab");
        var craftParent=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(t=>t.name=="Crafting"&&t.GetComponent<RectTransform>()!=null);
        // Use a small independent button within the existing crafting page; never rebuild its controls.
        var workspace=Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);var workspaceSo=new SerializedObject(workspace);var pages=workspaceSo.FindProperty("pages");
        if(pages!=null&&pages.isArray&&pages.arraySize>0){var page=pages.GetArrayElementAtIndex(0);if(page.propertyType==SerializedPropertyType.ObjectReference&&page.objectReferenceValue is GameObject obj)craftParent=obj.transform;}
        if(craftParent==null)throw new Exception("Crafting page missing");
        craftParent=craftParent.Find("Recipes/Viewport/Content");if(craftParent==null)throw new Exception("Recipe content missing");
        var craftContent=(RectTransform)craftParent;float recipeY=craftContent.sizeDelta.y;craftContent.sizeDelta=new Vector2(craftContent.sizeDelta.x,recipeY+76);
        var craft=Rect("Craft Building Plan - 2 planks 1 stick",craftParent,new Vector2(0,-230),new Vector2(340,38));craft.AddComponent<Image>().color=new Color(.12f,.24f,.30f);var craftRect=(RectTransform)craft.transform;craftRect.anchorMin=craftRect.anchorMax=new Vector2(0,1);craftRect.anchoredPosition=new Vector2(171,-recipeY-34);var craftButton=craft.AddComponent<Button>();Label("Recipe",craft.transform,"Building Plan  ·  2 planks + 1 stick",Vector2.zero,new Vector2(335,38),17);UnityEventTools.AddPersistentListener(craftButton.onClick,controller.CraftPlan);
        foreach(var guid in AssetDatabase.FindAssets("t:InventoryItemArt")){var art=AssetDatabase.LoadAssetAtPath<InventoryItemArt>(AssetDatabase.GUIDToAssetPath(guid));var so=new SerializedObject(art);var property=so.FindProperty("icons");if(property.arraySize<=(int)InventoryItem.BuildingPlan)property.arraySize=(int)InventoryItem.BuildingPlan+1;property.GetArrayElementAtIndex((int)InventoryItem.BuildingPlan).objectReferenceValue=catalog.planIcon;so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(art);}
        void Held(SkeletonHeldItems held){if(held!=null)Set(held,"buildingPlanPrefab",catalog.buildingPlan);}
        foreach(var held in Object.FindObjectsByType<SkeletonHeldItems>(FindObjectsInactive.Include,FindObjectsSortMode.None))Held(held);
        string skeleton="Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab";var avatar=PrefabUtility.LoadPrefabContents(skeleton);try{Held(avatar.GetComponent<SkeletonHeldItems>());PrefabUtility.SaveAsPrefabAsset(avatar,skeleton);}finally{PrefabUtility.UnloadPrefabContents(avatar);}
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Catalog, saved radial prefab, physical item art, controller and presenter installed";
    }
}
