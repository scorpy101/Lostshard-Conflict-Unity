using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Lostshard.UnityGame;
var catalog=AssetDatabase.LoadAssetAtPath<ModularBuildingCatalog>("Assets/Lostshard/Art/BuildingV2/Modular building catalog.asset");int checkedCount=0;
foreach(var entry in catalog.entries)
{
    if(ModularBuilding.IsDoor(entry.kind))continue;
    var module=new BuildingModule{Kind=entry.kind,Tier=entry.tier};var hulls=ModularBuilding.Hulls(module);var colliders=entry.prefab.GetComponentsInChildren<MeshCollider>();
    if(colliders.Length!=hulls.Length)throw new Exception("Collider count: "+entry.kind+" "+entry.tier);
    for(int i=0;i<hulls.Length;i++)
    {
        var actual=colliders[i].sharedMesh.vertices;
        foreach(var p in hulls[i].Vertices)if(!actual.Any(v=>(v-new Vector3(p.X,p.Y,p.Z)).sqrMagnitude<.000001f))throw new Exception("Collider vertices: "+entry.kind+" "+entry.tier+" #"+i);
    }
    checkedCount++;
}
var result=new{result="PASS",colliderVariants=checkedCount,movingDoorVariants=catalog.entries.Count(e=>ModularBuilding.IsDoor(e.kind))};System.IO.File.WriteAllText("../_codex_build/modular-building14/collider-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
