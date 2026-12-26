using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Lostshard.UnityGame;
public static class FilmFriendPreview2
{
 static GameplaySession session; static LostshardGameplay game; static PlaytestInterface ui; static PlayerMotor motor; static Camera cam; static PlayerCameraRig rig;
 static RenderTexture rt; static Texture2D pixels; static Process encoder; static string folder; static int frame; static List<object> cuts=new List<object>(); static Transform hands;
 static void View(Vector3 p,Vector3 target,float fov=52){cam.transform.position=p;cam.transform.LookAt(target);cam.fieldOfView=fov;}
 static void Hud(bool on){foreach(var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))c.enabled=on;}
 static async Task Travel(Vector3 p){motor.enabled=false;var body=motor.GetComponent<CharacterController>();while(Vector3.Distance(motor.transform.position,p)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,p,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=p;body.enabled=true;await game.RefreshAsync();}
 static void Capture(bool screen=false)
 {
  Texture2D screenshot=null;
  if(screen){screenshot=ScreenCapture.CaptureScreenshotAsTexture();Graphics.Blit(screenshot,rt);}
  else{cam.targetTexture=rt;cam.Render();cam.targetTexture=null;}
  var old=RenderTexture.active;RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply(false);RenderTexture.active=old;
  // Raw texture rows start at the bottom; ffmpeg flips them before encoding.
  var bytes=pixels.GetRawTextureData();encoder.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
  if(frame%48==0)File.WriteAllBytes(Path.Combine(folder,"sample-"+frame.ToString("D4")+".png"),pixels.EncodeToPNG());
  if(screenshot!=null)UnityEngine.Object.DestroyImmediate(screenshot);frame++;
 }
 static async Task Shot(string title,float seconds,Action<float> pose,Func<int,Task> action=null,bool screen=false)
 {
  cuts.Add(new{title,start=frame/24.0,duration=seconds});int n=(int)(seconds*24);
  for(int i=0;i<n;i++){pose(i/(float)(n-1));if(action!=null)await action(i);await Task.Delay(30);Capture(screen);}
  File.WriteAllText(Path.Combine(folder,"cuts.json"),Newtonsoft.Json.JsonConvert.SerializeObject(cuts));
 }
 static WorldBlock Encode(BuildingModule m)=>new WorldBlock{X=Mathf.RoundToInt(m.X*1000),Y=Mathf.RoundToInt(m.Y*1000),Z=Mathf.RoundToInt(m.Z*1000),Material=(int)m.Kind+((int)m.Tier<<5)+(Mathf.RoundToInt(m.Yaw/30)%12<<7)};
 public static async Task<object> Main()
 {
  folder=Path.GetFullPath("../_codex_build/friend-preview");session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();game=session.GetComponent<LostshardGameplay>();ui=session.GetComponent<PlaytestInterface>();motor=session.Player;cam=Camera.main;rig=cam.GetComponent<PlayerCameraRig>();hands=cam.transform.Find("First person presentation");
  ui.Close();motor.enabled=false;rig.enabled=false;if(hands!=null)hands.gameObject.SetActive(false);Hud(false);
  rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
  var ffmpeg=File.ReadAllText(Path.Combine(folder,"ffmpeg.txt")).Trim();
  encoder=Process.Start(new ProcessStartInfo(ffmpeg){Arguments="-y -f rawvideo -pixel_format rgb24 -video_size 1280x720 -framerate 24 -i pipe:0 -vf vflip -an -c:v libx264 -preset fast -crf 19 -pix_fmt yuv420p \""+Path.Combine(folder,"footage.mp4")+"\"",UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true});var errors=encoder.StandardError.ReadToEndAsync();
  var presenter=session.GetComponent<ModularBuildingPresenter>();
  try
  {
   await Travel(new Vector3(2.5f,.74f,44.3f));
   await Shot("ORDER",4,t=>View(Vector3.Lerp(new Vector3(82,63,-35),new Vector3(60,43,-16),t),new Vector3(2.5f,3.5f,44.3f),51));
   await Shot("A TOWN TO CALL HOME",3,t=>View(Vector3.Lerp(new Vector3(6,4,25),new Vector3(-3,4,38),t),new Vector3(1,5,54),65));
   BuildingModule foundation=null;var built=new List<BuildingModule>();
   foreach(float x in new[]{123f,129f,135f,-141f,-147f})
   {
    float z=-96,y=(float)WorldTerrain.Height(x,z)+.75f;await Travel(new Vector3(x,y,z-3.5f));
    var reply=await game.ModulesAsync(BuildAction.PlaceModule,Encode(new BuildingModule{Kind=BuildingKind.Foundation,X=x,Y=y,Z=z}));
    if(reply.Notice==BuildNotice.Changed){presenter.Apply(reply);foundation=presenter.Modules.OrderByDescending(m=>m.Id).First();built.Add(foundation);break;}File.AppendAllText(Path.Combine(folder,"building.log"),x+": "+reply.Notice+"\n");
   }
   if(foundation==null)throw new Exception("No preview construction site accepted");
   var center=new Vector3(foundation.X,foundation.Y+1.1f,foundation.Z);var walls=ModularBuilding.Attachments(foundation,BuildingKind.Wall,BuildingTier.Wood).ToArray();
   await Shot("BUILD YOUR OWN",4,t=>View(center+new Vector3(7-t*1.5f,5,-8+t),center),async i=>{
    if(i==14||i==36||i==58){var candidate=walls[(i-14)/22];await Travel(new Vector3(candidate.X,(float)WorldTerrain.Height(candidate.X,candidate.Z-3.4f)+.05f,candidate.Z-3.4f));var r=await game.ModulesAsync(BuildAction.PlaceModule,Encode(candidate));if(r.Notice==BuildNotice.Changed){presenter.Apply(r);built.Add(presenter.Modules.OrderByDescending(m=>m.Id).First());}}
   });
   presenter.Apply(await game.ModulesAsync(BuildAction.ReadModules));var home=presenter.Modules.Where(m=>m.X< -70&&m.X> -105&&m.Z< -65&&m.Z> -85).ToArray();
   var hc=home.Length>0?new Vector3(home.Average(m=>m.X),home.Min(m=>m.Y)+2,home.Average(m=>m.Z)):center;
   await Travel(new Vector3(hc.x,(float)WorldTerrain.Height(hc.x,hc.z-8)+.05f,hc.z-8));
   await Shot("MAKE IT YOURS",3,t=>View(hc+new Vector3(-11+t*4,6,-12),hc,55));
   await Travel(new Vector3(-16.4f,(float)WorldTerrain.Height(-16.4,-8)+.04f,-8));await game.RefreshAsync();
   foreach(byte kind in new byte[]{2,4})
   {
    var target=session.State.Wildlife.Where(w=>w.Kind==kind&&w.Health>0).OrderBy(w=>Vector3.Distance(w.Position,motor.transform.position)).FirstOrDefault();
    if(target.Health==0)target=session.State.Wildlife.First(w=>w.Health>0&&w.Kind!=0);
    byte id=target.Id;var p=target.Position;await Travel(p+new Vector3(0,0,-4));
    await Shot("A LIVING WILDERNESS",2,t=>{var w=session.State.Wildlife.FirstOrDefault(v=>v.Id==id);var q=w.Health>0?w.Position:p;var cp=q+new Vector3(2.6f-t,1.8f,-3.7f);cp.y=Mathf.Max(cp.y,(float)WorldTerrain.Height(cp.x,cp.z)+1.0f);View(cp,q+Vector3.up*.45f,45);});
   }
   await Travel(new Vector3(1.2f,.72f,28));
   var root=new GameObject("Preview skeleton cast");var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab");var actors=new List<SkeletonCharacterVisual>();
   for(int i=0;i<3;i++){var actor=UnityEngine.Object.Instantiate(prefab,root.transform);actor.transform.position=new Vector3(-1.2f+i*2.4f,.72f,28);actor.transform.rotation=Quaternion.Euler(0,180,0);var v=actor.GetComponent<SkeletonCharacterVisual>();v.PresentRemote(new RemotePose{Pose=new PlayerPose{Outfit=i}});actors.Add(v);}
   await Shot("BLUE. GRAY. RED.",4,t=>{View(new Vector3(1.2f+t*.4f,2.0f,20.6f),new Vector3(1.2f,1.65f,28),47);},async i=>{if(i==35)foreach(var a in actors)a.Swing();await Task.CompletedTask;});UnityEngine.Object.DestroyImmediate(root);
   await Travel(new Vector3(-16.4f,(float)WorldTerrain.Height(-16.4,-8)+.04f,-8));await game.RefreshAsync();
   var enemy=session.State.Wildlife.Where(w=>w.Kind==0&&w.Health>0).OrderBy(w=>Vector3.Distance(w.Position,motor.transform.position)).First();byte enemyId=enemy.Id;session.SetHeldItem(EquipmentLook.Empty);if(hands!=null)hands.gameObject.SetActive(true);
   var flags=BindingFlags.NonPublic|BindingFlags.Instance;int hits=0;rig.enabled=true;rig.SetUiMode(false);Cursor.lockState=CursorLockMode.Locked;
   await Shot("FIGHT TO SURVIVE",6,t=>{},async i=>{
    var e=session.State.Wildlife.FirstOrDefault(w=>w.Id==enemyId);if(e.Health==0)return;
    var p=e.Position-Vector3.forward*1.4f;p.y=(float)WorldTerrain.Height(p.x,p.z)+.04f;
    if(i%12==0)await Travel(p);
    var d=e.Position+Vector3.up*.65f-(motor.transform.position+Vector3.up*1.38f);motor.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);
    View(motor.transform.position+Vector3.up*1.38f,e.Position+Vector3.up*.65f,68);
    typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg);
    if(i%22==10){motor.GetComponentInChildren<SkeletonCharacterVisual>().Swing();var result=await game.ActAsync(CombatIntent.Punch);if(result.Wildlife.First(w=>w.Id==enemyId).Health<e.Health)hits++;}
   });
   await Shot("STEEL, BONE & MAGIC",2,t=>{},async i=>{if(i==8)await game.ActAsync(CombatIntent.Firebolt);});
   rig.enabled=false;if(hands!=null)hands.gameObject.SetActive(false);await Travel(new Vector3(2.5f,.74f,44.3f));View(new Vector3(4,4,30),new Vector3(0,4,50),60);Hud(true);
   await game.ActAsync(CombatIntent.Operator,"/give Adventurer planks 32");await game.ActAsync(CombatIntent.Operator,"/give Adventurer stoneblocks 32");
   ui.Open(1);await Task.Delay(250);await Shot("GATHER. CRAFT. PROGRESS.",1.5f,t=>{},null,true);ui.Open(5);await Task.Delay(200);await Shot("GATHER. CRAFT. PROGRESS.",1.5f,t=>{},null,true);ui.Close();Hud(false);
   await Shot("LOSTSHARD",3,t=>View(Vector3.Lerp(new Vector3(48,33,-1),new Vector3(62,44,-16),t),new Vector3(2.5f,4,44.3f),53));
   File.WriteAllText(Path.Combine(folder,"capture-results.json"),Newtonsoft.Json.JsonConvert.SerializeObject(new{frames=frame,seconds=frame/24.0,acceptedCombatHits=hits,placedModules=built.Count,actualGameplay=true},Newtonsoft.Json.Formatting.Indented));
  }
  finally{cam.targetTexture=null;encoder.StandardInput.Close();encoder.WaitForExit(15000);File.WriteAllText(Path.Combine(folder,"encode.log"),await errors);UnityEngine.Object.DestroyImmediate(pixels);rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
  return new{frames=frame,seconds=frame/24.0,exit=encoder.ExitCode};
 }
}

