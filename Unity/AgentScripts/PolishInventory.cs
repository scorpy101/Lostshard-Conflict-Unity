using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using Lostshard.UnityGame;
var w = UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
var layout = w.transform.Find("Workspace layout");
var feedback = layout.Find("Action feedback");
if (feedback == null)
{
    var go = new GameObject("Action feedback", typeof(RectTransform), typeof(Text), typeof(Shadow));
    go.transform.SetParent(layout, false);
    var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
    r.anchoredPosition = new Vector2(0, -610); r.sizeDelta = new Vector2(1220, 32);
    var t = go.GetComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    t.fontSize = 18; t.color = new Color(.87f, .73f, .47f); t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
    go.GetComponent<Shadow>().effectColor = Color.black;
    feedback = go.transform;
}
var data = new SerializedObject(w); data.FindProperty("feedback").objectReferenceValue = feedback.GetComponent<Text>(); data.ApplyModifiedPropertiesWithoutUndo();
var recipes = layout.Find("Right extension/Crafting/Recipes/Viewport/Content");
string[] requirements = { "1 timber → 4 planks", "1 stone → 2 blocks", "2 planks → 4 sticks", "2 sticks + 3 planks", "2 sticks + 3 stone", "2 sticks + 3 planks", "2 sticks + 3 stone", "1 stick + 2 copper", "6 planks → 3 doors", "8 planks", "2 planks + 3 stone", "Raw meat / near campfire" };
for (var i = 0; i < requirements.Length; i++) recipes.GetChild(i).Find("Requirements").GetComponent<Text>().text = requirements[i];
foreach (var scroll in w.GetComponentsInChildren<ScrollRect>(true))
{
    if (scroll.verticalScrollbar != null) continue;
    var track = new GameObject("Scroll track", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
    track.transform.SetParent(scroll.transform, false);
    var r = track.GetComponent<RectTransform>(); r.anchorMin = new Vector2(1, 0); r.anchorMax = Vector2.one; r.pivot = new Vector2(1, .5f); r.sizeDelta = new Vector2(5, 0); r.anchoredPosition = Vector2.zero;
    var bg = track.GetComponent<Image>(); bg.color = new Color(.06f,.09f,.10f);
    var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)); handle.transform.SetParent(track.transform, false);
    var hr = handle.GetComponent<RectTransform>(); hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one; hr.offsetMin = hr.offsetMax = Vector2.zero;
    handle.GetComponent<Image>().color = new Color(.54f,.62f,.63f);
    var bar = track.GetComponent<Scrollbar>(); bar.handleRect = hr; bar.targetGraphic = handle.GetComponent<Image>(); bar.direction = Scrollbar.Direction.BottomToTop;
    scroll.verticalScrollbar = bar;
}
PrefabUtility.ApplyPrefabInstance(w.gameObject, InteractionMode.AutomatedAction);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(w.gameObject.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(w.gameObject.scene);
return "Updated feedback, recipe details and scrollbars in the saved prefab and scene.";
