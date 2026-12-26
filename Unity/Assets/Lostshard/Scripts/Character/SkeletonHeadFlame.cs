using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class SkeletonHeadFlame : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private float headOffset = .24f;
        [SerializeField] private Light glow;
        [SerializeField, Range(0, 3)] private float brightness = .65f;
        private ParticleSystemRenderer[] particles;
        private void Awake() => particles = GetComponentsInChildren<ParticleSystemRenderer>(true);
        public void SetVisible(bool visible)
        {
            if (particles == null) particles = GetComponentsInChildren<ParticleSystemRenderer>(true);
            foreach (var renderer in particles) renderer.enabled = visible;
        }
        private void LateUpdate()
        {
            if (head != null) transform.SetPositionAndRotation(head.position + Vector3.up * headOffset, Quaternion.identity);
            if (glow != null) glow.intensity = brightness * (.90f + .08f * Mathf.Sin(Time.time * 12.7f) + .05f * Mathf.Sin(Time.time * 21.3f));
        }
    }
}
