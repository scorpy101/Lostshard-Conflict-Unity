using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();
var grayObject=new GameObject("Temporary gray network client");var redObject=new GameObject("Temporary red network client");
var gray=grayObject.AddComponent<LostshardGameplay>();var red=redObject.AddComponent<LostshardGameplay>();
grayObject.transform.position=new Vector3(54,(float)WorldTerrain.Height(54,40),40);redObject.transform.position=new Vector3(57,(float)WorldTerrain.Height(57,40),40);
gray.Configure(grayObject.transform);red.Configure(redObject.transform);
gray.ReadPlayerPose=()=>{var p=PlayerPose.FromTransform(grayObject.transform,0);p.Outfit=2;return p;};
red.ReadPlayerPose=()=>{var p=PlayerPose.FromTransform(redObject.transform,0);p.Outfit=0;return p;};
try
{
 var gs=await gray.RegisterAsync(new Guid("74bb5145-3485-45cf-a6ec-fec3a1c00005"),"GrayReview");
 var rs=await red.RegisterAsync(new Guid("74bb5145-3485-45cf-a6ec-fec3a1c00010"),"RedReview");
 if(gs.Murders!=5||gs.Alignment!=Alignment.Criminal)throw new Exception("Gray-five status differs from policy");
 if(rs.Murders!=0||rs.Alignment!=Alignment.Outlaw)throw new Exception("Permanent red was lost after decay to zero");
 for(var i=0;i<10;i++){await gray.RefreshAsync();await red.RefreshAsync();await game.RefreshAsync();await Task.Delay(150);}
 var state=session.State;var grayPose=state.Players.First(p=>Mathf.Abs(p.Pose.X-54)<.1f);var redPose=state.Players.First(p=>Mathf.Abs(p.Pose.X-57)<.1f);
 if(grayPose.Pose.Outfit!=1||redPose.Pose.Outfit!=2)throw new Exception("Server trusted client-supplied color");
 var presenter=UnityEngine.Object.FindFirstObjectByType<RemoteCharacterPresenter>();
 var grayActor=presenter.transform.Find("Adventurer "+grayPose.Identity.ToString("N").Substring(0,6));var redActor=presenter.transform.Find("Adventurer "+redPose.Identity.ToString("N").Substring(0,6));
 if(grayActor.GetComponentInChildren<SkeletonCharacterVisual>().CurrentVariant!=1||redActor.GetComponentInChildren<SkeletonCharacterVisual>().CurrentVariant!=2)throw new Exception("Remote skeleton models did not follow server state");
 var grayPlate=grayActor.GetComponentInChildren<PlayerNameplate>();var redPlate=redActor.GetComponentInChildren<PlayerNameplate>();
 if(grayPlate==null||redPlate==null||grayPlate.GetComponent<TextMesh>().text!="GrayReview"||redPlate.GetComponent<TextMesh>().text!="RedReview")throw new Exception("Authoritative overhead names missing");
 if(redPlate.GetComponent<TextMesh>().color.r<.9f||grayPlate.GetComponent<TextMesh>().color.r<.6f)throw new Exception("Nameplate law colors missing");
 if(grayPlate.GetComponent<Renderer>().sharedMaterial.shader.name!="Lostshard/World Sign")throw new Exception("Nameplates are not depth tested");
 return new{result="PASS",checks="Authoritative overhead names/colors/depth material; three real connections, gray at five, permanently red at zero after decay, client color override rejected, matching remote skeleton variants",gray=gs.Murders,red=rs.Murders};
}
finally{UnityEngine.Object.Destroy(grayObject);UnityEngine.Object.Destroy(redObject);}
