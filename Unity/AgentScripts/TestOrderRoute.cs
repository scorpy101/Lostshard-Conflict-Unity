using System;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();player.enabled=false;
var body=player.GetComponent<CharacterController>();
var gameplay=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
void Place(Vector3 position){body.enabled=false;player.transform.position=position;body.enabled=true;Physics.SyncTransforms();}
async Task Travel(Vector3 destination)
{
    while(Vector3.Distance(player.transform.position,destination)>1)
    {Place(Vector3.MoveTowards(player.transform.position,destination,1));await gameplay.RefreshAsync();}
    Place(destination);await gameplay.RefreshAsync();
}
const float sx=21.9208f,sz=21.153f,front=25.653f;
Place(new Vector3(sx,3.05f,sz+1.88f));await gameplay.RefreshAsync();
await Travel(new Vector3(sx,.78f,front+5.9f));
for(var i=0;i<190;i++){body.Move(new Vector3(0,-.05f,-.04f));if(i%15==0)await gameplay.RefreshAsync();}
var stairs=player.transform.position;
if(stairs.z>front-.5f || Math.Abs(stairs.y-3.05f)>.25f)throw new Exception("Spawn stairs did not reach upper reception: "+stairs);
await Travel(new Vector3(-19.3f,.78f,38.9675f));
for(var i=0;i<150;i++){body.Move(new Vector3(-.04f,-.05f,0));if(i%15==0)await gameplay.RefreshAsync();}
var bank=player.transform.position;
if(bank.x>-25 || Math.Abs(bank.y-1.14f)>.25f)throw new Exception("Bank approach blocked: "+bank);
var deposit=await gameplay.ActAsync(CombatIntent.DepositGold);
if(deposit.Notice!=CombatNotice.Deposited)throw new Exception("Bank deposit did not use authored counter: "+deposit.Notice);
var withdraw=await gameplay.ActAsync(CombatIntent.WithdrawGold);
if(withdraw.Notice!=CombatNotice.Withdrew)throw new Exception("Bank withdrawal failed: "+withdraw.Notice);
await Travel(new Vector3(-20,.78f,59.25f));
for(var i=0;i<160;i++){body.Move(new Vector3(0,-.05f,.04f));if(i%15==0)await gameplay.RefreshAsync();}
var magic=player.transform.position;
if(magic.z<64 || Math.Abs(magic.y-2.52f)>.25f)throw new Exception("Magic-shop entrance blocked: "+magic);
await Travel(new Vector3(.75f,.75f,17.05f));
if(TownServicePoint.Near(player.transform.position+Vector3.up*1.38f)?.InventoryPage!=1)throw new Exception("Workbench interaction point missing");
return new {result="PASS",checks="CharacterController walk up welcome stairs, through bank approach, deposit/withdraw at actual counter, walk into magic shop, workbench interaction",stairs=stairs.ToString(),bank=bank.ToString(),magic=magic.ToString()};
