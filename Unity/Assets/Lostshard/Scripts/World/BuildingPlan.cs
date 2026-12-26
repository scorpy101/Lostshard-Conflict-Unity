using System;
using System.Collections.Generic;
#if UNITY_5_3_OR_NEWER
namespace Lostshard.UnityGame
#else
namespace Lostshard.Protocol
#endif
{
    // Canonical definition; Unity mirror is checked byte-for-byte by the smoke test.
    public static class BuildingPlan
    {
        public const int Foundation=0,Wall=1,Doorway=2,Window=3,Roof=4,Stairs=5,Door=6,Floor=7;
        public static readonly string[] Names={"Foundation","Wall","Doorway","Window wall","Roof slope","Stairs","Crafted door","Floor / ceiling"};
        public static int Encode(int piece,int rotation,int material)=>piece+rotation*16+material*64;
        public static bool Valid(int encoded)=>encoded>=0&&encoded<192&&(encoded&15)<Names.Length;
        public static bool IsWindow(int material)=>material>=13&&material<=17;
        public static bool IsSlope(int material)=>material>=20&&material<=27;
        public static bool IsStair(int material)=>material>=24&&material<=27;
        public static float Surface(int material,float x,float z)
        {
            float t=(material%4) switch {0=>z,1=>1-x,2=>1-z,_=>x};t=Math.Max(0,Math.Min(1,t));
            return IsStair(material)?Math.Min(1,(float)Math.Ceiling(Math.Max(.001f,t)*3)/3):t;
        }
        public static WorldBlock[] Cells(WorldBlock origin)
        {
            if(!Valid(origin.Material))return Array.Empty<WorldBlock>();
            int piece=origin.Material&15,rotation=(origin.Material/16)%4,material=origin.Material/64;
            var result=new List<WorldBlock>();
            void Add(int x,int y,int z,int m)
            {
                int xx=rotation switch{1=>2-z,2=>2-x,3=>z,_=>x};int zz=rotation switch{1=>x,2=>2-z,3=>2-x,_=>z};
                result.Add(new WorldBlock{X=origin.X+xx,Y=origin.Y+y,Z=origin.Z+zz,Material=m});
            }
            if(piece==Foundation||piece==Floor)for(int x=0;x<3;x++)for(int z=0;z<3;z++)Add(x,0,z,material);
            else if(piece==Roof||piece==Stairs)for(int x=0;x<3;x++)for(int z=0;z<(piece==Stairs?4:3);z++)Add(x,z,z,(piece==Stairs?24:20)+rotation);
            else if(piece==Door)for(int y=0;y<3;y++)Add(1,y,0,40+(rotation%2)+y*4);
            else for(int x=0;x<3;x++)for(int y=0;y<4;y++)
            {
                if(piece==Doorway&&x==1&&y<3)continue;
                Add(x,y,0,piece==Window&&x==1&&(y==1||y==2)?14+rotation:material);
            }
            return result.ToArray();
        }
    }
}
