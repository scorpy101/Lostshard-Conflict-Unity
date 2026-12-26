using System;
using System.Reflection;
using UnityEditor;
var assembly = typeof(Editor).Assembly;
var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
var sizes = singleton.GetProperty("instance").GetValue(null);
var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });
var sizeType = assembly.GetType("UnityEditor.GameViewSize");
var kind = assembly.GetType("UnityEditor.GameViewSizeType");
var size = Activator.CreateInstance(sizeType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
    new object[] { Enum.Parse(kind, "FixedResolution"), 1600, 900, "Lostshard UI review" }, null);
group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
var count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
var viewType = assembly.GetType("UnityEditor.GameView");
var view = EditorWindow.GetWindow(viewType);
viewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, count - 1);
view.Repaint();
return UnityEditor.Handles.GetMainGameViewSize();
