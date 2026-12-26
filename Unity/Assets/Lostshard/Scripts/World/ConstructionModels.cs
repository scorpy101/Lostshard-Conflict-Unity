using System.Collections.Generic;
using UnityEngine;
namespace Lostshard.UnityGame
{
    public static class ConstructionModels
    {
        static readonly Dictionary<int,Mesh> slopes=new();
        public static bool IsDoor(int m)=>m>=3&&m<=10||m>=40&&m<=51;
        public static int DoorBase(int m)=>m>=40?40:3;
        public static bool IsOpen(int m)=>IsDoor(m)&&((m-DoorBase(m))&2)!=0;
        static void Box(Transform root,string name,Vector3 position,Vector3 size,Material material,bool collision)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
            var collider=go.GetComponent<Collider>();collider.enabled=collision;if(!collision)Object.Destroy(collider);
        }
        public static GameObject Create(WorldBlock block,Transform parent,ConstructionPalette palette,Material preview=null,bool collision=true)
        {
            var go=new GameObject("Placed "+block.Material+" at "+block.X+", "+block.Y+", "+block.Z);go.transform.SetParent(parent,false);go.transform.position=(new Vector3(block.X,block.Y,block.Z)+Vector3.one*.5f)*WorldBlock.CellSize;
            var material=preview!=null?preview:palette.For(block.Material);float s=WorldBlock.CellSize;
            if(BuildingPlan.IsSlope(block.Material))
            {
                var mesh=Slope(block.Material);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
                if(collision)go.AddComponent<MeshCollider>().sharedMesh=mesh;
            }
            else if(IsDoor(block.Material))
            {
                var encoded=block.Material-DoorBase(block.Material);var hinge=new GameObject("Door hinge").transform;hinge.SetParent(go.transform,false);hinge.localPosition=new Vector3(-s*.5f,0,0);hinge.localRotation=Quaternion.Euler(0,((encoded&1)!=0?90:0)+(IsOpen(block.Material)?90:0),0);
                Box(hinge,"Door leaf",new Vector3(s*.5f,0,0),new Vector3(s,s,.10f),material,false);
                if(collision&&!IsOpen(block.Material))go.AddComponent<BoxCollider>().size=Vector3.one*s;
            }
            else
            {
                Box(go.transform,"Building cell",Vector3.zero,Vector3.one*s,material,collision);
                if(BuildingPlan.IsWindow(block.Material))
                {
                    if(block.Material>=14)go.transform.localRotation=Quaternion.Euler(0,-90*(block.Material-14),0);
                    var frame=preview!=null?preview:palette.timber;
                    Box(go.transform,"Vertical window mullion",new Vector3(0,0,-s*.51f),new Vector3(.06f,s,.08f),frame,false);
                    Box(go.transform,"Horizontal window mullion",new Vector3(0,-s*.5f,-s*.51f),new Vector3(s,.06f,.08f),frame,false);
                }
            }
            if(collision)go.AddComponent<PlacedBuildCell>().Block=block;
            foreach(var r in go.GetComponentsInChildren<Renderer>())if(!collision)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
        public static Mesh Slope(int material)
        {
            if(slopes.TryGetValue(material,out var cached)&&cached!=null)return cached;
            var v=new List<Vector3>();var tris=new List<int>();
            var rotation=Quaternion.Euler(0,-(material%4)*90,0);var s=WorldBlock.CellSize;
            void Triangle(Vector3 a,Vector3 b,Vector3 c){int n=v.Count;v.Add(rotation*((a-Vector3.one*.5f)*s));v.Add(rotation*((b-Vector3.one*.5f)*s));v.Add(rotation*((c-Vector3.one*.5f)*s));tris.Add(n);tris.Add(n+2);tris.Add(n+1);}
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Triangle(a,b,c);Triangle(a,c,d);}
            int steps=BuildingPlan.IsStair(material)?3:1;
            for(int i=0;i<steps;i++)
            {
                float z0=i/(float)steps,z1=(i+1)/(float)steps,y0=BuildingPlan.IsStair(material)?z1:z0,y1=z1;
                var a=new Vector3(0,0,z0);var b=new Vector3(1,0,z0);var c=new Vector3(1,0,z1);var d=new Vector3(0,0,z1);
                var e=new Vector3(0,y0,z0);var f=new Vector3(1,y0,z0);var g=new Vector3(1,y1,z1);var h=new Vector3(0,y1,z1);
                Quad(a,d,c,b);Quad(e,f,g,h);Quad(a,b,f,e);Quad(d,h,g,c);Quad(a,e,h,d);Quad(b,c,g,f);
            }
            var mesh=new Mesh{name=BuildingPlan.IsStair(material)?"Quarter metre steps":"Roof ramp"};mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();slopes[material]=mesh;return mesh;
        }
    }
}
