using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    public static class ResourceNodeSetup
    {
        [Serializable]private sealed class Layout{public Node[] nodes;}
        [Serializable]private sealed class Node{public int index;public string kind;public float x,y,z;}
        [MenuItem("Lostshard/Order/Install wilderness resource nodes")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            if(GameObject.Find("Editable wilderness resources")!=null)throw new InvalidOperationException("Resource nodes already exist; edit them in the scene.");
            var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Path.GetFullPath("../ArtSource/Order/resource-nodes.json")));
            var root=new GameObject("Editable wilderness resources");
            var gameplay=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
            foreach(var node in layout.nodes)
            {
                if(node.kind=="Timber" || node.index>=14&&node.index<=20 || node.index==31)continue;
                var go=new GameObject(node.kind+" node "+node.index);go.transform.SetParent(root.transform);go.transform.position=new(node.x,node.y,node.z);
                var visual=new GameObject("Resource visual");visual.transform.SetParent(go.transform,false);
                var color=node.kind switch{"Copper"=>new Color(.65f,.32f,.13f),"Iron"=>new Color(.44f,.51f,.55f),"Coal"=>new Color(.09f,.10f,.12f),"Clay"=>new Color(.48f,.25f,.16f),"Berries"=>new Color(.18f,.38f,.12f),"Branches"=>new Color(.32f,.19f,.08f),_=>new Color(.46f,.49f,.45f)};
                var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=color};material.SetFloat("_Smoothness",.22f);
                var path="Assets/Lostshard/Art/Order/Materials/Resource "+node.kind+".mat";
                var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing==null)AssetDatabase.CreateAsset(material,path);else{UnityEngine.Object.DestroyImmediate(material);material=existing;}
                var rock=GameObject.CreatePrimitive(PrimitiveType.Sphere);rock.name=node.kind;rock.transform.SetParent(visual.transform,false);
                rock.transform.localPosition=new(0,.48f,0);rock.transform.localScale=node.kind=="Branches"?new(.22f,.3f,1.35f):node.kind=="LooseStone"?new(.65f,.48f,.6f):new(1.35f,.96f,1.1f);
                rock.GetComponent<Renderer>().sharedMaterial=material;
                if(node.kind=="Berries")for(var i=0;i<5;i++)
                {
                    var berry=GameObject.CreatePrimitive(PrimitiveType.Sphere);berry.transform.SetParent(visual.transform,false);berry.transform.localPosition=new(Mathf.Cos(i*1.25f)*.43f,.75f,Mathf.Sin(i*1.25f)*.4f);berry.transform.localScale=Vector3.one*.18f;
                    berry.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lostshard/Art/Order/Materials/Terracotta.mat");UnityEngine.Object.DestroyImmediate(berry.GetComponent<Collider>());
                }
                var view=go.AddComponent<ResourceNodeView>();var data=new SerializedObject(view);data.FindProperty("gameplay").objectReferenceValue=gameplay;data.FindProperty("resourceIndex").intValue=node.index;
                data.FindProperty("displayName").stringValue=node.kind;data.FindProperty("visual").objectReferenceValue=visual;data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);AssetDatabase.SaveAssets();
        }
    }
}
