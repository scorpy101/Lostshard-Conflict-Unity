using System;
using UnityEngine;

namespace Lostshard.UnityGame
{
    internal static class AimTargeting
    {
        // Looking down can put the camera ray through our own capsule. It must not mask a tree or rock.
        public static bool TryHit(Camera camera,Transform player,float range,out RaycastHit hit,QueryTriggerInteraction triggers=QueryTriggerInteraction.Ignore)
        {
            hit=default;if(camera==null)return false;
            var hits=Physics.RaycastAll(camera.transform.position,camera.transform.forward,range,Physics.DefaultRaycastLayers,triggers);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var candidate in hits)
            {
                if(player!=null&&candidate.collider.transform.IsChildOf(player))continue;
                hit=candidate;return true;
            }
            return false;
        }
    }
}
