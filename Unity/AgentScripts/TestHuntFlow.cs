using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();player.enabled=false;
var body=player.GetComponent<CharacterController>();
var gameplay=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
async Task Travel(Vector3 destination)
{
    while(Vector3.Distance(player.transform.position,destination)>1)
    {body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,destination,1);body.enabled=true;await gameplay.RefreshAsync();}
    body.enabled=false;player.transform.position=destination;body.enabled=true;await gameplay.RefreshAsync();
}
await Travel(new Vector3(-25.3f,1.18f,38.9675f));
if(session.State.CarriedGold>0)await gameplay.ActAsync(CombatIntent.DepositGold);
await Travel(new Vector3(-10.9232f,.75f,66.2657f));
if(session.State.ContractStage!=2)
{
var contract=await gameplay.ActAsync(CombatIntent.AcceptBriarbackContract);
if(contract.ContractStage!=1)throw new Exception("Could not accept contract at Chuck's counter: "+contract.Notice);
var bought=await gameplay.ActAsync(CombatIntent.BuyTownSword);
var pack=await gameplay.InventoryAsync();
var index=Array.FindIndex(pack.Slots,s=>s.Item==InventoryItem.StoneSword && s.Count==1);
if(index<0)throw new Exception("Sword purchase failed: "+bought.Notice);
await gameplay.InventoryAsync(InventoryAction.SwapHotbar1,index);
var end=DateTime.UtcNow.AddSeconds(8);
while(ui.Inventory.Slots[27].Item!=InventoryItem.StoneSword)
{if(DateTime.UtcNow>end)throw new Exception("Purchased sword did not appear in hotbar");await Task.Delay(50);}
ui.Select(0);
await Travel(new Vector3(-16.4f,(float)WorldTerrain.Height(-16.4,-10)+.04f,-10));
var target=session.State.Wildlife.FirstOrDefault(c=>c.Kind==0 && c.Mode!=5 && c.Mode!=6 && c.Health>0);
if(target.Health==0)throw new Exception("No live Briarback available for contract check");
var id=target.Id;
for(var attack=0;attack<8;attack++)
{
    target=session.State.Wildlife.First(c=>c.Id==id);
    if(target.Mode==5 || target.Health==0)break;
    await Travel(new Vector3(target.Position.x+1.6f,(float)WorldTerrain.Height(target.Position.x+1.6f,target.Position.z)+.04f,target.Position.z));
    player.transform.rotation=Quaternion.Euler(0,-90,0);
    var rig=Camera.main.GetComponent<PlayerCameraRig>();
    var pitch=Mathf.Atan2(player.transform.position.y+1.38f-(target.Position.y+.65f),1.6f)*Mathf.Rad2Deg;
    typeof(PlayerCameraRig).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(rig,pitch);
    ui.UseSelected(false);await Task.Delay(650);
}
target=session.State.Wildlife.First(c=>c.Id==id);
if(target.Mode!=5 && target.Health>0)throw new Exception("Equipped sword did not defeat Briarback through primary use");
await Travel(new Vector3(target.Position.x,(float)WorldTerrain.Height(target.Position.x,target.Position.z-1f)+.04f,target.Position.z-1f));
var loot=await gameplay.ActAsync(CombatIntent.LootCreature);
if(loot.ContractStage!=2)throw new Exception("Creature loot/contract progression failed: "+loot.Notice);
}
var earnedGold=session.State.CarriedGold;
await Travel(new Vector3(-10.9232f,.75f,66.2657f));
var turnIn=await gameplay.ActAsync(CombatIntent.TurnInBriarbackContract);
if(turnIn.ContractStage!=0 || turnIn.CarriedGold<=earnedGold)throw new Exception("Contract turn-in failed: "+turnIn.Notice);
await Travel(new Vector3(-25.3f,1.18f,38.9675f));
var bank=await gameplay.ActAsync(CombatIntent.DepositGold);
if(bank.Notice!=CombatNotice.Deposited || bank.CarriedGold!=0 || bank.BankGold<turnIn.CarriedGold)throw new Exception("Hunt earnings were not banked");
return new {result="PASS",checks="accept hunt at authored equipment counter, buy/equip sword, primary-use attacks defeat creature, loot advances contract, turn in for reward, bank earnings",bankGold=bank.BankGold,swordLevel=bank.Swordsmanship*5};
