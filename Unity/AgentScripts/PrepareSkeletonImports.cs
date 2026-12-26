using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
var paths=AssetDatabase.FindAssets("t:Model",new[]{"Assets/Skeleton_Variants"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("animated")).ToArray();
foreach(var path in paths)
{
 var importer=(ModelImporter)AssetImporter.GetAtPath(path);
 importer.animationType=ModelImporterAnimationType.Human;
 importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
 importer.importAnimation=true;importer.importCameras=false;importer.importLights=false;
 var clips=importer.defaultClipAnimations;
 foreach(var clip in clips){clip.loopTime=!clip.name.Contains("Jump");clip.loopPose=clip.loopTime;clip.lockRootRotation=true;clip.lockRootPositionXZ=true;clip.lockRootHeightY=true;clip.keepOriginalOrientation=true;clip.keepOriginalPositionXZ=true;clip.keepOriginalPositionY=true;}
 importer.clipAnimations=clips;
 importer.SaveAndReimport();
}
return paths.Select(path=>new{path,avatars=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().Select(a=>new{a.isHuman,a.isValid}).ToArray(),clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).Select(c=>new{c.name,c.humanMotion}).ToArray()}).ToArray();
