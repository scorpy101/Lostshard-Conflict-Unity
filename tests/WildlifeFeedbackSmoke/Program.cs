using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using Lostshard.Protocol;

const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
void Assert(bool ok,string why){if(!ok)throw new Exception(why);}
T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,flags)!.GetValue(o)!;
T Property<T>(object o,string name)=>(T)o.GetType().GetProperty(name,flags)!.GetValue(o)!;
void Set(object o,string name,object? value)=>o.GetType().GetField(name,flags)!.SetValue(o,value);
object? Call(object o,string name,params object?[] args)=>o.GetType().GetMethod(name,flags)!.Invoke(o,args);
var folder=Path.GetFullPath("_codex_build/wildlife-feedback17");Directory.CreateDirectory(folder);
var assembly=Assembly.Load("Lostshard.Server");var storeType=assembly.GetType("ConstructionStore",true)!;var rosterType=assembly.GetType("PresenceRoster",true)!;
long now=10_000;Func<long> clock=()=>now;
object Store(int seed,string suffix)=>Activator.CreateInstance(storeType,Path.Combine(folder,"test-"+suffix+"-"+Guid.NewGuid().ToString("N")+".json"),seed==0?default(WorldGeneration):new WorldGeneration(seed,1))!;
object Roster(object store)=>rosterType.GetConstructors(flags).Single().Invoke([store,clock,ClanRules.ClaimSeconds,null,null,null]);
var store=Store(317,"population");var roster=Roster(store);var mobs=Field<Array>(roster,"wildlife").Cast<object>().ToArray();
var old=JsonSerializer.Deserialize<Baseline[]>(File.ReadAllText(Path.Combine(folder,"baseline-population.json")))!;
Assert(mobs.Length==old.Length+56,"Expected 56 added daytime spawns, got "+(mobs.Length-old.Length));
Assert(mobs.Select(m=>Property<byte>(m,"Id")).Distinct().Count()==mobs.Length,"Duplicate wildlife IDs");
foreach(var before in old){var same=mobs.Single(m=>Property<byte>(m,"Id")==before.Id);var home=Property<Vector3>(same,"Home");Assert((int)Property<CreatureKind>(same,"Kind")==before.Kind&&Vector3.Distance(home,new(before.X,before.Y,before.Z))<.0001f,"Original spawn identity/home changed: "+before.Id);}
var added=mobs.Where(m=>Property<byte>(m,"Id")>=184).ToArray();Assert(added.All(m=>Property<byte>(m,"Id")<240&&!Property<bool>(m,"AtNight")),"New wildlife collides with companions or hides during day");
foreach(var m in added){var h=Property<Vector3>(m,"Home");Assert((bool)Call(store,"WildlifeHomeClear",h.X,h.Z)!,"Added spawn obstructed");Assert(HuntRules.IsPassive(Property<CreatureKind>(m,"Kind"))||!TownLayout.Reserved(h.X,h.Z,7),"Added hostile/town overlap");}
foreach(var (x,z) in new[]{(2.5f,-18f),(-96f,44f),(103f,44f),(2.5f,132f)})Assert(added.Where(m=>Vector2.Distance(new(Property<Vector3>(m,"Home").X,Property<Vector3>(m,"Home").Z),new(x,z))<25).Select(m=>Property<CreatureKind>(m,"Kind")).Distinct().Count()==5,"Approach "+x+","+z+" lacks a kind: "+string.Join(",",added.Where(m=>Vector2.Distance(new(Property<Vector3>(m,"Home").X,Property<Vector3>(m,"Home").Z),new(x,z))<25).Select(m=>Property<CreatureKind>(m,"Kind"))));
var specs=Enum.GetValues<CreatureKind>().Select(k=>new{kind=(int)k,name=HuntRules.Name(k),radius=HuntRules.BodyRadius(k),height=HuntRules.BodyHeight(k)}).ToArray();File.WriteAllText(Path.Combine(folder,"body-volumes.json"),JsonSerializer.Serialize(specs));
var population=mobs.GroupBy(m=>Property<CreatureKind>(m,"Kind")).Select(g=>new{kind=HuntRules.Name(g.Key),total=g.Count(),daytime=g.Count(m=>!Property<bool>(m,"AtNight"))}).ToArray();
foreach(int seed in new[]{0,12345}){var others=Field<Array>(Roster(Store(seed,"seed")),"wildlife").Cast<object>().ToArray();Assert(others.Select(m=>Property<byte>(m,"Id")).Distinct().Count()==others.Length,"ID collision on seed "+seed);Assert(others.Count(m=>Property<byte>(m,"Id")>=184)==56,"Population budget missing on seed "+seed);}

