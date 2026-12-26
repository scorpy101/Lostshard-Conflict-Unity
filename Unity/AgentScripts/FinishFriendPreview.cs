using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using UnityEditor;
var folder=Path.GetFullPath("../_codex_build/friend-preview");
var proc=AppDomain.CurrentDomain.GetData("friend-preview.server") as Process;if(proc!=null&&!proc.HasExited){proc.StandardInput.Close();if(!proc.WaitForExit(3000))proc.Kill();}
var prefs=Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.Dictionary<string,string>>(File.ReadAllText(Path.Combine(folder,"prefs-before.json")));foreach(var kv in prefs){if(kv.Value==null)PlayerPrefs.DeleteKey(kv.Key);else PlayerPrefs.SetString(kv.Key,kv.Value);}PlayerPrefs.DeleteKey("lostshard.dev.identity.FriendPreview");PlayerPrefs.DeleteKey("lostshard.menu.name.FriendPreview");PlayerPrefs.Save();
var assembly=typeof(Editor).Assembly;var sizesType=assembly.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);var sizes=singleton.GetProperty("instance").GetValue(null);var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new object[]{0});var count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);var type=assembly.GetType("UnityEditor.GameView");var view=EditorWindow.GetWindow(type);
for(int i=0;i<count;i++){var size=group.GetType().GetMethod("GetGameViewSize").Invoke(group,new object[]{i});int w=(int)size.GetType().GetProperty("width").GetValue(size),h=(int)size.GetType().GetProperty("height").GetValue(size);if(w==1600&&h==900){type.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(view,i);break;}}
return new{ownedHostStopped=true,preferencesRestored=true,playing=EditorApplication.isPlaying};
