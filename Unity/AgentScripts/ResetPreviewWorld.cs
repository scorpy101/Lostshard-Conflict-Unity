using System;
using System.IO;
using System.Diagnostics;
using UnityEngine;
var folder=Path.GetFullPath("../_codex_build/friend-preview");
var proc=AppDomain.CurrentDomain.GetData("friend-preview.server") as Process;if(proc!=null&&!proc.HasExited){proc.StandardInput.Close();proc.WaitForExit(3000);}
var prefs=Newtonsoft.Json.JsonConvert.DeserializeObject<System.Collections.Generic.Dictionary<string,string>>(File.ReadAllText(Path.Combine(folder,"prefs-before.json")));foreach(var kv in prefs){if(kv.Value==null)PlayerPrefs.DeleteKey(kv.Key);else PlayerPrefs.SetString(kv.Key,kv.Value);}PlayerPrefs.Save();
File.Copy(Path.GetFullPath("../_codex_build/wildlife-feedback17/review-world.json"),Path.Combine(folder,"world.json"),true);
return true;
