using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Lostshard.UnityGame;
using Object=UnityEngine.Object;

// Original procedural art. Run Benchmark before Library; reruns only touch this kit.
public static class ModularBuildingArt
{
    public const string Root="Assets/Lostshard/Art/BuildingV2";
    static Material[] library;
    static readonly Dictionary<Material,List<Mesh>> batches=new Dictionary<Material,List<Mesh>>();
    static Vector3 V(BuildPoint p)=>new Vector3(p.X,p.Y,p.Z);
    static void Folder(string path){Directory.CreateDirectory(path);}
    static float Hash(int x,int y,int seed){unchecked{uint h=(uint)(x*374761393+y*668265263+seed*144269);h=(h^(h>>13))*1274126177;return (h^(h>>16))%10000/10000f;}}
    static float Smooth(float x)=>x*x*(3-2*x);
    static float Noise(float x,float y,int seed)
    {
        int a=Mathf.FloorToInt(x),b=Mathf.FloorToInt(y);float u=Smooth(x-a),v=Smooth(y-b);
        return Mathf.Lerp(Mathf.Lerp(Hash(a,b,seed),Hash(a+1,b,seed),u),Mathf.Lerp(Hash(a,b+1,seed),Hash(a+1,b+1,seed),u),v);
    }
    static Material TextureMaterial(string name,int style,Color dark,Color light,float metallic=0)
    {
        const int n=256;var tex=new Texture2D(n,n,TextureFormat.RGB24,true);var normal=new Texture2D(n,n,TextureFormat.RGB24,true);var colors=new Color[n*n];var heights=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=x/(float)n,v=y/(float)n;float h=Noise(u*16,v*16,style)*.12f;
            if(style<=3)
            {
                float grain=Mathf.Sin(u*82+Mathf.Sin(v*6.283f)*1.8f+Noise(u*6,v*3,7)*3);h+=.48f+grain*.12f+Noise(u*30,v*4,1)*.18f;
                if(style==2){float row=v*4,shift=(Mathf.FloorToInt(row)%2)*.5f;float seam=Mathf.Min(Mathf.Repeat(u*4+shift,1),Mathf.Repeat(row,1));if(seam<.04f)h*=.45f;}
                if(style==3){float r=new Vector2((u-.5f)*1.1f,v-.5f).magnitude;h=.5f+Mathf.Sin(r*130+Noise(u*8,v*8,0)*3)*.14f;}
            }
            else if(style<=6)
            {
                int rows=style==4?4:3;float row=v*rows;float a=Mathf.Repeat(u*3+(Mathf.FloorToInt(row)%2)*.5f,1),b=Mathf.Repeat(row,1);float edge=Mathf.Min(Mathf.Min(a,1-a),Mathf.Min(b,1-b));h+=.38f+Hash(Mathf.FloorToInt(u*3+(Mathf.FloorToInt(row)%2)*.5f),Mathf.FloorToInt(row),3)*.24f;h*=Mathf.Lerp(.35f,1,Mathf.SmoothStep(0,.07f,edge));
            }
            else
            {
                h+=.38f+Noise(u*5,v*5,11)*.22f;float seam=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));if(style==8)h*=Mathf.Lerp(.4f,1,Mathf.SmoothStep(0,.025f,seam));
                if(style==8)foreach(var p in new[]{new Vector2(.07f,.07f),new Vector2(.93f,.07f),new Vector2(.07f,.93f),new Vector2(.93f,.93f)}){float r=Vector2.Distance(new Vector2(u,v),p);if(r<.022f)h=.82f;if(r>=.022f&&r<.029f)h=.20f;}
            }
            heights[y*n+x]=h;colors[y*n+x]=Color.Lerp(dark,light,Mathf.Clamp01(h));
        }
        var normals=new Color[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){float dx=(heights[y*n+(x+1)%n]-heights[y*n+(x+n-1)%n])*.8f,dy=(heights[((y+1)%n)*n+x]-heights[((y+n-1)%n)*n+x])*.8f;var v=new Vector3(-dx,-dy,1).normalized;normals[y*n+x]=new Color(v.x*.5f+.5f,v.y*.5f+.5f,v.z*.5f+.5f);}
        tex.SetPixels(colors);tex.Apply();normal.SetPixels(normals);normal.Apply();string path=Root+"/Textures/"+name;File.WriteAllBytes(path+".png",tex.EncodeToPNG());File.WriteAllBytes(path+" Normal.png",normal.EncodeToPNG());Object.DestroyImmediate(tex);Object.DestroyImmediate(normal);AssetDatabase.ImportAsset(path+".png");AssetDatabase.ImportAsset(path+" Normal.png");
        var ni=(TextureImporter)AssetImporter.GetAtPath(path+" Normal.png");ni.textureType=TextureImporterType.NormalMap;ni.wrapMode=TextureWrapMode.Repeat;ni.SaveAndReimport();
        var ti=(TextureImporter)AssetImporter.GetAtPath(path+".png");ti.wrapMode=TextureWrapMode.Repeat;ti.maxTextureSize=512;ti.SaveAndReimport();
        var m=Material(name,Color.white);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+".png"));m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path+" Normal.png"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.18f);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",metallic>0?.28f:.16f);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    static Material Material(string name,Color color)
    {
        string path=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);return m;
    }
    static void Materials()
    {
        foreach(string folder in new[]{Root,Root+"/Materials",Root+"/Textures",Root+"/Meshes",Root+"/Prefabs",Root+"/Icons",Root+"/BuildingPlan"})Folder(folder);AssetDatabase.Refresh();
        library=new[]{TextureMaterial("Wood planks",0,new Color(.18f,.075f,.025f),new Color(.77f,.47f,.22f)),TextureMaterial("Timber beams",1,new Color(.14f,.055f,.02f),new Color(.62f,.36f,.15f)),TextureMaterial("Wood shingles",2,new Color(.16f,.065f,.025f),new Color(.64f,.38f,.16f)),TextureMaterial("Wood endgrain",3,new Color(.22f,.10f,.04f),new Color(.72f,.46f,.23f)),TextureMaterial("Stone bricks",4,new Color(.19f,.22f,.24f),new Color(.65f,.64f,.60f)),TextureMaterial("Stone floor tiles",5,new Color(.22f,.24f,.25f),new Color(.66f,.65f,.59f)),TextureMaterial("Stone roof tiles",6,new Color(.15f,.19f,.24f),new Color(.50f,.55f,.61f)),TextureMaterial("Dark iron",7,new Color(.10f,.12f,.15f),new Color(.39f,.43f,.49f),.75f),TextureMaterial("Riveted plates",8,new Color(.15f,.16f,.19f),new Color(.48f,.48f,.47f),.72f)};
        foreach(var pair in new[]{("Preview blue",new Color(.12f,.55f,1,.32f)),("Preview red",new Color(1,.14f,.12f,.32f))}){var m=Material(pair.Item1,pair.Item2);m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",5);m.SetFloat("_DstBlend",10);m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType","Transparent");m.renderQueue=3000;EditorUtility.SetDirty(m);}
    }
    static Mesh HullMesh(BuildingHull hull,string name)
    {
        var verts=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
        for(int i=0;i<hull.Triangles.Length;i+=3){var a=V(hull.Vertices[hull.Triangles[i]]);var b=V(hull.Vertices[hull.Triangles[i+1]]);var c=V(hull.Vertices[hull.Triangles[i+2]]);var normal=Vector3.Cross(b-a,c-a).normalized;foreach(var p in new[]{a,b,c}){indices.Add(verts.Count);verts.Add(p);uv.Add(Mathf.Abs(normal.y)>.7f?new Vector2(p.x,p.z):Mathf.Abs(normal.x)>.7f?new Vector2(p.z,p.y):new Vector2(p.x,p.y));}}
        var mesh=new Mesh{name=name};mesh.SetVertices(verts);mesh.SetTriangles(indices,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
    }
    static Mesh BeveledBox(Vector3 pos,Vector3 size,float bevel,float pitch=0,float yaw=0,float roll=0)
    {
        var verts=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();var h=size*.5f;float b=Mathf.Min(bevel,Mathf.Min(h.x,Mathf.Min(h.y,h.z))*.45f);var inner=h-Vector3.one*b;var rotation=Quaternion.Euler(pitch,yaw,roll);
        void Poly(params Vector3[] p)
        {
            var normal=Vector3.Cross(p[1]-p[0],p[2]-p[0]);var center=Vector3.zero;foreach(var q in p)center+=q/p.Length;if(Vector3.Dot(normal,center)<0)Array.Reverse(p);
            int start=verts.Count;foreach(var q in p){verts.Add(rotation*q+pos);var n=new Vector3(Mathf.Abs(normal.x),Mathf.Abs(normal.y),Mathf.Abs(normal.z));var tex=n.y>n.x&&n.y>n.z?new Vector2(q.x,q.z):n.x>n.z?new Vector2(q.z,q.y):new Vector2(q.x,q.y);if(size.x>size.y&&size.x>size.z)tex=new Vector2(tex.y,tex.x);uv.Add(tex);}for(int i=1;i<p.Length-1;i++){tri.Add(start);tri.Add(start+i);tri.Add(start+i+1);}
        }
        for(int axis=0;axis<3;axis++)for(int sign=-1;sign<=1;sign+=2){int u=(axis+1)%3,v=(axis+2)%3;var p=new Vector3[4];for(int i=0;i<4;i++){p[i][axis]=sign*h[axis];p[i][u]=(i==0||i==3?-1:1)*inner[u];p[i][v]=(i<2?-1:1)*inner[v];}Poly(p);}
        for(int edge=0;edge<3;edge++)for(int a=-1;a<=1;a+=2)for(int c=-1;c<=1;c+=2){int u=(edge+1)%3,v=(edge+2)%3;var p=new Vector3[4];for(int i=0;i<4;i++){p[i][edge]=(i<2?-1:1)*inner[edge];p[i][u]=a*(i==0||i==3?h[u]:inner[u]);p[i][v]=c*(i==0||i==3?inner[v]:h[v]);}Poly(p);}
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)Poly(new Vector3(x*h.x,y*inner.y,z*inner.z),new Vector3(x*inner.x,y*h.y,z*inner.z),new Vector3(x*inner.x,y*inner.y,z*h.z));
        var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetTriangles(tri,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
    }
    static void Add(Mesh mesh,Material material){if(!batches.TryGetValue(material,out var list))batches[material]=list=new List<Mesh>();list.Add(mesh);}
    static void B(Vector3 p,Vector3 s,Material m,float pitch=0,float yaw=0,float roll=0)=>Add(BeveledBox(p,s,.035f,pitch,yaw,roll),m);
    static void Panel(BuildingHull hull,BuildingTier tier,bool roof=false)
    {
        var vs=hull.Vertices.Select(V).ToArray();var min=vs.Aggregate(Vector3.Min);var max=vs.Aggregate(Vector3.Max);var size=max-min;var center=(min+max)/2;
        bool axisBox=vs.Length==8&&vs.All(p=>(Mathf.Abs(p.x-min.x)<.001f||Mathf.Abs(p.x-max.x)<.001f)&&(Mathf.Abs(p.y-min.y)<.001f||Mathf.Abs(p.y-max.y)<.001f)&&(Mathf.Abs(p.z-min.z)<.001f||Mathf.Abs(p.z-max.z)<.001f));
        if(!axisBox){Add(HullMesh(hull,"Triangular or sloped panel"),library[tier==BuildingTier.Wood?(roof?2:0):tier==BuildingTier.Stone?(roof?6:4):8]);return;}
        bool wall=size.z<.4f&&size.y>.4f&&size.x>.4f;bool deck=size.y<=.8f&&size.x>1&&size.z>1;
        if(tier==BuildingTier.Wood&&(wall||deck))
        {
            if(wall){int count=Mathf.Max(1,Mathf.RoundToInt(size.x/.24f));float step=size.x/count;for(int i=0;i<count;i++)B(new Vector3(min.x+step*(i+.5f),center.y,center.z),new Vector3(step-.012f,size.y,size.z*.75f),library[0]);B(new Vector3(min.x+.09f,center.y,center.z),new Vector3(.18f,size.y,size.z),library[1]);B(new Vector3(max.x-.09f,center.y,center.z),new Vector3(.18f,size.y,size.z),library[1]);B(new Vector3(center.x,min.y+.08f,center.z),new Vector3(size.x,.16f,size.z),library[1]);B(new Vector3(center.x,max.y-.08f,center.z),new Vector3(size.x,.16f,size.z),library[1]);}
            else {int count=10;for(int i=0;i<count;i++)B(new Vector3(min.x+size.x*(i+.5f)/count,max.y-.09f,center.z),new Vector3(size.x/count-.012f,.18f,size.z-.20f),library[0]);foreach(float z in new[]{min.z+.12f,max.z-.12f})B(new Vector3(center.x,max.y-.12f,z),new Vector3(size.x,.24f,.24f),library[1]);foreach(float x in new[]{min.x+.12f,max.x-.12f})B(new Vector3(x,max.y-.12f,center.z),new Vector3(.24f,.24f,size.z),library[1]);if(size.y>.5f)foreach(float x in new[]{min.x+.17f,max.x-.17f})foreach(float z in new[]{min.z+.17f,max.z-.17f})B(new Vector3(x,center.y-.08f,z),new Vector3(.34f,size.y-.16f,.34f),library[1]);}
        }
        else if(tier==BuildingTier.Stone&&(wall||deck))
        {
            if(wall){int rows=Mathf.Max(1,Mathf.RoundToInt(size.y/.48f));float step=size.y/rows;for(int row=0;row<rows;row++){float from=min.x;while(from<max.x-.01f){float width=Mathf.Min(row%2==0&&from==min.x?.43f:.85f,max.x-from);B(new Vector3(from+width/2,min.y+step*(row+.5f),center.z),new Vector3(width-.014f,step-.014f,size.z),library[4]);from+=width;}}}
            else {int rows=4;float dx=size.x/rows,dz=size.z/rows;for(int x=0;x<rows;x++)for(int z=0;z<rows;z++)B(new Vector3(min.x+dx*(x+.5f),center.y,min.z+dz*(z+.5f)),new Vector3(dx-.014f,size.y,dz-.014f),library[5]);}
        }
        else B(center,size,library[tier==BuildingTier.Wood?1:tier==BuildingTier.Stone?4:8]);
        if(tier==BuildingTier.Metal&&(wall||deck))
        {
            if(wall){foreach(float y in new[]{min.y+.12f,max.y-.12f})B(new Vector3(center.x,y,center.z),new Vector3(size.x,.15f,size.z+.03f),library[7]);foreach(float x in new[]{min.x+.09f,max.x-.09f})B(new Vector3(x,center.y,center.z),new Vector3(.18f,size.y,size.z+.04f),library[7]);}
        }
    }
    static void Flush(GameObject parent,string name)
    {
        var materials=new List<Material>();var combined=new List<CombineInstance>();var disposable=new List<Mesh>();
        foreach(var pair in batches){var mesh=new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.CombineMeshes(pair.Value.Select(m=>new CombineInstance{mesh=m,transform=Matrix4x4.identity}).ToArray(),true,false);combined.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.identity});materials.Add(pair.Key);disposable.Add(mesh);}
        var all=new Mesh{name=name};all.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;all.CombineMeshes(combined.ToArray(),false,false);string path=Root+"/Meshes/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing!=null){existing.Clear();EditorUtility.CopySerialized(all,existing);Object.DestroyImmediate(all);all=existing;}else AssetDatabase.CreateAsset(all,path);
        var visual=new GameObject("Authored mesh");visual.transform.SetParent(parent.transform,false);visual.AddComponent<MeshFilter>().sharedMesh=all;visual.AddComponent<MeshRenderer>().sharedMaterials=materials.ToArray();foreach(var list in batches.Values)foreach(var m in list)Object.DestroyImmediate(m);foreach(var m in disposable)Object.DestroyImmediate(m);batches.Clear();
    }
    public static GameObject Piece(BuildingKind kind,BuildingTier tier)
    {
        string name=kind+" "+tier;var root=new GameObject(name);var module=new BuildingModule{Kind=kind,Tier=tier};var hulls=ModularBuilding.Hulls(module,true);
        if(ModularBuilding.IsDoor(kind))
        {
            int leaves=kind==BuildingKind.DoubleDoor?2:1;float width=leaves==2?1.18f:1.16f;
            for(int i=0;i<leaves;i++)
            {
                var hinge=new GameObject(i==0?"Left hinge":"Right hinge");hinge.transform.SetParent(root.transform,false);float hx=leaves==1?-.58f:i==0?-1.19f:1.19f;hinge.transform.localPosition=new Vector3(hx,0,0);float cx=leaves==1?0:i==0?-.6f:.6f;
                Panel(ModularBuilding.Box(cx,1.2f,0,width,2.36f,.12f),tier);
                foreach(float y in new[]{.16f,2.23f})B(new Vector3(cx,y,-.09f),new Vector3(width,.13f,.08f),library[7]);
                // Diagonal brace plus separate dark handle, all merged into each moving leaf.
                B(new Vector3(cx,1.2f,-.10f),new Vector3(.13f,2.1f,.09f),library[tier==BuildingTier.Wood?1:7],0,0,i==0?-22:22);
                B(new Vector3(cx+(i==0?.36f:-.36f),1.18f,-.15f),new Vector3(.07f,.20f,.06f),library[7]);
                Flush(hinge,name+" Leaf "+i);var visual=hinge.transform.GetChild(0);visual.localPosition=new Vector3(-hx,0,0);
                var box=hinge.AddComponent<BoxCollider>();box.center=new Vector3(cx-hx,1.2f,0);box.size=new Vector3(width,2.36f,.12f);
            }
        }
        else
        {
            foreach(var hull in hulls)Panel(hull,tier,kind==BuildingKind.Roof||kind==BuildingKind.TriangleRoof);
            if(ModularBuilding.IsWall(kind))
            {
                float height=kind==BuildingKind.HalfWall?1.5f:3;
                foreach(float x in new[]{-1.35f,1.35f}){B(new Vector3(x,height-.15f,0),new Vector3(.3f,.3f,.27f),library[tier==BuildingTier.Wood?3:tier==BuildingTier.Stone?4:7]);B(new Vector3(x,.15f,0),new Vector3(.3f,.3f,.27f),library[tier==BuildingTier.Wood?3:tier==BuildingTier.Stone?4:7]);}
                if(tier==BuildingTier.Metal)foreach(float x in new[]{-1.35f,1.35f})foreach(float y in new[]{.16f,height-.16f})B(new Vector3(x,y,-.15f),new Vector3(.07f,.07f,.045f),library[7]);
            }
            Flush(root,name);
            for(int i=0;i<hulls.Length;i++){var collision=new GameObject("Collision "+i);collision.transform.SetParent(root.transform,false);string path=Root+"/Meshes/Collision "+kind+(kind==BuildingKind.WindowBars&&tier==BuildingTier.Metal?" Metal":"")+" "+i+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh==null){mesh=HullMesh(hulls[i],"Shared collision "+kind);AssetDatabase.CreateAsset(mesh,path);}else {var fresh=HullMesh(hulls[i],"Shared collision "+kind);mesh.Clear();EditorUtility.CopySerialized(fresh,mesh);Object.DestroyImmediate(fresh);EditorUtility.SetDirty(mesh);}collision.AddComponent<MeshCollider>().sharedMesh=mesh;}
        }
        var sockets=new GameObject("Snap sockets");sockets.transform.SetParent(root.transform,false);int index=0;foreach(var s in ModularBuilding.Sockets(module)){var socket=new GameObject((index++)+" "+s.Kind);socket.transform.SetParent(sockets.transform,false);socket.transform.localPosition=V(s.Position);socket.transform.localRotation=Quaternion.Euler(0,s.Yaw,0);}
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/"+name+".prefab");Object.DestroyImmediate(root);return prefab;
    }
    static void Render(GameObject prefab,string path,int size=256)
    {
        var utility=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,utility);foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=31;
        var cameraGo=new GameObject("Asset camera");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraGo,utility);var camera=cameraGo.AddComponent<Camera>();camera.scene=utility;camera.overrideSceneCullingMask=UnityEditor.SceneManagement.EditorSceneManager.GetSceneCullingMask(utility);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.orthographic=true;camera.cullingMask=1<<31;camera.nearClipPlane=.01f;camera.farClipPlane=100;
        var bounds=new Bounds();bool first=true;foreach(var r in go.GetComponentsInChildren<Renderer>()){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}
        camera.transform.position=bounds.center+new Vector3(5,4,-6).normalized*12;camera.transform.LookAt(bounds.center);camera.orthographicSize=Mathf.Max(bounds.size.y,Mathf.Max(bounds.size.x,bounds.size.z))*.88f;
        foreach(var setup in new[]{(new Vector3(45,-30,0),1.8f),(new Vector3(35,145,0),1.0f)}){var l=new GameObject("Asset light");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(l,utility);l.transform.rotation=Quaternion.Euler(setup.Item1);var light=l.AddComponent<Light>();light.type=LightType.Directional;light.intensity=setup.Item2;light.cullingMask=1<<31;}
        var target=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32);camera.targetTexture=target;camera.Render();camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);tex.ReadPixels(new Rect(0,0,size,size),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;Object.DestroyImmediate(tex);Object.DestroyImmediate(target);UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(utility);
        if(path.StartsWith("Assets/")){AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.SaveAndReimport();}
    }
    public static string Benchmark()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");Materials();var examples=new[]{(BuildingKind.Foundation,BuildingTier.Wood),(BuildingKind.Wall,BuildingTier.Stone),(BuildingKind.Doorway,BuildingTier.Metal),(BuildingKind.DoubleDoor,BuildingTier.Wood)};
        Directory.CreateDirectory("../_codex_build/modular-building14");foreach(var example in examples){var prefab=Piece(example.Item1,example.Item2);Render(prefab,"../_codex_build/modular-building14/"+example.Item1+"-"+example.Item2+".png",768);}AssetDatabase.SaveAssets();return "Four benchmark prefabs, nine original albedo/normal material pairs and four Unity renders saved";
    }
    public static string Library()
    {
        Materials();foreach(BuildingKind kind in Enum.GetValues(typeof(BuildingKind)))foreach(BuildingTier tier in Enum.GetValues(typeof(BuildingTier))){var prefab=Piece(kind,tier);Render(prefab,Root+"/Icons/"+kind+" "+tier+".png");}ShareMeshes();AssetDatabase.SaveAssets();return "66 saved modular prefabs and icons";
    }
    public static string ShareMeshes()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");var canonical=new List<Mesh>();int shared=0;
        bool Same(Mesh a,Mesh b)
        {
            if(a.vertexCount!=b.vertexCount||a.subMeshCount!=b.subMeshCount||!a.vertices.SequenceEqual(b.vertices)||!a.normals.SequenceEqual(b.normals)||!a.uv.SequenceEqual(b.uv)||!a.tangents.SequenceEqual(b.tangents)||!a.colors32.SequenceEqual(b.colors32))return false;
            for(int i=0;i<a.subMeshCount;i++)if(a.GetTopology(i)!=b.GetTopology(i)||!a.GetIndices(i).SequenceEqual(b.GetIndices(i)))return false;return true;
        }
        foreach(var path in Directory.GetFiles(Root+"/Prefabs","*.prefab").OrderBy(p=>p))
        {
            var prefab=PrefabUtility.LoadPrefabContents(path);bool changed=false;
            try
            {
                foreach(var filter in prefab.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=filter.sharedMesh;var equivalent=canonical.FirstOrDefault(m=>Same(m,mesh));
                    if(equivalent==null){canonical.Add(mesh);continue;}if(equivalent==mesh)continue;
                    filter.sharedMesh=equivalent;changed=true;shared++;
                }
                if(changed)PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
        }
        AssetDatabase.SaveAssets();return "Reused identical visual meshes in "+shared+" prefab renderers; distinct masonry/plank/grille geometry retained";
    }
    public static string UpdateMetalWindowBars(){Materials();var p=Piece(BuildingKind.WindowBars,BuildingTier.Metal);Render(p,Root+"/Icons/WindowBars Metal.png");AssetDatabase.SaveAssets();return "Dedicated grille colliders saved";}
    public static string UpdateTriangleRoofs(){Materials();foreach(BuildingTier tier in Enum.GetValues(typeof(BuildingTier))){var p=Piece(BuildingKind.TriangleRoof,tier);Render(p,Root+"/Icons/TriangleRoof "+tier+".png");}AssetDatabase.SaveAssets();return "Triangle roof edge elevations aligned";}
    public static string UpdateStairs(){Materials();foreach(BuildingTier tier in Enum.GetValues(typeof(BuildingTier))){var p=Piece(BuildingKind.Stairs,tier);Render(p,Root+"/Icons/Stairs "+tier+".png");}AssetDatabase.SaveAssets();return "Stair clearance meshes and colliders updated";}
    public static string UpdateSlopes(){Materials();foreach(var kind in new[]{BuildingKind.Roof,BuildingKind.Ramp})foreach(BuildingTier tier in Enum.GetValues(typeof(BuildingTier))){var p=Piece(kind,tier);Render(p,Root+"/Icons/"+kind+" "+tier+".png");}AssetDatabase.SaveAssets();return "Sloped meshes and shared colliders updated";}
    public static string Plan()
    {
        if(library==null)Materials();const int n=512;var texture=new Texture2D(n,n,TextureFormat.RGB24,false);var pixels=new Color[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){float shade=Noise(x*.025f,y*.025f,22)*.06f;pixels[y*n+x]=new Color(.04f+shade,.15f+shade,.29f+shade);}
        void Line(int x1,int y1,int x2,int y2,int width=2){int count=Mathf.Max(Mathf.Abs(x2-x1),Mathf.Abs(y2-y1));for(int i=0;i<=count;i++){int x=Mathf.RoundToInt(Mathf.Lerp(x1,x2,i/(float)Mathf.Max(1,count))),y=Mathf.RoundToInt(Mathf.Lerp(y1,y2,i/(float)Mathf.Max(1,count)));for(int dx=-width;dx<=width;dx++)for(int dy=-width;dy<=width;dy++)if(x+dx>=0&&x+dx<n&&y+dy>=0&&y+dy<n)pixels[(y+dy)*n+x+dx]=new Color(.67f,.83f,.84f);}}
        for(int i=30;i<490;i+=40){Line(i,28,i,484,0);Line(28,i,484,i,0);}foreach(int y in new[]{110,315})Line(100,y,350,y);foreach(int x in new[]{100,350})Line(x,110,x,315);Line(100,315,225,440);Line(225,440,350,315);Line(200,110,200,230);Line(200,230,250,230);Line(250,230,250,110);Line(65,70,390,70,0);Line(65,60,65,80,1);Line(390,60,390,80,1);Line(410,110,410,440,0);Line(400,110,420,110,1);Line(400,440,420,440,1);
        texture.SetPixels(pixels);texture.Apply();var texturePath=Root+"/BuildingPlan/Architect parchment.png";File.WriteAllBytes(texturePath,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(texturePath);var paper=Material("Architect blue parchment",Color.white);paper.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));paper.SetFloat("_Smoothness",.12f);paper.SetFloat("_Cull",0);
        var verts=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();for(int x=0;x<=24;x++){float u=x/24f;float px=(u-.5f)*.40f;float curl=Mathf.Pow(Mathf.Abs(u-.5f)*2,10)*.045f;foreach(float v in new[]{0f,1f}){verts.Add(new Vector3(px,.07f+v*.28f,curl));uv.Add(new Vector2(u,v));}}for(int x=0;x<24;x++){int i=x*2;triangles.AddRange(new[]{i,i+3,i+1,i,i+2,i+3});}
        var mesh=new Mesh{name="Curled architectural parchment"};mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();Add(mesh,paper);foreach(float x in new[]{-.203f,.203f}){B(new Vector3(x,.21f,.032f),new Vector3(.023f,.32f,.025f),library[1]);foreach(float y in new[]{.045f,.375f})B(new Vector3(x,y,.032f),new Vector3(.04f,.03f,.04f),library[7]);}
        var plan=new GameObject("Building Plan");Flush(plan,"Building Plan");var prefab=PrefabUtility.SaveAsPrefabAsset(plan,Root+"/BuildingPlan/Building Plan.prefab");Object.DestroyImmediate(plan);Render(prefab,Root+"/BuildingPlan/Building Plan.png",256);AssetDatabase.SaveAssets();return "Curled physical Building Plan prefab, original blueprint texture and icon saved";
    }
}