// Find an unobstructed, supported test patch rather than editing any existing world.
Vector3 arena=default;bool found=false;
foreach(int z in Enumerable.Range(0,24).Select(i=>-132+i*11))foreach(int x in Enumerable.Range(0,24).Select(i=>-132+i*11))
{
 if(TownLayout.Reserved(x,z,10))continue;var h=(float)WorldTerrain.GroundAt(x,z);
 if((bool)Call(store,"WildlifeHomeClear",(float)x,(float)z)!&&(bool)Call(store,"WildlifeHomeClear",(float)x,(float)z-2)!
  &&!(bool)Call(store,"BlocksSight",new Vector3(x,h+.55f,z-2),Vector3.UnitZ,4f,null)!
  &&Call(store,"KnockbackLanding",new PlayerPose(Guid.NewGuid(),x,h,z,0,0,0),Vector3.UnitZ,.65f)!=null){arena=new(x,h,z);found=true;break;}
 if(found)break;
}
Assert(found,"No clear combat test patch");
foreach(var m in mobs){Set(m,"Health",0);Set(m,"TransitionAt",long.MaxValue);Set(m,"Location",new Vector3(1000));}
var fighterType=rosterType.GetNestedType("Fighter",BindingFlags.NonPublic)!;
PlayerPose Pose(Guid id,Vector3 p,float pitch=0)=>new(id,p.X,p.Y,p.Z,0,0,0,pitch);
object Fighter(PlayerPose p)=>fighterType.GetConstructors(flags).Single().Invoke([p,now]);
int hits=0;
foreach(var kind in Enum.GetValues<CreatureKind>())
{
 var mob=added.First(m=>Property<CreatureKind>(m,"Kind")==kind);Set(mob,"Location",arena);Set(mob,"Health",(int)HuntRules.MaxHealth(kind));
 var p=Pose(Guid.NewGuid(),arena-Vector3.UnitZ*1.8f);var attacker=Fighter(p);var origin=CombatAim.Eye(p);var direction=Vector3.Normalize(arena+Vector3.UnitY*(HuntRules.BodyHeight(kind)*.6f)-origin);
 bool hit=(bool)Call(roster,"TryHitWildlife",attacker,origin,direction,CombatAim.HandReach,.55f,7,now)!;
 Assert(hit&&Field<int>(mob,"Health")==HuntRules.MaxHealth(kind)-7,"Damage failed for "+kind);Assert(Vector3.Distance(Field<Vector3>(mob,"Location"),arena)>.15f,"No knockback for "+kind);hits++;
 Set(mob,"Location",arena);Assert((bool)Call(roster,"TryHitWildlife",attacker,origin,direction,CombatAim.HandReach,.55f,1000,now)!,"Lethal hit failed");Assert(Field<CreatureMode>(mob,"Mode")==CreatureMode.Dropped,"Death/loot state lost");hits++;
 Set(mob,"Location",arena);Set(mob,"Health",(int)HuntRules.MaxHealth(kind));var over=arena+Vector3.UnitY*1.38f;
 Assert((bool)Call(roster,"TryHitWildlife",attacker,over,Vector3.Normalize(new Vector3(0,-1,.05f)),CombatAim.HandReach,.55f,7,now)!,"Overlapping downward hit failed");Assert(Vector3.Distance(Field<Vector3>(mob,"Location"),arena)>.15f,"Overlapping hit lacks recoil");hits++;Set(mob,"Health",0);
 Set(mob,"TransitionAt",long.MaxValue);Set(mob,"Location",new Vector3(1000));
 var sideRay=arena+new Vector3(HuntRules.BodyRadius(kind)*.8f,HuntRules.BodyHeight(kind)*.65f,-2);
 Assert(CombatAim.HitWildlife(sideRay,Vector3.UnitZ,arena,kind,.55f)<2.6f,"Rounded flank miss: "+kind);
 Assert(!float.IsFinite(CombatAim.HitWildlife(arena+new Vector3(2,3,-2),Vector3.UnitZ,arena,kind,.55f)),"Oversized hit volume: "+kind);
}
// A solid obstruction must still reject an otherwise valid accepted-hit ray.
var testMob=added.First(m=>Property<CreatureKind>(m,"Kind")==CreatureKind.Briarback);Set(testMob,"Location",arena);Set(testMob,"Health",62);
var wall=Field<Dictionary<(int,int,int),WorldBlock>>(store,"blocks");var wallZ=(int)Math.Floor((arena.Z-.9f)/WorldBlock.CellSize);var wallX=(int)Math.Floor(arena.X/WorldBlock.CellSize);var wallY=(int)Math.Floor(arena.Y/WorldBlock.CellSize);
for(int y=wallY;y<wallY+5;y++)for(int x=wallX-1;x<=wallX+1;x++)wall[(x,y,wallZ)]=new WorldBlock(x,y,wallZ,0);
var blockedPose=Pose(Guid.NewGuid(),arena-Vector3.UnitZ*1.8f);var blockedOrigin=CombatAim.Eye(blockedPose);Assert(!(bool)Call(roster,"TryHitWildlife",Fighter(blockedPose),blockedOrigin,Vector3.Normalize(arena+Vector3.UnitY*.7f-blockedOrigin),CombatAim.HandReach,.55f,7,now)!,"Hit passed through a wall");wall.Clear();Set(testMob,"Health",0);Set(testMob,"TransitionAt",long.MaxValue);

