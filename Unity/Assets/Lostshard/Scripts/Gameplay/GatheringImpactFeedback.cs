using System.Collections;
using UnityEngine;

namespace Lostshard.UnityGame
{
    // Local cosmetic feedback only, emitted after an accepted server gathering result.
    public sealed class GatheringImpactFeedback : MonoBehaviour
    {
        Material material;
        public static void Show(RaycastHit hit,bool wood,float delay)
        {
            var root=new GameObject(wood?"Wood impact chips":"Stone impact chips");
            root.transform.position=hit.point+hit.normal*.025f;
            root.AddComponent<GatheringImpactFeedback>().StartCoroutine(root.GetComponent<GatheringImpactFeedback>().Burst(hit.normal,wood,delay));
        }
        IEnumerator Burst(Vector3 normal,bool wood,float delay)
        {
            if(delay>0)yield return new WaitForSeconds(delay);
            var particles=gameObject.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            transform.rotation=Quaternion.LookRotation(normal);
            var main=particles.main;main.loop=false;main.duration=.15f;main.startLifetime=new ParticleSystem.MinMaxCurve(.18f,.4f);main.startSpeed=new ParticleSystem.MinMaxCurve(.35f,1.1f);main.startSize=new ParticleSystem.MinMaxCurve(.02f,.05f);main.gravityModifier=1.5f;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=8;
            var emission=particles.emission;emission.rateOverTime=0;emission.SetBursts(new[]{new ParticleSystem.Burst(0,7)});
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=40;shape.radius=.035f;
            var renderer=particles.GetComponent<ParticleSystemRenderer>();
            var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit")??Shader.Find("Universal Render Pipeline/Unlit");
            material=new Material(shader);material.SetColor("_BaseColor",wood?new Color(.55f,.34f,.16f):new Color(.5f,.53f,.49f));renderer.sharedMaterial=material;
            particles.Play();Destroy(gameObject,.65f);
        }
        void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
