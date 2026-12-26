using System.Linq;
using UnityEngine;
using UnityEditor;
using Lostshard.UnityGame;
UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>().Close();
UnityEngine.Object.FindFirstObjectByType<PlayerMotor>().enabled=false;
var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=false;
rig.transform.Find("First person presentation").gameObject.SetActive(false);
foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
var prior=GameObject.Find("Skeleton variant review");if(prior!=null)UnityEngine.Object.Destroy(prior);
var root=new GameObject("Skeleton variant review");var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab");
for(var i=0;i<3;i++)
{
 var actor=UnityEngine.Object.Instantiate(prefab,root.transform);actor.name=new[]{"Lawful blue","Criminal gray","Permanent murderer red"}[i];actor.transform.position=new Vector3(-1.2f+i*2.4f,.72f,28);actor.transform.rotation=Quaternion.Euler(0,180,0);
 actor.GetComponent<SkeletonCharacterVisual>().PresentRemote(new RemotePose{Pose=new PlayerPose{Outfit=i}});
 var plate=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Player Nameplate.prefab"),actor.transform);plate.transform.localPosition=Vector3.up*2.05f;plate.GetComponent<PlayerNameplate>().Present(new[]{"Lawful","Criminal","Murderer"}[i],(Alignment)i);
}
Camera.main.transform.position=new Vector3(1.2f,2.25f,21.5f);Camera.main.transform.LookAt(new Vector3(1.2f,1.6f,28));Camera.main.fieldOfView=49;
return root.GetComponentsInChildren<SkeletonCharacterVisual>().Select(v=>new{v.name,v.CurrentVariant}).ToArray();
