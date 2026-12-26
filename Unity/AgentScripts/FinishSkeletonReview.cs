using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var player=session.Player;var body=player.GetComponent<CharacterController>();
var target=new Vector3(21.9208f,.77f,32.3f);player.enabled=false;
while(Vector3.Distance(player.transform.position,target)>1){body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}
body.enabled=false;player.transform.position=target;body.enabled=true;await game.RefreshAsync();player.enabled=true;player.transform.rotation=Quaternion.Euler(0,180,0);
foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=true;
UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>().Close();var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=true;rig.SetUiMode(false);Camera.main.fieldOfView=60;
typeof(PlayerCameraRig).GetField("mode",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,2);typeof(PlayerCameraRig).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,0f);
rig.transform.Find("First person presentation").gameObject.SetActive(true);
return new{ready=true,variant=player.GetComponentInChildren<SkeletonCharacterVisual>().CurrentVariant,murders=session.State.Murders,position=player.transform.position.ToString()};
