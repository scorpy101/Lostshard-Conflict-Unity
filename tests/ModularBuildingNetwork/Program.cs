using Lostshard.Protocol;
using System.Text.Json;

var folder=Path.GetFullPath("_codex_build/modular-building14");
Directory.CreateDirectory(folder);
var idPath=Path.Combine(folder,"observer-id.txt");
var identity=File.Exists(idPath)?Guid.Parse(File.ReadAllText(idPath)):Guid.NewGuid();
File.WriteAllText(idPath,identity.ToString());
var snapshot=await ConstructionWire.RequestAsync(BuildAction.ReadModules);
var modules=ModularBuilding.Decode(snapshot.Blocks!);
if(modules.Length<30)throw new Exception("House modules not visible on second connection");
var pose=new PlayerPose(identity,-97,(float)WorldTerrain.Height(-97,-82),-82,0,0,0,Gear:EquipmentLook.BuildingPlan);
var update=await PresenceWire.ExchangeAsync(pose,CombatIntent.RegisterName,"BuildObserver14");
if(update.Combat.Notice!=CombatNotice.NameRegistered)throw new Exception("Observer registration failed: "+update.Combat.Notice);
if(update.Players.Length<1)throw new Exception("Primary Unity client not present");
var denial=await ConstructionWire.RequestAsync(BuildAction.UpgradeModule,new WorldBlock(modules[0].Id,0,0,0),identity:identity);
if(denial.Notice!=BuildNotice.Protected)throw new Exception("Observer modified another player's building: "+denial.Notice);
var cached=await ConstructionWire.RequestAsync(BuildAction.ReadModules,knownRevision:snapshot.Revision);
if(cached.Blocks!=null)throw new Exception("Unchanged revision not cached");
var result=new {result="PASS",modules=modules.Length,secondConnectionSeesHouse=true,primaryVisible=true,foreignUpgradeDenied=true,revisionCached=true,observer=PlayerIdentity.PublicId(identity)};
File.WriteAllText(Path.Combine(folder,"network-results.json"),JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine(JsonSerializer.Serialize(result));
if(args.Contains("--concurrent"))
{
    string signal=Path.Combine(folder,"network-place.flag");var until=DateTime.UtcNow.AddSeconds(20);
    while(!File.Exists(signal)&&DateTime.UtcNow<until){await PresenceWire.ExchangeAsync(pose);await Task.Delay(100);}
    if(!File.Exists(signal))throw new Exception("Placement signal not received");File.Delete(signal);
    var before=await InventoryWire.ExchangeAsync(identity);int planks=before.Slots.Where(s=>s.Item==InventoryItem.Planks).Sum(s=>s.Count);bool accepted=false;
    foreach(var offset in new[]{(-3,0),(0,-3),(3,0),(0,3),(-3,-3),(3,-3),(-3,3),(3,3)})
    {
        await PresenceWire.ExchangeAsync(pose);var m=new BuildingModule{Kind=BuildingKind.Foundation,X=pose.X+offset.Item1,Z=pose.Z+offset.Item2};
        float ground=float.MaxValue;foreach(var h in ModularBuilding.Hulls(m))foreach(var p in h.Transform(m).Vertices)ground=Math.Min(ground,(float)WorldTerrain.Height(p.X,p.Z));m.Y=ground+.75f;
        var request=new WorldBlock((int)Math.Round(m.X*1000),(int)Math.Round(m.Y*1000),(int)Math.Round(m.Z*1000),0);
        var replies=await Task.WhenAll(ConstructionWire.RequestAsync(BuildAction.PlaceModule,request,identity:identity),ConstructionWire.RequestAsync(BuildAction.PlaceModule,request,identity:identity));
        if(replies.All(r=>r.Notice!=BuildNotice.Changed))continue;
        if(replies.Count(r=>r.Notice==BuildNotice.Changed)!=1)throw new Exception("Concurrent duplicate was accepted twice");
        var after=await InventoryWire.ExchangeAsync(identity);if(planks-after.Slots.Where(s=>s.Item==InventoryItem.Planks).Sum(s=>s.Count)!=12)throw new Exception("Concurrent debit was not exactly once");accepted=true;break;
    }
    if(!accepted)throw new Exception("No legal concurrent placement site");
    var report=new{result="PASS",concurrentIdenticalPlacement=true,acceptedExactlyOnce=true,debitedExactlyOnce=true};File.WriteAllText(Path.Combine(folder,"concurrency-results.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine(JsonSerializer.Serialize(report));
}
// A bounded second client stays alive briefly so the Editor can inspect remote equipment.
for(int i=0;i<100;i++){await PresenceWire.ExchangeAsync(pose);await Task.Delay(250);}
