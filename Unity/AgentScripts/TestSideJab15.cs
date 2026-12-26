using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
void Assert(bool yes,string why){if(!yes)throw new Exception(why);}
var frame=Time.frameCount;await Task.Delay(150);Assert(Time.frameCount>frame,"Play Mode frames stalled");
var login=UnityEngine.Object.FindFirstObjectByType<LocalLoginView>();var data=new SerializedObject(login);data.FindProperty("localProfileSlot").stringValue="SideJabReview15";data.ApplyModifiedPropertiesWithoutUndo();((InputField)data.FindProperty("characterName").objectReferenceValue).text="SideJabReview15";((InputField)data.FindProperty("serverAddress").objectReferenceValue).text="127.0.0.1";((InputField)data.FindProperty("serverPort").objectReferenceValue).text="26490";var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();if(!session.Connected)login.Connect();
var until=DateTime.UtcNow.AddSeconds(12);while(login.Connecting&&DateTime.UtcNow<until)await Task.Delay(80);Assert(session.Connected,"Review login failed: "+login.LastError);
UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>().Close();var camera=Camera.main;var rig=camera.GetComponent<PlayerCameraRig>();typeof(PlayerCameraRig).GetField("mode",flags).SetValue(rig,0);rig.SetUiMode(false);rig.enabled=false;Cursor.lockState=CursorLockMode.Locked;
var visual=session.Player.GetComponentInChildren<SkeletonCharacterVisual>();var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();session.SetHeldItem(EquipmentLook.Empty);session.Player.enabled=false;visual.enabled=false;
var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",flags).GetValue(hands);var extension=(AnimationCurve)typeof(FirstPersonHands).GetField("jabExtension",flags).GetValue(hands);var chamber=(Vector3)typeof(FirstPersonHands).GetField("jabChamber",flags).GetValue(hands);var contact=(Vector3)typeof(FirstPersonHands).GetField("jabContact",flags).GetValue(hands);var direction=(contact-chamber).normalized;var update=typeof(FirstPersonHands).GetMethod("LateUpdate",flags);
float pathError=0,jointError=0,directionError=0,maxStep=0,maxWristStep=0,maxEdge=0;int samples=0,coreSamples=0,contactSamples=0,jumpSamples=0;object worstStep=null;var skinResults=new System.Collections.Generic.List<object>();
try
{
 foreach(int variant in new[]{0,1,2})
 {
  visual.SetVariant(variant);var a=visual.ActiveAnimator;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.speed=1;
  foreach(float speed in new[]{0f,4f,6f})foreach(float pitch in new[]{-65f,0f,65f})foreach(float yaw in new[]{0f,90f})
  {
   session.Player.transform.rotation=Quaternion.Euler(0,yaw,0);camera.transform.rotation=Quaternion.Euler(pitch,yaw,0);Cursor.lockState=CursorLockMode.Locked;
   typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-10);a.SetBool("Grounded",true);a.SetFloat("Speed",speed);a.SetFloat("GaitRate",1);a.SetFloat("Backward",0);a.Play("Locomotion",0,.5f);a.SetLayerWeight(1,0);int idlePosture=a.GetLayerIndex("Punch posture");a.SetLayerWeight(idlePosture,0);a.Update(.00001f);update.Invoke(hands,null);
   Vector3 lastPoint=Vector3.zero;Quaternion lastRotation=Quaternion.identity;
   for(int f=1;f<50;f++)
   {
    float phase=f/50f;session.Player.transform.rotation=Quaternion.Euler(0,yaw,0);camera.transform.rotation=Quaternion.Euler(pitch,yaw,0);Cursor.lockState=CursorLockMode.Locked;
    typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-10);visual.Swing();typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-.48f*phase);
    a.SetBool("Grounded",true);a.SetFloat("Speed",speed);a.SetFloat("GaitRate",1);a.SetFloat("Backward",0);a.Play("Locomotion",0,.5f);a.Play("Punch",1,phase);a.SetLayerWeight(1,visual.PunchWeight);int posture=a.GetLayerIndex("Punch posture");a.Play("Running upper body",posture,phase);a.SetLayerWeight(posture,visual.PunchWeight);a.Update(.00001f);
    var worldWrist=a.GetBoneTransform(HumanBodyBones.RightHand);var worldPosition=worldWrist.position;var worldRotation=worldWrist.rotation;
    update.Invoke(hands,null);var pose=poses[variant];Assert(pose.root.activeInHierarchy&&pose.rightKnuckle!=null&&pose.jabBoneIndices.Length>0,"View jab is not active/bound");
    Assert(Vector3.Distance(worldWrist.position,worldPosition)<.00001f&&Quaternion.Angle(worldWrist.rotation,worldRotation)<.01f,"View changed actual body rig");
    var point=camera.transform.InverseTransformPoint(pose.rightKnuckle.position);var wristRotation=Quaternion.Inverse(camera.transform.rotation)*pose.rightHand.rotation;
    if(f>1){if(Vector3.Distance(point,lastPoint)>maxStep){maxStep=Vector3.Distance(point,lastPoint);worstStep=new{variant,speed,pitch,yaw,phase,point=point.ToString(),lastPoint=lastPoint.ToString()};}maxWristStep=Mathf.Max(maxWristStep,Quaternion.Angle(wristRotation,lastRotation));}lastPoint=point;lastRotation=wristRotation;samples++;
    if(visual.PunchWeight>.9999f)
    {
     coreSamples++;var expected=Vector3.Lerp(chamber,contact,extension.Evaluate(visual.ActionPhase));pathError=Mathf.Max(pathError,Vector3.Distance(point,expected));
     Assert(Vector3.Distance(point,expected)<.001f,"Side-to-center stroke misses path");
     var axis=camera.transform.InverseTransformDirection((pose.rightKnuckle.position-pose.rightHand.position).normalized);directionError=Mathf.Max(directionError,Vector3.Angle(axis,direction));Assert(Vector3.Dot(axis,direction)>.999f,"Fist flops away from stroke direction");
     for(int j=0;j<pose.jabBoneIndices.Length;j++)jointError=Mathf.Max(jointError,Quaternion.Angle(pose.bones[pose.jabBoneIndices[j]].localRotation,pose.jabLocalRotations[j]));
     if(phase>=.34f&&phase<=.42f){var viewport=camera.WorldToViewportPoint(pose.rightKnuckle.position);Assert(Mathf.Abs(viewport.x-.5f)<.001f&&Mathf.Abs(viewport.y-.5f)<.001f,"Full extension misses crosshair");contactSamples++;}
    }
    if(f==20&&speed==0&&pitch==0&&yaw==0)
    {
     int proximal=0,offscreen=0,vertices=0;float localEdge=0;
     foreach(var skin in pose.root.GetComponentsInChildren<SkinnedMeshRenderer>())
     {
      var mesh=new Mesh();skin.BakeMesh(mesh,true);var points=mesh.vertices.Select(p=>skin.transform.TransformPoint(p)).ToArray();vertices+=points.Length;var tri=mesh.triangles;
      foreach(var p in points)Assert(!float.IsNaN(p.x)&&!float.IsInfinity(p.x)&&!float.IsNaN(p.y)&&!float.IsInfinity(p.y)&&!float.IsNaN(p.z)&&!float.IsInfinity(p.z),"Invalid jab skin");
      for(int k=0;k<tri.Length;k+=3)for(int edge=0;edge<3;edge++)localEdge=Mathf.Max(localEdge,Vector3.Distance(points[tri[k+edge]],points[tri[k+(edge+1)%3]]));
      int lower=Array.IndexOf(skin.bones,pose.rightForearm),wrist=Array.IndexOf(skin.bones,pose.rightHand);
      if(lower>=0&&wrist>=0)
      {
       var bind=skin.sharedMesh.bindposes;var elbow=bind[lower].inverse.MultiplyPoint3x4(Vector3.zero);var nativeWrist=bind[wrist].inverse.MultiplyPoint3x4(Vector3.zero);var nativeDirection=(nativeWrist-elbow).normalized;var length=Vector3.Distance(elbow,nativeWrist);var nativePoints=skin.sharedMesh.vertices;var weights=skin.sharedMesh.boneWeights;
       for(int k=0;k<nativePoints.Length;k++){var w=weights[k];float weight=(w.boneIndex0==lower?w.weight0:0)+(w.boneIndex1==lower?w.weight1:0)+(w.boneIndex2==lower?w.weight2:0)+(w.boneIndex3==lower?w.weight3:0);if(weight<.5f||Vector3.Dot(nativePoints[k]-elbow,nativeDirection)>length*.2f)continue;proximal++;var view=camera.WorldToViewportPoint(points[k]);if(view.z<camera.nearClipPlane||view.x<0||view.x>1||view.y<0||view.y>1)offscreen++;}
      }
      UnityEngine.Object.DestroyImmediate(mesh);
     }
     Assert(localEdge<.65f,"View mesh stretched excessively");maxEdge=Mathf.Max(maxEdge,localEdge);skinResults.Add(new{variant,vertices,maxEdge=localEdge,proximal,offscreen});
    }
   }
  }
  foreach(float pitch in new[]{-65f,0f,65f})foreach(float phase in new[]{.27f,.44f,.63f})
  {
   camera.transform.rotation=Quaternion.Euler(pitch,35,0);Cursor.lockState=CursorLockMode.Locked;typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-10);a.SetBool("Grounded",false);a.SetFloat("JumpPhase",phase);a.Play("Jump",0,phase);a.Update(.00001f);typeof(SkeletonCharacterVisual).GetField("airborne",flags).SetValue(visual,true);typeof(FirstPersonHands).GetField("jumpCenterWeight",flags).SetValue(hands,1f);update.Invoke(hands,null);var p=poses[variant];var mid=camera.transform.InverseTransformPoint((p.leftHand.position+p.rightHand.position)*.5f);Assert(Mathf.Abs(mid.x)<.001f,"Jump midpoint no longer centered");jumpSamples++;
  }
  typeof(SkeletonCharacterVisual).GetField("airborne",flags).SetValue(visual,false);typeof(FirstPersonHands).GetField("jumpCenterWeight",flags).SetValue(hands,0f);
 }
 Assert(jointError<.05f,"Wrist/fingers change angle during stroke");Assert(maxStep<.15f,"Jab snaps: "+maxStep+" "+Newtonsoft.Json.JsonConvert.SerializeObject(worstStep));
 var result=new{result="PASS",samples,coreSamples,contactSamples,jumpSamples,pathError,jointError,directionError,maxStep,maxWristStep,maxEdge,chamber=chamber.ToString(),contact=contact.ToString(),skinResults};System.IO.Directory.CreateDirectory("../_codex_build/side-jab15");System.IO.File.WriteAllText("../_codex_build/side-jab15/live-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{session.SetHeldItem(EquipmentLook.Empty);visual.SetVariant(0);visual.enabled=true;session.Player.enabled=true;rig.enabled=true;}
