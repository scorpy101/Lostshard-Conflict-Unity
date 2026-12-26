using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class AnimatedFlame : MonoBehaviour
    {
        private Vector3 baseScale;
        private Quaternion baseRotation;
        private Light glow;

        private void Awake()
        {
            baseScale = transform.localScale;
            baseRotation = transform.localRotation;
            glow = GetComponentInChildren<Light>();
        }

        private void Update()
        {
            var t = Time.time * 8 + GetInstanceID() * 0.13f;
            transform.localScale = Vector3.Scale(baseScale, new Vector3(
                1 + 0.06f * Mathf.Sin(t), 1 + 0.12f * Mathf.Sin(t * 1.7f), 1 + 0.06f * Mathf.Cos(t)));
            transform.localRotation = baseRotation * Quaternion.Euler(0, 0, 5 * Mathf.Sin(t * 0.7f));
            if (glow != null) glow.intensity = 2.5f + 0.35f * Mathf.Sin(t);
        }
    }
}
