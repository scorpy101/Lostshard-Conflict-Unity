using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Lostshard.UnityGame;
public static class RockFieldSetup17
{
    const string Art="Assets/Lostshard/Art/MiningRocks";
    static readonly int[] Kinds={3,4,5,8,6,1};
    static readonly string[] Names={"Stone","Copper","Iron","Coal","Clay","LooseStone"};
    static GameObject[] variants;
    static Bounds Bounds(GameObject root){var rs=root.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    public static object Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
        if(GameObject.Find("Mineable rock field")!=null)throw new Exception("Already installed; edit saved variants and layout intentionally");
        Directory.CreateDirectory(Art);AssetDatabase.Refresh();variants=new GameObject[18];
        var colors=new[]{new Color(.76f,.77f,.75f),new Color(.86f,.45f,.22f),new Color(.35f,.39f,.43f),new Color(.12f,.13f,.15f),new Color(.69f,.46f,.32f),new Color(.76f,.77f,.75f)};
        for(int kind=0;kind<Kinds.Length;kind++)
        {
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=Names[kind]+" rock",color=colors[kind]};
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FantasyEnvironments/Environments/Textures/Stone.png"));mat.SetFloat("_Smoothness",kind==2?.18f:.05f);mat.SetFloat("_Metallic",kind==2?.18f:0);
            AssetDatabase.CreateAsset(mat,Art+"/"+mat.name+".mat");
            for(int shape=0;shape<3;shape++)
            {
                var root=new GameObject(Names[kind]+" Stone"+(shape+1));
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FantasyEnvironments/Environments/Prefabs/Stone"+(shape+1)+".prefab");
                var model=(GameObject)PrefabUtility.InstantiatePrefab(source);model.transform.SetParent(root.transform,false);
                foreach(var c in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
                foreach(var r in model.GetComponentsInChildren<Renderer>(true))r.sharedMaterials=r.sharedMaterials.Select(_=>mat).ToArray();
                var b=Bounds(root);float width=kind==5?.75f:1.8f;model.transform.localScale*=width/Mathf.Max(b.size.x,b.size.z);b=Bounds(root);model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);b=Bounds(root);
                var collider=root.AddComponent<BoxCollider>();collider.center=b.center;collider.size=b.size;
                variants[kind*3+shape]=PrefabUtility.SaveAsPrefabAsset(root,Art+"/"+root.name+".prefab");UnityEngine.Object.DestroyImmediate(root);
            }
        }
        var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var world=UnityEngine.Object.FindFirstObjectByType<ChunkWorld>();var worldData=new SerializedObject(world);var profile=(EnvironmentProfile)worldData.FindProperty("environment").objectReferenceValue;int seed=worldData.FindProperty("seed").intValue;
        var deposits=new List<RockDeposit>();
        RockDeposit Add(int id,int kind,Vector3 p,float yaw,float scale,bool authored)
        {
            int palette=Array.IndexOf(Kinds,kind);int variant=palette*3+(id%3);var box=variants[variant].GetComponent<BoxCollider>();var b=new Bounds(box.center,box.size);
            var d=new RockDeposit{Index=id,Kind=kind,Variant=variant,Authored=authored,X=p.x,Y=p.y,Z=p.z,Yaw=yaw,Scale=scale,MinX=b.min.x,MinY=b.min.y,MinZ=b.min.z,MaxX=b.max.x,MaxY=b.max.y,MaxZ=b.max.z};deposits.Add(d);return d;
        }
        void Replace(ResourceNodeView node,RockDeposit d)
        {
            var so=new SerializedObject(node);var visual=(GameObject)so.FindProperty("visual").objectReferenceValue;
            foreach(Transform child in visual.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
            foreach(var r in visual.GetComponents<Renderer>())UnityEngine.Object.DestroyImmediate(r);foreach(var c in visual.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(c);var mf=visual.GetComponent<MeshFilter>();if(mf!=null)UnityEngine.Object.DestroyImmediate(mf);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(variants[d.Variant]);model.transform.SetParent(visual.transform,false);model.transform.localRotation=Quaternion.Euler(0,d.Yaw,0);model.transform.localScale=Vector3.one*d.Scale;
            visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;visual.transform.localScale=Vector3.one;
            node.Configure(game,d.Index,RockFieldPresenter.KindName(d.Kind),visual);
        }
        foreach(var node in UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None))
        {
            int palette=Array.IndexOf(Names,node.DisplayName);if(palette<0)continue;
            var p=node.transform.position;var d=Add(node.ResourceIndex,Kinds[palette],p,(node.ResourceIndex*137)%360,1,true);Replace(node,d);
        }
        int next=32;
        foreach(var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m=>m.name.StartsWith("Magic shop rock")).OrderBy(m=>m.name).ToArray())
        {
            var root=filter.gameObject;var oldBounds=filter.GetComponent<Renderer>().bounds;var p=new Vector3(oldBounds.center.x,oldBounds.min.y,oldBounds.center.z);float size=Mathf.Clamp(Mathf.Max(oldBounds.size.x,oldBounds.size.z)/1.8f,.75f,1.5f);
            // Keep the authored source and service layout; replace only these free-standing boulder visuals/collision.
            foreach(var c in root.GetComponents<Collider>())c.enabled=false;filter.GetComponent<Renderer>().enabled=false;
            var holder=new GameObject("Mineable shop stone "+next);holder.transform.SetParent(root.transform.parent,true);holder.transform.position=p;
            var visual=new GameObject("Resource visual");visual.transform.SetParent(holder.transform,false);var node=holder.AddComponent<ResourceNodeView>();node.Configure(game,next,"Stone",visual);
            Replace(node,Add(next++,3,p,0,size,true));
        }
        bool Clear(float x,float z)=>!OrderArea.Contains(x,z)&&Math.Abs(z-WorldTerrain.River(x))>=5&&Vector2.Distance(new Vector2(x,z),new Vector2(25.5f,-38.1f))>=25&&Math.Abs(x-3.5f)>=3;
        int Kind(int id){int v=(id*37)%100;return v<62?3:v<76?4:v<86?5:v<95?8:6;}
        bool Spaced(Vector3 p)=>!deposits.Any(d=>new Vector2(d.X-p.x,d.Z-p.z).sqrMagnitude<6.25f)&&!UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None).Any(n=>new Vector2(n.transform.position.x-p.x,n.transform.position.z-p.z).sqrMagnitude<6.25f);
        for(int cx=-6;cx<6;cx++)for(int cz=-6;cz<6;cz++)
        {
            var random=new System.Random(unchecked(seed*73856093^cx*19349663^cz*83492791));
            for(int i=0;i<profile.coverPerChunk+profile.rocksPerChunk;i++)
            {
                float x=cx*24+(float)random.NextDouble()*24,z=cz*24+(float)random.NextDouble()*24;if(!Clear(x,z))continue;
                bool chaos=EnvironmentProfile.InChaos(x,z),tropical=EnvironmentProfile.InTropics(x,z),cover=i<profile.coverPerChunk;if(cover&&chaos)continue;
                var choices=cover?(tropical?profile.tropicalCover:profile.groundCover):(chaos?profile.chaosRocks:tropical?profile.tropicalRocks:profile.rocks);
                var prefab=EnvironmentProfile.Pick(choices,random.Next());if(prefab==null)continue;float yaw=(float)random.NextDouble()*360;
                var p=new Vector3(x,(float)WorldTerrain.Height(x,z),z);if(!cover&&Spaced(p))Add(next++,Kind(next),p,yaw,.85f+(next%7)*.06f,false);
            }
            var prop=ChunkWorld.PropPosition(new Vector2Int(cx,cz),seed);
            if(Clear(prop.x,prop.z)&&!(prop.z>18&&prop.z<108)&&Spaced(prop))Add(next++,Kind(next),prop,(next*137)%360,.9f,false);
        }
        if(next>=RockField.Capacity)throw new Exception("Rock capacity");
        // Branch pickups remain branch pickups, not brown spheres masquerading as ore.
        foreach(var node in UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None).Where(n=>n.DisplayName=="Branches"))
        {
            var visual=(GameObject)new SerializedObject(node).FindProperty("visual").objectReferenceValue;
            foreach(Transform c in visual.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(c.gameObject);
            for(int i=0;i<3;i++){var stick=GameObject.CreatePrimitive(PrimitiveType.Cylinder);stick.name="Fallen branch";stick.transform.SetParent(visual.transform,false);stick.transform.localPosition=new Vector3((i-1)*.15f,.12f,0);stick.transform.localRotation=Quaternion.Euler(87,i*28,0);stick.transform.localScale=new Vector3(.07f,.55f,.07f);stick.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lostshard/Art/Order/Materials/Resource Branches.mat");}
        }
        var field=new GameObject("Mineable rock field");field.transform.SetParent(world.transform.parent,false);var presenter=field.AddComponent<RockFieldPresenter>();
        var target=(Transform)worldData.FindProperty("player").objectReferenceValue;presenter.Configure(variants,target,game);
        // Retain the profile's art references for editing; runtime scenery scatter now creates cover only.
        var output=Path.GetFullPath("../protocol/Assets/rock-field.bin");using(var w=new BinaryWriter(File.Create(output))){w.Write(0x314B4352);w.Write(deposits.Count);foreach(var d in deposits.OrderBy(d=>d.Index)){w.Write(d.Index);w.Write(d.Kind);w.Write(d.Variant);w.Write(d.Authored);foreach(float v in new[]{d.X,d.Y,d.Z,d.Yaw,d.Scale,d.MinX,d.MinY,d.MinZ,d.MaxX,d.MaxY,d.MaxZ})w.Write(v);}}
        File.Copy(output,"Assets/Lostshard/Resources/RockField.bytes",true);
        Lostshard.UnityGame.Editor.OrderFeelSetup.ExportDecorCollision(GameObject.Find("Order - authored"));
        EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveScene(world.gameObject.scene);AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        var report=new{variants=variants.Length,rocks=deposits.Count,extraNodes=next-32,authored=deposits.Count(d=>d.Authored),byKind=deposits.GroupBy(d=>RockFieldPresenter.KindName(d.Kind)).ToDictionary(g=>g.Key,g=>g.Count())};File.WriteAllText("../_codex_build/rocks17/layout-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
    }
}
