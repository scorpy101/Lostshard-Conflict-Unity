using System;
using System.Collections.Generic;
#if UNITY_5_3_OR_NEWER
namespace Lostshard.UnityGame
#else
namespace Lostshard.Protocol
#endif
{
    public enum BuildingKind { Foundation, TriangleFoundation, Wall, HalfWall, Doorway, DoubleDoorway, WindowWall, Floor, TriangleFloor, Roof, TriangleRoof, Stairs, CornerStairs, Ramp, Pillar, Beam, Railing, Ladder, Door, DoubleDoor, WindowBars, Gable }
    public enum BuildingTier { Wood, Stone, Metal }
    [Serializable]
    public sealed class BuildingModule
    {
        public int Id { get; set; }
        public BuildingKind Kind { get; set; }
        public BuildingTier Tier { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float Yaw { get; set; }
        public int Health { get; set; }
        public Guid Owner { get; set; }
        public int Parent { get; set; }
        public bool Open { get; set; }
        public bool RefundTracked { get; set; }
        public int PaidWood { get; set; }
        public int PaidStone { get; set; }
        public int PaidMetal { get; set; }
        public BuildingModule Copy() => (BuildingModule)MemberwiseClone();
    }
    public struct BuildPoint
    {
        public float X,Y,Z;
        public BuildPoint(float x,float y,float z) { X=x;Y=y;Z=z; }
        public static BuildPoint operator +(BuildPoint a,BuildPoint b)=>new BuildPoint(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
        public static BuildPoint operator -(BuildPoint a,BuildPoint b)=>new BuildPoint(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
        public static BuildPoint operator *(BuildPoint a,float b)=>new BuildPoint(a.X*b,a.Y*b,a.Z*b);
        public float LengthSquared=>X*X+Y*Y+Z*Z;
        public static float Dot(BuildPoint a,BuildPoint b)=>a.X*b.X+a.Y*b.Y+a.Z*b.Z;
        public static BuildPoint Cross(BuildPoint a,BuildPoint b)=>new BuildPoint(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);
        public static BuildPoint Rotate(BuildPoint p,float degrees) { double a=degrees*Math.PI/180;float c=(float)Math.Cos(a),s=(float)Math.Sin(a);return new BuildPoint(p.X*c+p.Z*s,p.Y,-p.X*s+p.Z*c); }
    }
    // The same convex solids drive server intersection/support and Unity collision.
    public sealed class BuildingHull
    {
        public BuildPoint[] Vertices;
        public int[] Triangles;
        BuildPoint[] normals=null!,edges=null!;
        public BuildingHull(BuildPoint[] vertices,int[] triangles){Vertices=vertices;Triangles=triangles;}
        public BuildingHull Transform(BuildingModule m)
        {
            var points=new BuildPoint[Vertices.Length];for(int i=0;i<points.Length;i++)points[i]=BuildPoint.Rotate(Vertices[i],m.Yaw)+new BuildPoint(m.X,m.Y,m.Z);
            return new BuildingHull(points,Triangles);
        }
        public bool Contains(BuildPoint p,float inset=0)
        {
            for(int i=0;i<Triangles.Length;i+=3){var a=Vertices[Triangles[i]];var normal=BuildPoint.Cross(Vertices[Triangles[i+1]]-a,Vertices[Triangles[i+2]]-a);float length=(float)Math.Sqrt(normal.LengthSquared);if(BuildPoint.Dot(normal,p-a)>-inset*length+.00001f)return false;}return true;
        }
        public bool Intersects(BuildingHull other,float tolerance=.025f)
        {
            PrepareAxes();other.PrepareAxes();
            // Separating axis test, including edge cross products; contact is allowed.
            bool Separated(BuildPoint axis)
            {
                float len=(float)Math.Sqrt(axis.LengthSquared);if(len<.0001f)return false;
                float amin=float.MaxValue,amax=float.MinValue,bmin=amin,bmax=amax;
                foreach(var p in Vertices){float d=BuildPoint.Dot(axis,p)/len;amin=Math.Min(amin,d);amax=Math.Max(amax,d);}
                foreach(var p in other.Vertices){float d=BuildPoint.Dot(axis,p)/len;bmin=Math.Min(bmin,d);bmax=Math.Max(bmax,d);}
                return amax<=bmin+tolerance||bmax<=amin+tolerance;
            }
            foreach(var axis in normals)if(Separated(axis))return false;foreach(var axis in other.normals)if(Separated(axis))return false;
            foreach(var a in edges)foreach(var b in other.edges)if(Separated(BuildPoint.Cross(a,b)))return false;
            return true;
        }
        void PrepareAxes()
        {
                if(normals!=null)return;var ns=new List<BuildPoint>();var es=new List<BuildPoint>();var segments=new Dictionary<long,BuildPoint>();
                void Unique(List<BuildPoint> list,BuildPoint v){float len=(float)Math.Sqrt(v.LengthSquared);if(len<.0001f)return;v=v*(1/len);foreach(var n in list)if(Math.Abs(BuildPoint.Dot(n,v))>.9999f)return;list.Add(v);}
                for(int i=0;i<Triangles.Length;i+=3)
                {
                    var n=BuildPoint.Cross(Vertices[Triangles[i+1]]-Vertices[Triangles[i]],Vertices[Triangles[i+2]]-Vertices[Triangles[i]]);float len=(float)Math.Sqrt(n.LengthSquared);if(len<.0001f)continue;n=n*(1/len);Unique(ns,n);
                    for(int j=0;j<3;j++){int a=Triangles[i+j],b=Triangles[i+(j+1)%3];long key=((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);if(segments.TryGetValue(key,out var prior)){if(Math.Abs(BuildPoint.Dot(prior,n))<.9999f)Unique(es,Vertices[a]-Vertices[b]);}else segments[key]=n;}
                }
                normals=ns.ToArray();edges=es.ToArray();
        }
    }
    public enum BuildingSocketKind { Edge, WallTop, OpeningDoor, OpeningDouble, OpeningWindow, RoofHigh, RoofSide, PostTop }
    public struct BuildingSocket
    {
        public BuildPoint Position;public float Yaw;public BuildingSocketKind Kind;
        public BuildingSocket(BuildPoint p,float yaw,BuildingSocketKind kind){Position=p;Yaw=yaw;Kind=kind;}
    }
    public static class ModularBuilding
    {
        public const int StrikeIntervalMilliseconds=500;
        public static float RayDistance(BuildingModule module,BuildPoint origin,BuildPoint direction,float reach)
        {
            float nearest=float.PositiveInfinity;
            foreach(var local in Hulls(module))
            {
                var hull=local.Transform(module);float enter=0,exit=reach;bool missed=false;
                for(int i=0;i<hull.Triangles.Length;i+=3)
                {
                    var a=hull.Vertices[hull.Triangles[i]];var normal=BuildPoint.Cross(hull.Vertices[hull.Triangles[i+1]]-a,hull.Vertices[hull.Triangles[i+2]]-a);
                    float distance=BuildPoint.Dot(normal,origin-a),denominator=BuildPoint.Dot(normal,direction);
                    if(Math.Abs(denominator)<.000001f){if(distance>.00001f){missed=true;break;}continue;}
                    float t=-distance/denominator;if(denominator<0)enter=Math.Max(enter,t);else exit=Math.Min(exit,t);
                    if(enter>exit+.00001f){missed=true;break;}
                }
                if(!missed&&exit>=0&&enter<=reach)nearest=Math.Min(nearest,enter);
            }
            return nearest;
        }
        public const float Size=3,Height=3,FoundationHeight=.75f,Pitch=45,TriangleDepth=2.598076211f;
        public const int MaxModules=2000;
        public static readonly string[] Names={"Square foundation","Triangle foundation","Full wall","Half wall","Doorway wall","Double doorway","Window wall","Floor / ceiling","Triangle floor","Sloped roof","Triangle roof","Straight stairs","L-shaped stairs","Ramp","Pillar","Support beam","Railing","Ladder","Single door","Double door","Window insert","Gable infill"};
        static readonly int[] costs={12,8,10,5,8,7,8,8,5,9,6,12,14,10,3,3,4,4,5,8,3,5};
        public static int Cost(BuildingKind kind,BuildingTier tier) { return costs[(int)kind]*(tier==BuildingTier.Metal?2:1); }
        public static int MaxHealth(BuildingKind kind,BuildingTier tier)=>(tier==BuildingTier.Wood?250:tier==BuildingTier.Stone?600:1000)*(kind==BuildingKind.HalfWall?1:2);
        public static bool IsDeck(BuildingKind k)=>k==BuildingKind.Foundation||k==BuildingKind.TriangleFoundation||k==BuildingKind.Floor||k==BuildingKind.TriangleFloor;
        public static bool IsTriangle(BuildingKind k)=>k==BuildingKind.TriangleFoundation||k==BuildingKind.TriangleFloor||k==BuildingKind.TriangleRoof;
        public static bool IsWall(BuildingKind k)=>k==BuildingKind.Wall||k==BuildingKind.HalfWall||k==BuildingKind.Doorway||k==BuildingKind.DoubleDoorway||k==BuildingKind.WindowWall;
        public static bool IsDoor(BuildingKind k)=>k==BuildingKind.Door||k==BuildingKind.DoubleDoor;
        public static bool IsRoof(BuildingKind k)=>k==BuildingKind.Roof||k==BuildingKind.TriangleRoof;
        public static bool IsInsert(BuildingKind k)=>IsDoor(k)||k==BuildingKind.WindowBars;
        public static int RotationStep(BuildingKind kind)=>IsWall(kind)||IsInsert(kind)||kind==BuildingKind.Gable||kind==BuildingKind.Beam||kind==BuildingKind.Railing||kind==BuildingKind.Ladder?180:IsRoof(kind)?0:IsTriangle(kind)?120:90;
        public static float JointTolerance(BuildingKind a,BuildingKind b)
        {
            if(a==BuildingKind.Beam||b==BuildingKind.Beam)return .31f;
            // Acute triangle corners need more contact depth than square corners;
            // keep this below the .25 m wall thickness so duplicate walls still overlap.
            if(IsWall(a)&&IsWall(b))return .24f;
            if(IsWall(a)&&(IsDeck(b)||IsRoof(b))||IsWall(b)&&(IsDeck(a)||IsRoof(a)))return .13f;
            if(a==BuildingKind.Gable&&IsRoof(b)||b==BuildingKind.Gable&&IsRoof(a))return .13f;
            return .025f;
        }
        public static float JointTolerance(BuildingModule a,BuildingModule b)
        {
            float dx=a.X-b.X,dz=a.Z-b.Z;
            // End joints may interlock; coincident railings/posts still fail overlap.
            if(dx*dx+dz*dz>1)
            {
                if(Math.Abs(a.Y-b.Y)<.05f&&(a.Kind==BuildingKind.Railing&&(IsWall(b.Kind)||b.Kind==BuildingKind.Railing)||b.Kind==BuildingKind.Railing&&IsWall(a.Kind)))return .145f;
                if(a.Kind==BuildingKind.Pillar&&IsWall(b.Kind)||b.Kind==BuildingKind.Pillar&&IsWall(a.Kind))return .24f;
            }
            return JointTolerance(a.Kind,b.Kind);
        }
        public static bool Valid(BuildingModule m)=>m!=null&&(int)m.Kind>=0&&(int)m.Kind<Names.Length&&(int)m.Tier>=0&&(int)m.Tier<3&&Finite(m.X)&&Finite(m.Y)&&Finite(m.Z)&&Finite(m.Yaw)&&Math.Abs(m.X)<=140&&Math.Abs(m.Z)<=140&&m.Y>=-30&&m.Y<=90;
        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        static readonly int[] CubeTriangles={0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5};
        public static BuildingHull Box(float x,float y,float z,float sx,float sy,float sz,float pitch=0,float yaw=0)
        {
            var v=new[]{new BuildPoint(-1,-1,-1),new BuildPoint(1,-1,-1),new BuildPoint(1,1,-1),new BuildPoint(-1,1,-1),new BuildPoint(-1,-1,1),new BuildPoint(1,-1,1),new BuildPoint(1,1,1),new BuildPoint(-1,1,1)};
            double a=pitch*Math.PI/180;float c=(float)Math.Cos(a),s=(float)Math.Sin(a);
            for(int i=0;i<8;i++){var p=v[i];p=new BuildPoint(p.X*sx*.5f,p.Y*sy*.5f,p.Z*sz*.5f);p=new BuildPoint(p.X,p.Y*c-p.Z*s,p.Y*s+p.Z*c);v[i]=BuildPoint.Rotate(p,yaw)+new BuildPoint(x,y,z);}return new BuildingHull(v,CubeTriangles);
        }
        public static BuildingHull Triangle(float bottom,float thick,bool slope=false,bool gable=false)
        {
            BuildPoint[] v;
            if(gable)v=new[]{new BuildPoint(-1.5f,0,-.125f),new BuildPoint(1.5f,0,-.125f),new BuildPoint(1.5f,3,-.125f),new BuildPoint(-1.5f,0,.125f),new BuildPoint(1.5f,0,.125f),new BuildPoint(1.5f,3,.125f)};
            else {float d=TriangleDepth;v=new[]{new BuildPoint(-1.5f,bottom,-d/3),new BuildPoint(1.5f,bottom,-d/3),new BuildPoint(0,bottom+(slope?d:0),d*2/3),new BuildPoint(-1.5f,bottom+thick,-d/3),new BuildPoint(1.5f,bottom+thick,-d/3),new BuildPoint(0,bottom+thick+(slope?d:0),d*2/3)};}
            var indices=new[]{0,1,2,3,5,4,0,3,4,0,4,1,1,4,5,1,5,2,2,5,3,2,3,0};
            // Orient each face outward independently for both triangular orientations.
            var center=new BuildPoint();foreach(var p in v)center+=p*(1f/v.Length);
            for(int i=0;i<indices.Length;i+=3)if(BuildPoint.Dot(BuildPoint.Cross(v[indices[i+1]]-v[indices[i]],v[indices[i+2]]-v[indices[i]]),center-v[indices[i]])>0){int t=indices[i+1];indices[i+1]=indices[i+2];indices[i+2]=t;}
            return new BuildingHull(v,indices);
        }
        public static BuildingHull[] Hulls(BuildingModule m,bool includeOpen=false)
        {
            var parts=new List<BuildingHull>();var k=m.Kind;
            void B(float x,float y,float z,float sx,float sy,float sz,float pitch=0,float yaw=0)=>parts.Add(Box(x,y,z,sx,sy,sz,pitch,yaw));
            if(k==BuildingKind.Foundation)B(0,-.375f,0,3,.75f,3);
            else if(k==BuildingKind.TriangleFoundation)parts.Add(Triangle(-.75f,.75f));
            else if(k==BuildingKind.Floor)B(0,-.12f,0,3,.24f,3);
            else if(k==BuildingKind.TriangleFloor)parts.Add(Triangle(-.24f,.24f));
            else if(k==BuildingKind.Wall||k==BuildingKind.HalfWall)B(0,k==BuildingKind.Wall?1.5f:.75f,0,3,k==BuildingKind.Wall?3:1.5f,.25f);
            else if(k==BuildingKind.Doorway||k==BuildingKind.DoubleDoorway){float opening=k==BuildingKind.Doorway?1.2f:2.4f;float side=(3-opening)/2;B(-1.5f+side/2,1.5f,0,side,3,.25f);B(1.5f-side/2,1.5f,0,side,3,.25f);B(0,2.7f,0,opening,.6f,.25f);}
            else if(k==BuildingKind.WindowWall){B(-1.125f,1.5f,0,.75f,3,.25f);B(1.125f,1.5f,0,.75f,3,.25f);B(0,.5f,0,1.5f,1,.25f);B(0,2.65f,0,1.5f,.7f,.25f);}
            else if(k==BuildingKind.Roof){var h=Box(0,.075f,0,3,.15f,3);for(int i=0;i<h.Vertices.Length;i++)h.Vertices[i].Y+=h.Vertices[i].Z+1.5f;parts.Add(h);}
            else if(k==BuildingKind.TriangleRoof)parts.Add(Triangle(0,.15f,true));
            else if(k==BuildingKind.Gable)parts.Add(Triangle(0,.25f,false,true));
            else if(k==BuildingKind.Stairs)for(int i=0;i<12;i++)B(0,(i+1)*.125f,-1.35f+(i+.5f)*.2375f,2.7f,(i+1)*.25f,.2375f);
            else if(k==BuildingKind.CornerStairs){for(int i=0;i<6;i++)B(-.75f,(i+1)*.125f,-1.375f+i*.25f,1.5f,(i+1)*.25f,.25f);B(-.75f,1.5f,.75f,1.5f,.25f,1.5f);for(int i=0;i<6;i++)B(.125f+i*.25f,1.5f+(i+1)*.125f,.75f,.25f,(i+1)*.25f,1.5f);}
            else if(k==BuildingKind.Ramp){var h=Box(0,.075f,0,3,.15f,3);for(int i=0;i<h.Vertices.Length;i++)h.Vertices[i].Y+=h.Vertices[i].Z+1.5f;parts.Add(h);}
            else if(k==BuildingKind.Pillar)B(0,1.5f,0,.3f,3,.3f);
            else if(k==BuildingKind.Beam)B(0,-.15f,0,3,.3f,.3f);
            else if(k==BuildingKind.Railing){B(0,1.05f,0,3,.14f,.15f);for(int i=0;i<5;i++)B(-1.4f+i*.7f,.5f,0,.1f,1,.1f);}
            else if(k==BuildingKind.Ladder){B(-.4f,1.5f,0,.12f,3,.12f);B(.4f,1.5f,0,.12f,3,.12f);for(int i=0;i<9;i++)B(0,.2f+i*.32f,0,.8f,.07f,.12f);}
            else if(IsDoor(k))
            {
                float w=k==BuildingKind.Door?1.16f:1.18f;
                for(int i=0;i<(k==BuildingKind.Door?1:2);i++)
                {
                    float x=k==BuildingKind.Door?0:(i==0?-.6f:.6f);
                    if(m.Open&&!includeOpen){float hinge=k==BuildingKind.Door?-.6f:(i==0?-1.2f:1.2f);float angle=i==0?90:-90;var p=BuildPoint.Rotate(new BuildPoint((i==0?1:-1)*w/2,0,0),angle);B(hinge+p.X,1.2f,p.Z,.12f,2.36f,w);}
                    else B(x,1.2f,0,w,2.36f,.12f);
                }
            }
            else if(k==BuildingKind.WindowBars){if(m.Tier==BuildingTier.Metal){for(int i=0;i<5;i++)B(-.6f+i*.3f,1.65f,0,.065f,1.3f,.08f);B(0,1.1f,0,1.5f,.1f,.1f);B(0,2.2f,0,1.5f,.1f,.1f);}else {B(0,1.65f,0,.12f,1.3f,.12f);B(0,1.65f,0,1.5f,.12f,.12f);}}
            return parts.ToArray();
        }
        public static BuildingSocket[] Sockets(BuildingModule m)
        {
            var list=new List<BuildingSocket>();var k=m.Kind;
            void S(float x,float y,float z,float yaw,BuildingSocketKind role){var p=BuildPoint.Rotate(new BuildPoint(x,y,z),m.Yaw)+new BuildPoint(m.X,m.Y,m.Z);list.Add(new BuildingSocket(p,yaw+m.Yaw,role));}
            if(IsDeck(k))
            {
                if(IsTriangle(k)){float d=TriangleDepth;S(0,0,-d/3,180,BuildingSocketKind.Edge);S(.75f,0,d/6,60,BuildingSocketKind.Edge);S(-.75f,0,d/6,300,BuildingSocketKind.Edge);}
                else {S(0,0,-1.5f,180,BuildingSocketKind.Edge);S(1.5f,0,0,90,BuildingSocketKind.Edge);S(0,0,1.5f,0,BuildingSocketKind.Edge);S(-1.5f,0,0,270,BuildingSocketKind.Edge);}
            }
            if(IsWall(k)){float h=k==BuildingKind.HalfWall?1.5f:3;S(0,h,0,0,BuildingSocketKind.WallTop);if(k==BuildingKind.Doorway)S(0,0,0,0,BuildingSocketKind.OpeningDoor);if(k==BuildingKind.DoubleDoorway)S(0,0,0,0,BuildingSocketKind.OpeningDouble);if(k==BuildingKind.WindowWall)S(0,0,0,0,BuildingSocketKind.OpeningWindow);}
            if(k==BuildingKind.Roof){S(0,3,1.5f,0,BuildingSocketKind.RoofHigh);S(-1.5f,0,0,270,BuildingSocketKind.RoofSide);S(1.5f,0,0,90,BuildingSocketKind.RoofSide);}
            if(k==BuildingKind.Pillar)S(0,3,0,0,BuildingSocketKind.PostTop);
            return list.ToArray();
        }
        public static IEnumerable<BuildingModule> Attachments(BuildingModule parent,BuildingKind kind,BuildingTier tier)
        {
            if(IsRoof(parent.Kind)&&IsRoof(kind))
            {
                // Match complete 3D edge endpoints. Equal edge length alone is insufficient
                // for sloped triangle sides, whose endpoint elevations also have to agree.
                foreach(var edge in RoofEdges(parent.Kind))foreach(var child in RoofEdges(kind))
                {
                    var a=BuildPoint.Rotate(edge[0],parent.Yaw)+new BuildPoint(parent.X,parent.Y,parent.Z);var b=BuildPoint.Rotate(edge[1],parent.Yaw)+new BuildPoint(parent.X,parent.Y,parent.Z);
                    var direction=b-a;var local=child[0]-child[1];
                    if(Math.Abs(direction.Y-local.Y)>.005f||Math.Abs(direction.LengthSquared-local.LengthSquared)>.02f)continue;
                    float yaw=(float)((Math.Atan2(direction.X,direction.Z)-Math.Atan2(local.X,local.Z))*180/Math.PI);yaw=(yaw%360+360)%360;
                    var position=a-BuildPoint.Rotate(child[1],yaw);
                    yield return new BuildingModule{Kind=kind,Tier=tier,Parent=parent.Id,X=position.X,Y=position.Y,Z=position.Z,Yaw=yaw};
                }
                yield break;
            }
            foreach(var s in Sockets(parent))
            {
                var result=new BuildingModule{Kind=kind,Tier=tier,Parent=parent.Id,Yaw=s.Yaw,X=s.Position.X,Y=s.Position.Y,Z=s.Position.Z};bool ok=false;
                if(IsInsert(kind))ok=kind==BuildingKind.Door&&s.Kind==BuildingSocketKind.OpeningDoor||kind==BuildingKind.DoubleDoor&&s.Kind==BuildingSocketKind.OpeningDouble||kind==BuildingKind.WindowBars&&s.Kind==BuildingSocketKind.OpeningWindow;
                else if(s.Kind==BuildingSocketKind.Edge)
                {
                    if(IsDeck(kind)){float offset=IsTriangle(kind)?TriangleDepth/3:1.5f;var delta=BuildPoint.Rotate(new BuildPoint(0,0,offset),s.Yaw);result.X+=delta.X;result.Z+=delta.Z;result.Yaw=s.Yaw;ok=true;}
                    else if(IsWall(kind)||kind==BuildingKind.Railing||kind==BuildingKind.Ladder||kind==BuildingKind.Gable){if(kind==BuildingKind.Ladder){var delta=BuildPoint.Rotate(new BuildPoint(0,0,.22f),s.Yaw);result.X+=delta.X;result.Z+=delta.Z;}ok=true;}
                    else if(kind==BuildingKind.Roof||kind==BuildingKind.TriangleRoof){var delta=BuildPoint.Rotate(new BuildPoint(0,0,kind==BuildingKind.Roof?1.5f:TriangleDepth/3),s.Yaw+180);result.X+=delta.X;result.Z+=delta.Z;result.Yaw=s.Yaw+180;ok=true;}
                    else if(kind==BuildingKind.Stairs||kind==BuildingKind.CornerStairs||kind==BuildingKind.Ramp){var delta=BuildPoint.Rotate(new BuildPoint(0,0,1.5f),s.Yaw+180);result.X+=delta.X;result.Z+=delta.Z;result.Yaw=s.Yaw+180;ok=true;}
                    else if(kind==BuildingKind.Pillar){var delta=BuildPoint.Rotate(new BuildPoint(1.5f,0,0),s.Yaw);result.X+=delta.X;result.Z+=delta.Z;ok=true;}
                }
                else if(s.Kind==BuildingSocketKind.WallTop)
                {
                    if(IsWall(kind)||kind==BuildingKind.Gable){ok=true;}
                    else if(kind==BuildingKind.Floor||kind==BuildingKind.TriangleFloor||kind==BuildingKind.Roof||kind==BuildingKind.TriangleRoof)
                    {var delta=BuildPoint.Rotate(new BuildPoint(0,0,IsTriangle(kind)?TriangleDepth/3:1.5f),s.Yaw+180);result.X+=delta.X;result.Z+=delta.Z;result.Yaw=s.Yaw+180;ok=true;}
                    else if(kind==BuildingKind.Beam){ok=true;}
                }
                else if(s.Kind==BuildingSocketKind.RoofHigh&&kind==BuildingKind.Roof){var delta=BuildPoint.Rotate(new BuildPoint(0,0,1.5f),s.Yaw);result.X+=delta.X;result.Z+=delta.Z;result.Y-=3;result.Yaw=s.Yaw+180;ok=true;}
                else if(s.Kind==BuildingSocketKind.RoofSide&&kind==BuildingKind.Roof){var delta=BuildPoint.Rotate(new BuildPoint(0,0,1.5f),s.Yaw);result.X+=delta.X;result.Z+=delta.Z;result.Yaw=parent.Yaw;ok=true;}
                else if(s.Kind==BuildingSocketKind.PostTop&&kind==BuildingKind.Beam){ok=true;}
                if(ok){result.Yaw=(result.Yaw%360+360)%360;yield return result;}
            }
        }
        public static BuildPoint[][] RoofEdges(BuildingKind kind)
        {
            var v=kind==BuildingKind.Roof?new[]{new BuildPoint(-1.5f,0,-1.5f),new BuildPoint(1.5f,0,-1.5f),new BuildPoint(1.5f,3,1.5f),new BuildPoint(-1.5f,3,1.5f)}:new[]{new BuildPoint(-1.5f,0,-TriangleDepth/3),new BuildPoint(1.5f,0,-TriangleDepth/3),new BuildPoint(0,TriangleDepth,TriangleDepth*2/3)};
            var edges=new BuildPoint[v.Length][];for(int i=0;i<v.Length;i++)edges[i]=new[]{v[i],v[(i+1)%v.Length]};return edges;
        }
        // Four existing 16-byte wire blocks per module; no change to legacy snapshot headers.
        public static WorldBlock[] Encode(BuildingModule[] modules)
        {
            var output=new WorldBlock[modules.Length*4];for(int i=0;i<modules.Length;i++){var m=modules[i];var id=m.Owner.ToByteArray();output[i*4]=W(m.Id,(int)m.Kind,(int)m.Tier,(int)Math.Round(m.Yaw*1000));output[i*4+1]=W((int)Math.Round(m.X*1000),(int)Math.Round(m.Y*1000),(int)Math.Round(m.Z*1000),m.Health);output[i*4+2]=W(BitConverter.ToInt32(id,0),BitConverter.ToInt32(id,4),BitConverter.ToInt32(id,8),BitConverter.ToInt32(id,12));output[i*4+3]=W(m.Parent,m.Open?1:0,0,0);}return output;
        }
        static WorldBlock W(int x,int y,int z,int material)
        {
#if UNITY_5_3_OR_NEWER
            return new WorldBlock{X=x,Y=y,Z=z,Material=material};
#else
            return new WorldBlock(x,y,z,material);
#endif
        }
        public static BuildingModule[] Decode(WorldBlock[] blocks)
        {
            if(blocks==null)return Array.Empty<BuildingModule>();if(blocks.Length%4!=0)throw new ArgumentException("Invalid module snapshot");var modules=new BuildingModule[blocks.Length/4];
            for(int i=0;i<modules.Length;i++){var a=blocks[i*4];var b=blocks[i*4+1];var c=blocks[i*4+2];var d=blocks[i*4+3];var bytes=new byte[16];Array.Copy(BitConverter.GetBytes(c.X),0,bytes,0,4);Array.Copy(BitConverter.GetBytes(c.Y),0,bytes,4,4);Array.Copy(BitConverter.GetBytes(c.Z),0,bytes,8,4);Array.Copy(BitConverter.GetBytes(c.Material),0,bytes,12,4);modules[i]=new BuildingModule{Id=a.X,Kind=(BuildingKind)a.Y,Tier=(BuildingTier)a.Z,Yaw=a.Material/1000f,X=b.X/1000f,Y=b.Y/1000f,Z=b.Z/1000f,Health=b.Material,Owner=new Guid(bytes),Parent=d.X,Open=d.Y!=0};}return modules;
        }
    }
}
