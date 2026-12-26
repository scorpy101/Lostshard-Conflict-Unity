using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
var login=UnityEngine.Object.FindFirstObjectByType<LocalLoginView>();var so=new SerializedObject(login);var root=((GameObject)so.FindProperty("loginPanel").objectReferenceValue).transform;
foreach(var button in root.GetComponentsInChildren<Button>(true)){var text=button.transform.Find("Label")?.GetComponent<Text>();if(text!=null){var size=((RectTransform)button.transform).sizeDelta;((RectTransform)text.transform).sizeDelta=size-new Vector2(24,8);text.fontSize=size.x<250?18:22;text.verticalOverflow=VerticalWrapMode.Overflow;EditorUtility.SetDirty(text);}}
var motif=new GameObject("Home motif - editable",typeof(RectTransform));motif.transform.SetParent(root,false);((RectTransform)motif.transform).sizeDelta=new Vector2(1600,900);motif.transform.SetAsFirstSibling();foreach(var name in new[]{"Order glow","Chaos inset","Order heading","Chaos heading","World tagline"})root.Find(name).SetParent(motif.transform,false);so.FindProperty("worldMotif").objectReferenceValue=motif;
((InputField)so.FindProperty("characterName").objectReferenceValue).characterLimit=16;
foreach(var prop in new[]{"singlePage","multiPage"}){var go=(GameObject)so.FindProperty(prop).objectReferenceValue;go.GetComponent<Image>().color=new Color(.055f,.085f,.105f,1);}
var dropdown=(Dropdown)so.FindProperty("worldList").objectReferenceValue;dropdown.GetComponent<Image>().color=new Color(.10f,.15f,.17f);dropdown.captionText.color=new Color(.88f,.90f,.87f);var marker=new GameObject("Dropdown marker",typeof(RectTransform),typeof(Text));marker.transform.SetParent(dropdown.transform,false);var mr=(RectTransform)marker.transform;mr.anchorMin=mr.anchorMax=mr.pivot=Vector2.one*.5f;mr.anchoredPosition=new Vector2(300,0);mr.sizeDelta=new Vector2(36,40);var mt=marker.GetComponent<Text>();mt.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");mt.text="v";mt.fontSize=18;mt.color=Color.white;mt.alignment=TextAnchor.MiddleCenter;mt.raycastTarget=false;
foreach(var t in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(t.text.Contains("Briarback")){t.text=t.text.Replace("Briarback","goblin");EditorUtility.SetDirty(t);}
so.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();return "Fixed saved cover labels, name limit and page readability";
