#nullable enable
using System;
using System.IO;
using System.Collections.Generic;
#if UNITY_5_3_OR_NEWER
namespace Lostshard.UnityGame
#else
namespace Lostshard.Protocol
#endif
{
    // Exported from saved imported-prefab instances. One identity and hit box on both peers.
    [Serializable] public sealed class RockDeposit
    {
        public int Index, Kind, Variant;
        public bool Authored;
        public float X,Y,Z,Yaw,Scale,MinX,MinY,MinZ,MaxX,MaxY,MaxZ;
        public float RayDistance(float x,float y,float z,float dx,float dy,float dz,float reach)
        {
            Local(ref x,ref y,ref z);float angle=-Yaw*(float)Math.PI/180,c=(float)Math.Cos(angle),s=(float)Math.Sin(angle),old=dx;
            dx=(dx*c+dz*s)/Scale;dz=(-old*s+dz*c)/Scale;dy/=Scale;
            float near=.01f,far=reach;
            if(!Slab(x,dx,MinX,MaxX,ref near,ref far)||!Slab(y,dy,MinY,MaxY,ref near,ref far)||!Slab(z,dz,MinZ,MaxZ,ref near,ref far))return float.PositiveInfinity;
            return near;
        }
        private static bool Slab(float p,float d,float min,float max,ref float near,ref float far)
        {
            if(Math.Abs(d)<.00001f)return p>=min&&p<=max;
            float a=(min-p)/d,b=(max-p)/d;near=Math.Max(near,Math.Min(a,b));far=Math.Min(far,Math.Max(a,b));return near<=far;
        }
        private void Local(ref float x,ref float y,ref float z)
        {
            x-=X;y=(y-Y)/Scale;z-=Z;float angle=-Yaw*(float)Math.PI/180,c=(float)Math.Cos(angle),s=(float)Math.Sin(angle),old=x;
            x=(x*c+z*s)/Scale;z=(-old*s+z*c)/Scale;
        }
        public bool Contains(float x,float y,float z,float margin=0){Local(ref x,ref y,ref z);return x>=MinX-margin&&x<=MaxX+margin&&y>=MinY&&y<=MaxY&&z>=MinZ-margin&&z<=MaxZ+margin;}
    }
    public static class RockField
    {
        public const int Capacity=2048;
        public static readonly RockDeposit[] Deposits=Load();
        private static readonly Dictionary<int,RockDeposit> byId=Index();
        public static RockDeposit? Find(int id)=>byId.TryGetValue(id,out var value)?value:null;
        private static Dictionary<int,RockDeposit> Index(){var result=new Dictionary<int,RockDeposit>();foreach(var d in Deposits)result.Add(d.Index,d);return result;}
        private static RockDeposit[] Load()
        {
#if UNITY_5_3_OR_NEWER
            var asset=UnityEngine.Resources.Load<UnityEngine.TextAsset>("RockField");
            if(asset==null)return Array.Empty<RockDeposit>();
            using(var stream=new MemoryStream(asset.bytes))
#else
            using(var stream=typeof(RockField).Assembly.GetManifestResourceStream("Lostshard.Landmarks.rock-field"))
#endif
            {
                if(stream==null)throw new InvalidDataException("Rock field is missing.");
                using(var r=new BinaryReader(stream))
                {
                    if(r.ReadInt32()!=0x314B4352)throw new InvalidDataException("Rock field header.");
                    int count=r.ReadInt32();if(count<0||count>Capacity)throw new InvalidDataException("Rock field count.");
                    var result=new RockDeposit[count];
                    for(int i=0;i<count;i++)result[i]=new RockDeposit{Index=r.ReadInt32(),Kind=r.ReadInt32(),Variant=r.ReadInt32(),Authored=r.ReadBoolean(),X=r.ReadSingle(),Y=r.ReadSingle(),Z=r.ReadSingle(),Yaw=r.ReadSingle(),Scale=r.ReadSingle(),MinX=r.ReadSingle(),MinY=r.ReadSingle(),MinZ=r.ReadSingle(),MaxX=r.ReadSingle(),MaxY=r.ReadSingle(),MaxZ=r.ReadSingle()};
                    return result;
                }
            }
        }
    }
}
