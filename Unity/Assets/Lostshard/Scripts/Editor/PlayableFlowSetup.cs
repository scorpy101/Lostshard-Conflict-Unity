using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Lostshard.UnityGame.Editor
{
    public static class PlayableFlowSetup
    {
        [MenuItem("Lostshard/Order/Connect services and playable flow")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            var town=GameObject.Find("Order - authored");
            var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>(FindObjectsInactive.Include);
            player.transform.position=new Vector3(21.9208f,3.05f,23.033f);player.transform.rotation=Quaternion.identity;
            var existing=town.transform.Find("Service interaction points");
            var root=existing!=null?existing:new GameObject("Service interaction points").transform;
            root.SetParent(town.transform,false);
            var names=new[]{"Bank","David - reagents","Harry - reagents","Chuck - equipment and contracts","Stewie - meals","Workbench","Magic shop"};
            var positions=new[]{new Vector3(-25.2f,1.14f,38.9675f),new Vector3(-17,.72f,59.49f),new Vector3(9.7624f,.72f,64.176f),
                new Vector3(-10.9232f,.72f,66.2657f),new Vector3(22.1452f,.72f,62.9492f),new Vector3(.75f,.72f,17.05f),new Vector3(-20,2.52f,63.5f)};
            for(var i=0;i<names.Length;i++)
            {
                var point=root.Find(names[i]);if(point==null){point=new GameObject(names[i]).transform;point.SetParent(root,false);}point.position=positions[i];
                var service=point.GetComponent<TownServicePoint>();if(service==null)service=point.gameObject.AddComponent<TownServicePoint>();
                var data=new SerializedObject(service);data.FindProperty("displayName").stringValue=names[i];data.FindProperty("inventoryPage").intValue=i==5?1:4;data.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.ApplyPrefabInstance(town,InteractionMode.AutomatedAction);
            ApplySigns(town);
            var workspace=UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
            var layout=workspace.transform.Find("Workspace layout");
            var servicePage=layout.Find("Right extension/Services");
            var ws=new SerializedObject(workspace);ws.FindProperty("servicesSummary").objectReferenceValue=servicePage.Find("Description").GetComponent<Text>();ws.ApplyModifiedPropertiesWithoutUndo();
            var services=servicePage.Find("Service list/Viewport/Content");
            string[] titles={"Rune dust · 5 gold","Ember · 5 gold","Coal · 5 gold","Mend petal · 5 gold","Feather · 10 gold","Stone sword · 5 gold","Iron armor · 40 gold","Stew · 4 gold"};
            var intents=new[]{CombatIntent.BuyRuneDust,CombatIntent.BuyEmber,CombatIntent.BuyCoal,CombatIntent.BuyPetal,CombatIntent.BuyFeather,CombatIntent.BuyTownSword,CombatIntent.BuyTownArmor,CombatIntent.BuyStew};
            for(var i=0;i<intents.Length;i++)ActionRow(services,titles[i],new(0,-(11+i)*58),new(342,48),intents[i]);
            ((RectTransform)services).sizeDelta=new(350,19*58);
            var recipes=layout.Find("Right extension/Crafting/Recipes/Viewport/Content");
            string[] recipeNames={"Wooden sword · 1 stick + 2 planks","Stone sword · 1 stick + 2 stone","Bow · 3 sticks + 2 planks","Arrows · stick + stone + feather","Fishing rod · 2 sticks + 1 plank","Iron armor · 4 iron + 2 planks","Cook fish · near campfire"};
            var recipeIntents=new[]{CombatIntent.CraftWoodenSword,CombatIntent.CraftStoneSword,CombatIntent.CraftBow,CombatIntent.CraftArrows,CombatIntent.CraftFishingRod,CombatIntent.CraftBrigandine,CombatIntent.CookFish};
            for(var i=0;i<recipeIntents.Length;i++)ActionRow(recipes,recipeNames[i],new(0,-(12+i)*76),new(342,68),recipeIntents[i]);
            ((RectTransform)recipes).sizeDelta=new(350,19*76);
            PrefabUtility.ApplyPrefabInstance(workspace.gameObject,InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(town.scene);EditorSceneManager.SaveScene(town.scene);
        }
        private static void ApplySigns(GameObject town)
        {
            var signs=town.transform.Find("Editable signs");if(signs==null){signs=new GameObject("Editable signs").transform;signs.SetParent(town.transform,false);}
            string[] names={"Bank sign","Welcome sign","Arcanist sign","David sign","Harry sign","Chuck sign","Stewie sign"};
            string[] words={"BANK","WELCOME","ARCANIST","David","Harry","Chuck","Stewie"};
            var positions=new[]{new Vector3(-21.9156f,4.44f,38.9675f),new Vector3(21.9208f,5.52f,25.873f),new Vector3(-20,3.37f,63.35f),
                new Vector3(-17,2.37f,59.1f),new Vector3(9.7624f,2.37f,63.786f),new Vector3(-10.9232f,2.37f,65.8757f),new Vector3(22.1452f,2.37f,62.5592f)};
            foreach(var mesh in town.transform.Find("Editable architecture").GetComponentsInChildren<MeshRenderer>(true))
                if(Array.IndexOf(names,mesh.name)>=0)mesh.enabled=false;
            for(var i=0;i<names.Length;i++)
            {
                var label=signs.Find(names[i]);if(label==null){label=new GameObject(names[i],typeof(TextMesh)).transform;label.SetParent(signs,false);}
                label.position=positions[i];label.rotation=Quaternion.Euler(0,i==0?-90:i==1?180:0,0);
                var text=label.GetComponent<TextMesh>();text.text=words[i];text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize=64;text.characterSize=i==0?.08f:i<3?.06f:.045f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
                text.color=new(.80f,.58f,.22f);label.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
            }
            for(var i=0;i<4;i++)
            {
                var sx=i<2?-1:1;var sz=i%2==0?-1:1;var name="Order gate "+i;
                var label=signs.Find(name);if(label==null){label=new GameObject(name,typeof(TextMesh)).transform;label.SetParent(signs,false);}
                var outward=new Vector3(sx,0,sz).normalized;
                label.position=new Vector3(2.5f+sx*36.8f,6.0f,44.3f+sz*36.8f)+outward*.16f;
                label.rotation=Quaternion.LookRotation(-outward,Vector3.up);
                var text=label.GetComponent<TextMesh>();text.text="ORDER";text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=64;text.characterSize=.10f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=new(.18f,.44f,.81f);
                label.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
            }
            PrefabUtility.ApplyPrefabInstance(town,InteractionMode.AutomatedAction);
        }
        private static void ActionRow(Transform parent,string name,Vector2 position,Vector2 size,CombatIntent intent)
        {
            var t=parent.Find(name);var go=t!=null?t.gameObject:new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new(0,1);r.anchoredPosition=position;r.sizeDelta=size;
            var image=go.GetComponent<Image>();image.color=new(.16f,.24f,.27f);image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Lostshard/UI/Inventory/Rounded panel.png");image.type=Image.Type.Sliced;
            var button=go.GetComponent<Button>();button.targetGraphic=image;var nav=button.navigation;nav.mode=Navigation.Mode.None;button.navigation=nav;
            var label=go.transform.Find("Label");if(label==null){label=new GameObject("Label",typeof(RectTransform),typeof(Text)).transform;label.SetParent(go.transform,false);}
            var lr=(RectTransform)label;lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new(12,4);lr.offsetMax=new(-12,-4);
            var text=label.GetComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=15;text.color=new(.91f,.93f,.91f);text.text=name;text.alignment=TextAnchor.MiddleLeft;text.raycastTarget=false;
            var action=go.GetComponent<InventoryWorkspaceAction>();if(action==null)action=go.AddComponent<InventoryWorkspaceAction>();
            var data=new SerializedObject(action);data.FindProperty("intent").intValue=(int)intent;data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
