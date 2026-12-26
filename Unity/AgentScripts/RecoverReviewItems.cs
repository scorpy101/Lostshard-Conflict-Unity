using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();player.enabled=false;var body=player.GetComponent<CharacterController>();
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
async Task Travel(Vector3 target){while(Vector3.Distance(player.transform.position,target)>1){body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}body.enabled=false;player.transform.position=target;body.enabled=true;await game.RefreshAsync();}
await Travel(new Vector3(-63.5f,1.9687275f,57.95f));
var reply=await game.ActAsync(CombatIntent.RecoverGold);var inventory=await game.InventoryAsync();
var total=inventory.Slots.Sum(s=>(int)s.Count);
await Travel(new Vector3(21.9208f,3.05f,23.033f));
if(reply.Notice!=CombatNotice.PurseRecovered || total!=144)throw new Exception("Test-world death recovery did not restore conserved 144 items: "+reply.Notice+" "+total);
return new{result="PASS",checks="Existing death recovery restores all 144 review items; safely returned to welcome house",total};
