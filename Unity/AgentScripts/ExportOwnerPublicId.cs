using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEditor;
using Lostshard.UnityGame;
var login=UnityEngine.Object.FindFirstObjectByType<LocalLoginView>(FindObjectsInactive.Include);
var slot=new SerializedObject(login).FindProperty("localProfileSlot").stringValue;
if(!Guid.TryParse(PlayerPrefs.GetString("lostshard.dev.identity."+slot),out var secret))throw new Exception("No saved local identity");
using(var sha=SHA256.Create())
{
 var hash=sha.ComputeHash(secret.ToByteArray());var bytes=new byte[16];Array.Copy(hash,bytes,16);
 Directory.CreateDirectory("../_codex_build/movement-sync");File.WriteAllText("../_codex_build/movement-sync/owner-public-id.txt",new Guid(bytes).ToString());
}
return "Existing local public ID exported; identity unchanged.";
