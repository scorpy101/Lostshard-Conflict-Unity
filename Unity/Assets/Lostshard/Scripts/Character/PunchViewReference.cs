using System;
using UnityEngine;
namespace Lostshard.UnityGame
{
    public sealed class PunchViewReference:ScriptableObject
    {
        [Serializable]public sealed class Samples{public Vector3[] positions;public Quaternion[] rotations;}
        public Samples[] variants;
        public void Sample(int variant,float phase,out Vector3 position,out Quaternion rotation)
        {
            var sample=variants[variant];var cursor=Mathf.Clamp01(phase)*(sample.positions.Length-1);int first=Mathf.FloorToInt(cursor),last=Mathf.Min(first+1,sample.positions.Length-1);float t=cursor-first;
            position=Vector3.Lerp(sample.positions[first],sample.positions[last],t);rotation=Quaternion.Slerp(sample.rotations[first],sample.rotations[last],t);
        }
    }
}
