using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();player.enabled=false;
var body=player.GetComponent<CharacterController>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();
var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=true;
void Place(Vector3 p){body.enabled=false;player.transform.position=p;body.enabled=true;Physics.SyncTransforms();}
async Task Travel(Vector3 p){while(Vector3.Distance(player.transform.position,p)>1){Place(Vector3.MoveTowards(player.transform.position,p,1));await game.RefreshAsync();}Place(p);await game.RefreshAsync();}
async Task Until(Func<bool> condition,string error){var end=DateTime.UtcNow.AddSeconds(7);while(!condition()){if(DateTime.UtcNow>end)throw new Exception(error);await Task.Delay(35);}}

await Travel(new Vector3(44.8f,(float)WorldTerrain.Height(44.8f,-16.3f)+.04f,-16.3f));
await game.RefreshAsync();
var hare=session.State.Wildlife.First(x=>x.Id==6&&x.Health>0);
await Travel(hare.Position+new Vector3(0,0,-3.0f));
await game.RefreshAsync();hare=session.State.Wildlife.First(x=>x.Id==hare.Id);
var destination=hare.Position+new Vector3(0,0,-2.25f);destination.y=(float)WorldTerrain.Height(destination.x,destination.z)+.04f;
await Travel(destination);
await game.RefreshAsync();hare=session.State.Wildlife.First(x=>x.Id==hare.Id);
var eye=player.transform.position+Vector3.up*1.41f;var target=hare.Position+Vector3.up*.3f;var direction=target-eye;
player.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,0);
typeof(PlayerCameraRig).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,-Mathf.Atan2(direction.y,new Vector2(direction.x,direction.z).magnitude)*Mathf.Rad2Deg);
var centerDistance=direction.magnitude;
if(centerDistance-.48f<=1.78f||centerDistance-.48f>=2.6f)throw new Exception("Probe is outside intended extended-only range: "+centerDistance);
await game.RefreshAsync();
var before=hare.Health;var reply=await game.ActAsync(CombatIntent.Punch);
var after=reply.Wildlife.First(x=>x.Id==hare.Id).Health;
if(after>=before)throw new Exception("Longer punch did not damage hare: "+reply.Notice+" distance "+centerDistance);
return new{result="PASS",checks="Server-authorized punch damages a hare beyond the original 1.78m reach",centerDistance,before,after,notice=reply.Notice.ToString()};
