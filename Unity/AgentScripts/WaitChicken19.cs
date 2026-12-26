using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Lostshard.UnityGame;
var folder="../_codex_build/viewmodel19";var report=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(folder+"/live-results.json"));byte id=(byte)(int)report["chickenId"];var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var until=DateTime.UtcNow.AddSeconds(20);bool alive=false;while(DateTime.UtcNow<until){await game.RefreshAsync();alive=session.State.Wildlife.Any(w=>w.Id==id&&w.Kind==3&&w.Health==14&&w.Mode!=5);if(alive)break;await Task.Delay(500);}var result=new{id,respawned=alive};if(alive)File.WriteAllText(folder+"/respawn-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result));return result;
