using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
var login=UnityEngine.Object.FindFirstObjectByType<LocalLoginView>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;typeof(LocalLoginView).GetField("localProfileSlot",flags).SetValue(login,"MenuReview13");typeof(LocalLoginView).GetField("worldStorageFolder",flags).SetValue(login,"MenuReview13Worlds");var name=(InputField)typeof(LocalLoginView).GetField("characterName",flags).GetValue(login);name.text="DifferentName13";login.ShowSingleplayer();if(login.WorldCount<1)throw new Exception("Saved world not listed");login.PlaySelectedWorld();var until=DateTime.UtcNow.AddSeconds(18);var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();while(login.Connecting&&DateTime.UtcNow<until)await Task.Delay(80);if(!session.Connected)throw new Exception("Reopen failed: "+login.LastError);if(name.text!="MenuReview13"||session.GetComponent<LostshardGameplay>().RegisteredName!="MenuReview13")throw new Exception("Existing server name was not recovered");var result=new{result="PASS",reopened=true,serverNameRecovered=name.text,remembered=PlayerPrefs.GetString("lostshard.menu.name.MenuReview13")};File.WriteAllText("../_codex_build/mob-integration13/menu-reopen-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