// Damage push delivery survives the victim's first stale pose, then acknowledges normal movement.
var victimId=Guid.NewGuid();var victimPose=Pose(victimId,arena);var victim=Fighter(victimPose);Field<IDictionary>(roster,"players").Add(victimId,victim);
Call(roster,"Hurt",victim,now,17,CombatNotice.CreatureAttack,true,(Vector3?)(arena-Vector3.UnitZ));
Assert(Field<float>(victim,"Health")==83&&Field<bool>(victim,"DamageKnockback"),"Victim damage/knockback missing");Assert(Field<byte>(victim,"ImpactSequence")==1,"Owner hit event missing");
var first=(PresenceUpdate)Call(roster,"Exchange",victimPose,CombatIntent.None,"")!;Assert(first.Combat.DamageKnockback&&first.Combat.Travel.Relocation.HasValue,"Push was cleared before delivery");
var landing=first.Combat.Travel.Relocation!.Value;now+=250;var acknowledged=Pose(victimId,new Vector3(landing.X+.6f,landing.Y,landing.Z));var second=(PresenceUpdate)Call(roster,"Exchange",acknowledged,CombatIntent.None,"")!;Assert(!second.Combat.DamageKnockback&&second.Combat.Travel.Relocation==null,"Normal movement sticks after knockback");
var creative=Fighter(victimPose);Set(creative,"Creative",true);Call(roster,"Hurt",creative,now,17,CombatNotice.CreatureAttack,true,(Vector3?)arena);Assert(Field<float>(creative,"Health")==100&&!Field<bool>(creative,"DamageKnockback"),"Creative immunity lost");

// The fixed wire header keeps the existing hill flags while adding own impact/push bits.
var fixture=first with{Combat=first.Combat with{ImpactSequence=31,DamageKnockback=true,Hill=first.Combat.Hill with{OnHill=true,IsClaimant=true}},Creatures=Enumerable.Range(0,24).Select(i=>new CreaturePose((byte)i,(CreatureKind)(i%5),CreatureMode.Idle,20,0,0,0,0)).ToArray()};
using var stream=new MemoryStream();stream.Write(new byte[177]);stream.Position=0;await PresenceWire.ServeAsync(stream,(_,_,_)=>fixture,CancellationToken.None);var bytes=stream.ToArray().AsSpan(177).ToArray();Assert(bytes[82]==24&&(bytes[179]&3)==3&&((bytes[179]>>2)&31)==31&&(bytes[179]&128)!=0,"Wire count/impact/legacy flags mismatch");
var report=new{result="PASS",original=old.Length,total=mobs.Length,added=added.Length,originalDaytime=old.Count(m=>!m.AtNight),daytime=mobs.Count(m=>!Property<bool>(m,"AtNight")),population,hits,bodyCapsules=true,obstruction=true,playerKnockback=true,deliveryAndAcknowledgement=true,creativeImmunity=true,wireCount=bytes[82],legacyHillFlagsPreserved=true,arena};File.WriteAllText(Path.Combine(folder,"server-results.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine(JsonSerializer.Serialize(report));
public sealed class Baseline{public int Id{get;set;}public int Kind{get;set;}public bool AtNight{get;set;}public float X{get;set;}public float Y{get;set;}public float Z{get;set;}}
