using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
var login=UnityEngine.Object.FindFirstObjectByType<LocalLoginView>();var so=new UnityEditor.SerializedObject(login);so.FindProperty("localProfileSlot").stringValue="MenuReview13";so.ApplyModifiedPropertiesWithoutUndo();((InputField)so.FindProperty("characterName").objectReferenceValue).text="MenuReview13";((InputField)so.FindProperty("serverAddress").objectReferenceValue).text="127.0.0.1";((InputField)so.FindProperty("serverPort").objectReferenceValue).text="26490";login.ShowMultiplayer();ScreenCapture.CaptureScreenshot("../_codex_build/mob-integration13/multiplayer.png");await Task.Delay(100);var button=(Button)so.FindProperty("connectButton").objectReferenceValue;if(button.onClick.GetPersistentEventCount()!=1)throw new Exception("Join button not saved/wired");button.onClick.Invoke();var until=DateTime.UtcNow.AddSeconds(12);while(login.Connecting&&DateTime.UtcNow<until)await Task.Delay(80);var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();if(!session.Connected)throw new Exception("Multiplayer join failed: "+login.LastError);var result=new{result="PASS",savedButton=true,connected=true,name=session.GetComponent<LostshardGameplay>().RegisteredName};File.WriteAllText("../_codex_build/mob-integration13/menu-multiplayer-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
