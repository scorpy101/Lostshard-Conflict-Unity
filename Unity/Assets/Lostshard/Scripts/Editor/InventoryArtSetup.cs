using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Lostshard.UnityGame.Editor
{
    public static class InventoryArtSetup
    {
        private const string Folder = "Assets/Lostshard/UI/Inventory";
        [MenuItem("Lostshard/UI/Apply item artwork and skill rows")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var art = AssetDatabase.LoadAssetAtPath<InventoryItemArt>(Folder + "/Item art.asset");
            if (art == null) { art = ScriptableObject.CreateInstance<InventoryItemArt>(); AssetDatabase.CreateAsset(art, Folder + "/Item art.asset"); }
            var data = new SerializedObject(art); var icons = data.FindProperty("icons"); icons.arraySize = 40;
            for (var i = 1; i < 40; i++)
            {
                var path = Folder + "/Icons/" + ((InventoryItem)i) + ".png";
                if (!File.Exists(path)) throw new InvalidOperationException("Missing item artwork: " + path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport(); icons.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            var workspace = UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
            Set(workspace, "itemArt", art);
            foreach (var slot in workspace.GetComponentsInChildren<InventoryWorkspaceSlot>(true))
                Set(slot, "itemIcon", Icon(slot.transform, "Item icon", new(9,-7), new(48,48)));
            var root = workspace.transform.Find("Workspace layout");
            var cursor = workspace.transform.Find("Carried stack");
            Set(workspace, "cursorIcon", Icon(cursor, "Icon", new(4,-3), new(36,36)));
            var cursorText = cursor.Find("Item").GetComponent<RectTransform>(); cursorText.anchoredPosition = new(46,-3); cursorText.sizeDelta = new(170,36);
            var canvas = workspace.GetComponentInParent<Canvas>();
            var hotbar = canvas.transform.Find("HUD/Inventory hotbar");
            for (var i = 0; i < 9; i++)
            {
                var slot = hotbar.Find("Slot " + (i+1)); Icon(slot, "Item icon", new(19,-8), new(54,54));
                var label = slot.Find("Item label").GetComponent<Text>(); label.alignment = TextAnchor.UpperLeft; label.fontSize = 13;
            }
            var controls = root.Find("Backpack/Controls").GetComponent<Text>();
            controls.text = "Shift-click: quick move  /  Drag: distribute\nRight click: split or place one  /  1–9: swap hovered slot";
            controls.fontSize = 12;
            var skills = root.Find("Right extension/Skills");
            skills.Find("Skill values").gameObject.SetActive(false);
            foreach (var oldName in new[]{"Magery","Brawling","Mining","Woodcutting"})
                if(skills.Find(oldName)!=null)skills.Find(oldName).gameObject.SetActive(false);
            var scrollRoot=Child(skills,"Skill list",new(0,-60),new(350,406));
            var scrollHit=scrollRoot.GetComponent<Image>();if(scrollHit==null)scrollHit=scrollRoot.gameObject.AddComponent<Image>();scrollHit.color=Color.clear;scrollHit.raycastTarget=true;
            var viewport=Child(scrollRoot,"Viewport",Vector2.zero,new(340,406));
            if(viewport.GetComponent<RectMask2D>()==null)viewport.gameObject.AddComponent<RectMask2D>();
            var content=Child(viewport,"Content",Vector2.zero,new(340,960));
            var scroll=scrollRoot.GetComponent<ScrollRect>();if(scroll==null)scroll=scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
            var track=Icon(scrollRoot,"Scroll track",new(345,0),new(5,406));track.color=new(.05f,.08f,.10f);track.raycastTarget=true;
            var handle=Icon(track.transform,"Handle",Vector2.zero,new(5,406));handle.color=new(.54f,.62f,.63f);handle.raycastTarget=true;
            var hr=handle.rectTransform;hr.anchorMin=Vector2.zero;hr.anchorMax=Vector2.one;hr.offsetMin=hr.offsetMax=Vector2.zero;
            var scrollbar=track.GetComponent<Scrollbar>();if(scrollbar==null)scrollbar=track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect=hr;scrollbar.targetGraphic=handle;scrollbar.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=scrollbar;
            var values = new Text[10]; var bars = new Image[10];
            string[] names = {"Swordsmanship","Magery","Brawling","Archery","Mining","Woodcutting","Blacksmithy","Survivalism","Fishing","Taming"};
            string[] hints = {"Fight with swords to train.","Cast learned spells to train.","Fight bare handed to train.","Use your bow to train.","Harvest ore with your pickaxe.","Chop trees with your axe.","Craft advanced tools and armor.","Practice your wilderness skills.","Catch fish with a fishing rod.","Tame animals in the wilderness."};
            var lower=new[]{CombatIntent.LowerSwordsmanship,CombatIntent.LowerMagery,CombatIntent.LowerBrawling,CombatIntent.LowerArchery};
            for (var i = 0; i < 10; i++)
            {
                var row = Child(content, names[i], new(0,-i*96), new(340,86));
                Label(row, "Name", names[i], Vector2.zero, new(350,25), 20, new Color(.91f,.93f,.91f));
                values[i] = Label(row, "Level", "0 / 100 · Novice", new(0,-30), new(350,22), 14, new Color(.87f,.73f,.47f));
                Label(row, "Training hint", hints[i], new(0,-61), new(350,20), 13, new Color(.64f,.72f,.73f));
                var background = Child(row, "Progress track", new(0,-55), new(350,4));
                var bg = background.gameObject.GetComponent<Image>() ?? background.gameObject.AddComponent<Image>(); bg.color = new(.05f,.08f,.10f); bg.raycastTarget=false;
                bars[i] = Icon(background, "Progress", Vector2.zero, new(350,4)); bars[i].color = new(.36f,.62f,.68f);
                bars[i].sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/Rounded panel.png"); bars[i].type=Image.Type.Filled; bars[i].preserveAspect=false;
                bars[i].fillMethod=Image.FillMethod.Horizontal; bars[i].fillOrigin=0; bars[i].fillAmount=0;
                if(i<4)
                {
                    var lowerButton=Child(row,"Lower",new(270,-26),new(68,26));
                    var lowerBg=lowerButton.GetComponent<Image>();if(lowerBg==null)lowerBg=lowerButton.gameObject.AddComponent<Image>();lowerBg.color=new(.20f,.29f,.32f);
                    if(lowerButton.GetComponent<Button>()==null)lowerButton.gameObject.AddComponent<Button>();
                    Label(lowerButton,"Label","Lower",Vector2.zero,new(68,26),13,new(.91f,.93f,.91f)).alignment=TextAnchor.MiddleCenter;
                    var action=lowerButton.GetComponent<InventoryWorkspaceAction>();if(action==null)action=lowerButton.gameObject.AddComponent<InventoryWorkspaceAction>();
                    var actionData=new SerializedObject(action);actionData.FindProperty("intent").intValue=(int)lower[i];actionData.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var ws = new SerializedObject(workspace);
            var valueArray=ws.FindProperty("skillValues"); valueArray.arraySize=10;
            var barArray=ws.FindProperty("skillBars"); barArray.arraySize=10;
            for(var i=0;i<10;i++){valueArray.GetArrayElementAtIndex(i).objectReferenceValue=values[i];barArray.GetArrayElementAtIndex(i).objectReferenceValue=bars[i];}
            ws.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.ApplyPrefabInstance(workspace.gameObject, InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(workspace.gameObject.scene); EditorSceneManager.SaveScene(workspace.gameObject.scene); AssetDatabase.SaveAssets();
        }
        private static RectTransform Child(Transform parent,string name,Vector2 position,Vector2 size)
        {
            var existing=parent.Find(name); var r=existing!=null?(RectTransform)existing:new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false); r.anchorMin=r.anchorMax=r.pivot=new(0,1);r.anchoredPosition=position;r.sizeDelta=size; return r;
        }
        private static Image Icon(Transform parent,string name,Vector2 position,Vector2 size)
        {
            var r=Child(parent,name,position,size); var image=r.GetComponent<Image>(); if(image==null)image=r.gameObject.AddComponent<Image>();
            image.raycastTarget=false; image.preserveAspect=true; image.enabled=true; return image;
        }
        private static Text Label(Transform parent,string name,string text,Vector2 position,Vector2 size,int fontSize,Color color)
        {
            var r=Child(parent,name,position,size); var label=r.GetComponent<Text>();if(label==null)label=r.gameObject.AddComponent<Text>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.text=text;label.fontSize=fontSize;label.color=color;label.raycastTarget=false;return label;
        }
        private static void Set(UnityEngine.Object value,string field,UnityEngine.Object reference)
        {
            var data=new SerializedObject(value);data.FindProperty(field).objectReferenceValue=reference;data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
