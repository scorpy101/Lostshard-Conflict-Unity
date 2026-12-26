using UnityEditor;
using UnityEngine;
using System.Linq;
const string leafPath="Assets/Lostshard/Art/Resources/Bush leaf.asset";
var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(leafPath);mesh.SetTriangles(new[]{0,1,4,1,2,4,2,3,4,3,0,4,0,5,1,1,5,2,2,5,3,3,5,0},0);mesh.RecalculateNormals();EditorUtility.SetDirty(mesh);
foreach(var entry in new[]{("Berry foliage",new Color(.23f,.43f,.15f)),("Berry leaf tips",new Color(.35f,.58f,.22f))}){var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lostshard/Art/Resources/"+entry.Item1+".mat");m.SetColor("_BaseColor",entry.Item2);EditorUtility.SetDirty(m);}
var bush=PrefabUtility.LoadPrefabContents("Assets/Lostshard/Art/Resources/Berry bush.prefab");
try{int index=0;foreach(var leaf in bush.GetComponentsInChildren<MeshFilter>().Where(f=>AssetDatabase.GetAssetPath(f.sharedMesh)==leafPath))leaf.transform.localScale=Vector3.one*(.35f+(index++%10)%3*.04f);PrefabUtility.SaveAsPrefabAsset(bush,"Assets/Lostshard/Art/Resources/Berry bush.prefab");}finally{PrefabUtility.UnloadPrefabContents(bush);}
var paperRoot=PrefabUtility.LoadPrefabContents("Assets/Lostshard/Art/Construction/Building plan.prefab");
try
{
 var paper=paperRoot.transform.Find("Blueprint paper");paper.localPosition=new Vector3(0,.25f,0);paper.localScale=new Vector3(.34f,.4f,.012f);
 int index=0;foreach(Transform line in paper){line.localPosition=new Vector3(-.36f+index++*.24f,0,-.6f);line.localScale=new Vector3(.012f,.84f,.1f);}
 PrefabUtility.SaveAsPrefabAsset(paperRoot,"Assets/Lostshard/Art/Construction/Building plan.prefab");
}
finally{PrefabUtility.UnloadPrefabContents(paperRoot);}
AssetDatabase.SaveAssets();return "Saved corrected leaf normals/foliage and upright native-hand blueprint";
