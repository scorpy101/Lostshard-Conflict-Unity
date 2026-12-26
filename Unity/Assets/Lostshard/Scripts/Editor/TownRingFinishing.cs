using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class TownRingFinishing
    {
        const string Folder = "Assets/Lostshard/Generated/OrderLandmarks/BlueGarden";
        const string MeshPath = Folder + "/RingSections.asset";
        const string BluePath = Folder + "/BluePaving.mat";
        const string LeafPath = Folder + "/BrightFoliage.mat";
        const string PlantsPath = Folder + "/FlowerPlanter_v2.prefab";
        static readonly int[] Angles = {15,35,75,105,145,165,195,215,255,285,335};

        static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }

        static Material FinishMaterial(string path, Material source, float mode)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find("Lostshard/Order Garden Finish");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("Garden shader is unavailable.");
            material = new Material(shader);
            material.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
            material.SetColor("_BaseColor", source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white);
            material.SetFloat("_Smoothness", mode == 0 ? 0.42f : 0.3f);
            material.SetFloat("_GardenMode", mode);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Mesh Sections(Mesh source, Matrix4x4 toCenter)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (existing != null) return existing;
            var v = source.vertices;
            var pos = new Vector3[v.Length];
            for (int i=0;i<v.Length;i++) pos[i] = toCenter.MultiplyPoint3x4(v[i]);
            var stone = new List<int>(); var floor = new List<int>(); var leaves = new List<int>();
            for (int sub=0;sub<source.subMeshCount;sub++)
            {
                var t = source.GetTriangles(sub);
                for (int i=0;i<t.Length;i+=3)
                {
                    var a=pos[t[i]]; var b=pos[t[i+1]]; var c=pos[t[i+2]];
                    var mid=(a+b+c)/3f;
                    float radius=Mathf.Sqrt(mid.x*mid.x+mid.z*mid.z);
                    var normal=Vector3.Cross(b-a,c-a).normalized;
                    bool paving = mid.y>9.32f && mid.y<9.73f && radius>4.35f && radius<8.35f && Mathf.Abs(normal.y)>0.70f;
                    bool foliage = mid.y>10.15f && radius>6.8f;
                    var list = paving ? floor : foliage ? leaves : stone;
                    list.Add(t[i]); list.Add(t[i+1]); list.Add(t[i+2]);
                }
            }
            if (floor.Count < 100) throw new InvalidOperationException("Could not identify terrace paving.");
            var mesh=UnityEngine.Object.Instantiate(source);
            mesh.name="Garden ring sections";
            mesh.subMeshCount=3;
            mesh.SetTriangles(stone,0); mesh.SetTriangles(floor,1); mesh.SetTriangles(leaves,2);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,MeshPath);
            return mesh;
        }

        static Material Plain(string name, Color color)
        {
            string path=Folder+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat!=null) { mat.SetColor("_BaseColor",color); EditorUtility.SetDirty(mat); return mat; }
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",0.28f);
            mat.SetFloat("_Cull",0);
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static Mesh Leaf()
        {
            var mesh=new Mesh { name="Curved leaf" };
            var v=new List<Vector3>(); var uv=new List<Vector2>(); var t=new List<int>();
            const int n=8;
            for(int i=0;i<=n;i++)
            {
                float x=i/(float)n, w=0.23f*Mathf.Pow(Mathf.Max(0f,Mathf.Sin(Mathf.PI*x)),0.75f);
                float y=0.22f*Mathf.Sin(Mathf.PI*x)+0.28f*x;
                v.Add(new Vector3(-w,y,x)); v.Add(new Vector3(0,y+0.065f*Mathf.Sin(Mathf.PI*x),x));
                v.Add(new Vector3(w,y,x));
                uv.Add(new Vector2(0,x));uv.Add(new Vector2(0.5f,x));uv.Add(new Vector2(1,x));
            }
            for(int i=0;i<n;i++)for(int j=0;j<2;j++)
            {
                int k=i*3+j;
                t.AddRange(new[]{k,k+3,k+1,k+1,k+3,k+4});
            }
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh Petal()
        {
            var mesh=new Mesh {name="Rounded flower petal"};
            var v=new List<Vector3>();var t=new List<int>();
            const int n=10;
            for(int i=0;i<=n;i++)
            {
                float x=i/(float)n;
                float wave=Mathf.Max(0f,Mathf.Sin(Mathf.PI*x));
                float w=0.36f*Mathf.Pow(wave,0.65f);
                float y=0.13f*wave+0.16f*x;
                v.Add(new Vector3(-w,y,x));v.Add(new Vector3(0,y+0.045f*wave,x));v.Add(new Vector3(w,y,x));
            }
            for(int i=0;i<n;i++)for(int j=0;j<2;j++)
            {
                int k=i*3+j;
                t.AddRange(new[]{k,k+3,k+1,k+1,k+3,k+4});
            }
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
        static Mesh Vessel()
        {
            var mesh=new Mesh {name="Oval planter"};
            var v=new List<Vector3>();var t=new List<int>();
            float[] radii={0.72f,0.81f,0.94f,1f,1f,0.85f};
            float[] heights={0,0.06f,0.23f,0.25f,0.32f,0.32f};
            const int n=32;
            for(int j=0;j<radii.Length;j++)for(int i=0;i<n;i++)
            {
                float a=2*Mathf.PI*i/n;
                v.Add(new Vector3(0.83f*radii[j]*Mathf.Cos(a),heights[j],0.37f*radii[j]*Mathf.Sin(a)));
            }
            for(int j=0;j<radii.Length-1;j++)for(int i=0;i<n;i++)
            {
                int a=j*n+i,b=j*n+(i+1)%n;
                t.AddRange(new[]{a,a+n,b,b,a+n,b+n});
            }
            int center=v.Count;v.Add(new Vector3(0,0.29f,0));
            for(int i=0;i<n;i++)t.AddRange(new[]{center,5*n+(i+1)%n,5*n+i});
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }

        static void Add(List<CombineInstance> list,Mesh mesh,Vector3 p,Quaternion q,Vector3 scale)
        {
            list.Add(new CombineInstance {mesh=mesh,transform=Matrix4x4.TRS(p,q,scale)});
        }

        static void Combined(Transform parent,string name,List<CombineInstance> parts,Material mat)
        {
            var mesh=new Mesh {name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(parts.ToArray(),true,true);
            string path=Folder+"/"+name+"_v2.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved==null){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}
            else { UnityEditor.EditorUtility.CopySerialized(mesh,saved); UnityEditor.EditorUtility.SetDirty(saved); UnityEngine.Object.DestroyImmediate(mesh); }
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=saved;
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }

        static Mesh Rounded()
        {
            var mesh=new Mesh {name="Rounded petal"};
            var v=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            const int rows=8, sides=12;
            for(int y=0;y<=rows;y++)for(int x=0;x<=sides;x++)
            {
                float p=Mathf.PI*y/rows, a=2*Mathf.PI*x/sides;
                var n=new Vector3(Mathf.Sin(p)*Mathf.Cos(a),Mathf.Cos(p),Mathf.Sin(p)*Mathf.Sin(a));
                v.Add(n*0.5f);normals.Add(n);uv.Add(new Vector2(x/(float)sides,y/(float)rows));
            }
            for(int y=0;y<rows;y++)for(int x=0;x<sides;x++)
            {
                int a=y*(sides+1)+x,b=a+sides+1;
                t.AddRange(new[]{a,a+1,b,a+1,b+1,b});
            }
            mesh.SetVertices(v);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateBounds();
            return mesh;
        }

        static GameObject Planter(bool rebuild=false)
        {
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(PlantsPath);
            if(existing!=null && !rebuild)return existing;
            var root=new GameObject("Flower planter");
            var round=Rounded();var vessel=Vessel();
            try
            {
                var container=new GameObject("Carved planter",typeof(MeshFilter),typeof(MeshRenderer));
                container.transform.SetParent(root.transform,false);
                string vp=Folder+"/OvalPlanter.asset";
                var savedVessel=AssetDatabase.LoadAssetAtPath<Mesh>(vp);
                if(savedVessel==null){AssetDatabase.CreateAsset(vessel,vp);savedVessel=vessel;}
                container.GetComponent<MeshFilter>().sharedMesh=savedVessel;
                container.GetComponent<MeshRenderer>().sharedMaterial=TownLayoutArt.LimestoneBlock;
                var green=new List<CombineInstance>();var lime=new List<CombineInstance>();
                var violet=new List<CombineInstance>();var white=new List<CombineInstance>();var gold=new List<CombineInstance>();
                var rng=new System.Random(317);
                for(int i=0;i<58;i++)
                {
                    float x=(float)(rng.NextDouble()*1.35-0.675),z=(float)(rng.NextDouble()*0.42-0.21);
                    var q=Quaternion.Euler(-20-(float)rng.NextDouble()*36,(float)rng.NextDouble()*360,0);
                    var pos=new Vector3(x,0.38f+(float)rng.NextDouble()*0.16f,z)+q*Vector3.forward*0.09f;
                    Add(i%3==0?lime:green,round,pos,q,new Vector3(0.10f,0.065f,0.30f));
                }
                for(int i=0;i<9;i++)
                {
                    float x=-0.61f+1.22f*i/8,z=(i%2==0?-0.12f:0.12f);
                    float y=0.80f+(float)rng.NextDouble()*0.20f;
                    Add(green,round,new Vector3(x,(y+0.30f)*0.5f,z),Quaternion.identity,
                        new Vector3(0.025f,y-0.30f,0.025f));
                    var bloom=new Vector3(x,y,z);
                    for(int j=0;j<5;j++)
                    {
                        var q=Quaternion.Euler(0,j*72+i*19,0)*Quaternion.Euler(-22,0,0);
                        Add(i%3==0?white:violet,round,bloom+q*Vector3.forward*0.14f,q,new Vector3(0.16f,0.085f,0.27f));
                    }
                    Add(gold,round,bloom+Vector3.up*0.035f,Quaternion.identity,new Vector3(0.12f,0.09f,0.12f));
                }
                Combined(root.transform,"EmeraldLeaves",green,Plain("Emerald",new Color(0.19f,0.70f,0.18f)));
                Combined(root.transform,"LimeLeaves",lime,Plain("Lime",new Color(0.48f,0.88f,0.20f)));
                Combined(root.transform,"VioletFlowers",violet,Plain("Violet",new Color(0.72f,0.26f,0.95f)));
                Combined(root.transform,"WhiteFlowers",white,Plain("PetalWhite",new Color(0.93f,0.87f,1f)));
                Combined(root.transform,"FlowerCenters",gold,Plain("Pollen",new Color(1f,0.65f,0.08f)));
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,PlantsPath);
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(round);
                if(!AssetDatabase.Contains(vessel)) UnityEngine.Object.DestroyImmediate(vessel);
            }
        }

        static GameObject RailSpray()
        {
            string path=Folder+"/RailFoliage.prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(existing!=null)return existing;
            var root=new GameObject("Rail foliage");
            var round=Rounded();
            try
            {
                var green=new List<CombineInstance>();var lime=new List<CombineInstance>();
                var rng=new System.Random(41);
                for(int i=0;i<28;i++)
                {
                    float angle=i*137.5f;
                    var q=Quaternion.Euler(-12-(float)rng.NextDouble()*45,angle,0);
                    var p=new Vector3((float)rng.NextDouble()*0.34f-0.17f,0,
                        (float)rng.NextDouble()*0.16f-0.08f)+q*Vector3.forward*0.22f;
                    float length=0.27f+(float)rng.NextDouble()*0.20f;
                    Add(i%3==0?lime:green,round,p,q,new Vector3(0.12f,0.065f,length));
                }
                Combined(root.transform,"RailEmerald",green,Plain("Emerald",new Color(0.19f,0.70f,0.18f)));
                Combined(root.transform,"RailLime",lime,Plain("Lime",new Color(0.48f,0.88f,0.20f)));
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(round); }
        }

        static void SpawnFlowers(Transform center)
        {
            var prefab=Planter();
            var group=new GameObject("Garden flowers").transform;
            group.SetParent(center,false);
            foreach(int angle in Angles)
            {
                var q=Quaternion.Euler(0,angle,0);
                var plant=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
                plant.transform.SetParent(group,false);
                plant.transform.localPosition=q*Vector3.forward*7.05f+Vector3.up*9.56f;
                plant.transform.localScale=new Vector3(1,1.3f,1);
                plant.transform.localRotation=q;
            }
            var spray=RailSpray();
            var foliage=new GameObject("Rail foliage").transform;
            foliage.SetParent(center,false);
            int[] finials={0,50,130,180,230,310,325};
            for(int angle=0;angle<360;angle+=15)
            {
                if(finials.Any(a=>Mathf.Abs(Mathf.DeltaAngle(a,angle))<9))continue;
                var q=Quaternion.Euler(0,angle,0);
                var plant=(GameObject)PrefabUtility.InstantiatePrefab(spray);
                plant.transform.SetParent(foliage,false);
                plant.transform.localPosition=q*Vector3.forward*7.75f+Vector3.up*10.30f;
                plant.transform.localRotation=q;
            }
        }

        [MenuItem("Lostshard/Repair garden flower meshes")]
        public static void Repair()
        {
            EnsureFolder();
            var center=SceneManager.GetActiveScene().GetRootGameObjects().Where(x=>x.name=="Order_Town")
                .Select(x=>x.transform.Find("CentralSpiral")).FirstOrDefault(x=>x!=null);
            if(center==null)throw new InvalidOperationException("Order center missing.");
            var group=center.Find("Garden flowers");
            if(group!=null) UnityEngine.Object.DestroyImmediate(group.gameObject);
            var foliage=center.Find("Rail foliage");
            if(foliage!=null) UnityEngine.Object.DestroyImmediate(foliage.gameObject);
            SpawnFlowers(center);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets(); Debug.Log("Garden flower meshes rebuilt.");
        }

        internal static void Apply(Transform holder, Transform center)
        {
            EnsureFolder();
            var filter=holder.GetComponentInChildren<MeshFilter>(true);
            if(filter==null)throw new InvalidOperationException("Garden ring mesh missing.");
            var renderer=filter.GetComponent<MeshRenderer>();
            var source=renderer.sharedMaterial;
            if(filter.sharedMesh.name!="Garden ring sections")
            {
                var mesh=Sections(filter.sharedMesh,center.worldToLocalMatrix*filter.transform.localToWorldMatrix);
                filter.sharedMesh=mesh;
                renderer.sharedMaterials=new[]{source,FinishMaterial(BluePath,source,0),FinishMaterial(LeafPath,source,1)};
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            if(center.Find("Garden flowers")!=null)return;
            SpawnFlowers(center);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Lostshard/Town Previews/Create blue garden preview")]
        public static void Create()
        {
            var original=SceneManager.GetActiveScene();
            if(!original.path.StartsWith("Assets/Lostshard/TownPreview"))
                throw new InvalidOperationException("Open the town preview first.");
            int version=17;
            while(File.Exists("Assets/Lostshard/TownPreview "+version+".unity"))version++;
            string path="Assets/Lostshard/TownPreview "+version+".unity";
            if(!EditorSceneManager.SaveScene(original,path,true))throw new InvalidOperationException("Could not copy scene.");
            var copy=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            SceneManager.SetActiveScene(copy);
            var roots=copy.GetRootGameObjects();
            var order=roots.First(x=>x.name=="Order_Town");
            var center=order.transform.Find("CentralSpiral");
            var holder=center.Find("Order Garden Terrace Ring");
            if(holder==null)throw new InvalidOperationException("Trellis garden ring missing.");
            Apply(holder,center);
            float start=order.transform.position.z,target=start;
            bool occupied;
            do
            {
                target+=200;occupied=false;
                for(int i=0;i<SceneManager.sceneCount;i++)
                {
                    var other=SceneManager.GetSceneAt(i);
                    if(other==copy)continue;
                    foreach(var r in other.GetRootGameObjects())
                        if((r.name=="Order_Town"||r.name=="Chaos_Town")&&Mathf.Abs(r.transform.position.z-target)<120)occupied=true;
                }
            }while(occupied);
            foreach(var root in roots)root.transform.position+=Vector3.forward*(target-start);
            EditorSceneManager.MarkSceneDirty(copy);
            if(!EditorSceneManager.SaveScene(copy))throw new InvalidOperationException("Could not save garden preview.");
            Selection.activeGameObject=order;
            var view=SceneView.lastActiveSceneView;
            if(view!=null)
            {
                view.pivot=order.transform.position+Vector3.up*8;
                view.rotation=Quaternion.Euler(42,35,0);view.size=11;view.Repaint();
            }
            Debug.Log("Saved blue garden preview "+path);
        }
    }
}



