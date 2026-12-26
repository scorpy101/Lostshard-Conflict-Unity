using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
var login=UnityEngine.Object.FindFirstObjectByType<LocalLoginView>();
var data=new UnityEditor.SerializedObject(login);data.FindProperty("localProfileSlot").stringValue="UIReview";data.ApplyModifiedPropertiesWithoutUndo();
((InputField)data.FindProperty("characterName").objectReferenceValue).text="UIReview";
((InputField)data.FindProperty("serverAddress").objectReferenceValue).text="127.0.0.1";
((InputField)data.FindProperty("serverPort").objectReferenceValue).text="26491";
login.ShowMultiplayer();login.Connect();
var until=DateTime.UtcNow.AddSeconds(12);while(login.Connecting&&DateTime.UtcNow<until)await Task.Delay(80);
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();if(!session.Connected)throw new Exception("Review connect failed: "+login.LastError);
var frame=Time.frameCount;await Task.Delay(150);if(Time.frameCount<=frame)throw new Exception("Player loop not advancing");
return new{connected=true,framesAdvanced=Time.frameCount-frame,name=session.GetComponent<LostshardGameplay>().RegisteredName};

