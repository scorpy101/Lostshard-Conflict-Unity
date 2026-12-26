using System;
using System.Collections.Generic;
#if UNITY_5_3_OR_NEWER
namespace Lostshard.UnityGame
#else
namespace Lostshard.Protocol
#endif
{
    [Serializable] public sealed class TerrainGrade
    {
        public int X {get;set;}
        public int Z {get;set;}
        public float Height {get;set;}
    }
    public static class TerrainGrading
    {
        public const float HalfWidth=2.25f,Feather=1.5f,Extent=HalfWidth+Feather,MaxChange=1.5f;
        public const int MaxPatches=512;
        public static double Height(double x,double z,IReadOnlyList<TerrainGrade> grades,Func<double,double,double> natural)
        {
            if(grades.Count==0)return natural(x,z);
            const double step=.75;int cx=(int)Math.Floor(x/step),cz=(int)Math.Floor(z/step);double u=x/step-cx,v=z/step-cz;
            double Vertex(int a,int b)
            {
                double px=a*step,pz=b*step,h=natural(px,pz);
                foreach(var g in grades){double edge=Math.Max(Math.Abs(px-g.X*step),Math.Abs(pz-g.Z*step));double t=Math.Max(0,Math.Min(1,(Extent-edge)/Feather));h+=(g.Height-h)*t;}
                return h;
            }
            double first=Vertex(cx,cz),last=Vertex(cx+1,cz+1);
            return u>=v?first*(1-u)+Vertex(cx+1,cz)*(u-v)+last*v:first*(1-v)+last*u+Vertex(cx,cz+1)*(v-u);
        }
    }
}
