using UnityEngine;

namespace Lostshard.UnityGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Renderer))]
    public sealed class TownWaterFlow : MonoBehaviour
    {
        [SerializeField] private float speed = 0.35f;
        private Renderer surface;
        private MaterialPropertyBlock properties;

        private void Awake()
        {
            surface = GetComponent<Renderer>();
            properties = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (surface == null) return;
            surface.GetPropertyBlock(properties);
            properties.SetVector("_BaseMap_ST", new Vector4(1, 1, 0, -Time.time * speed));
            surface.SetPropertyBlock(properties);
        }
    }
}
