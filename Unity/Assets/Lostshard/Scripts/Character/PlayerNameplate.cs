using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class PlayerNameplate : MonoBehaviour
    {
        [SerializeField] private TextMesh label;
        [SerializeField, Range(5, 60)] private float visibleDistance = 28;
        private void OnEnable() => Font.textureRebuilt += RefreshAtlas;
        private void OnDisable() => Font.textureRebuilt -= RefreshAtlas;
        private void RefreshAtlas(Font font)
        {
            if (label != null && label.font == font) label.GetComponent<Renderer>().sharedMaterial.mainTexture = font.material.mainTexture;
        }
        public void Present(string name, Alignment alignment)
        {
            label.text = name ?? "";
            label.color = alignment == Alignment.Outlaw ? new Color(1,.16f,.13f) : alignment == Alignment.Criminal ? new Color(.75f,.77f,.80f) : new Color(.25f,.68f,1);
            label.font.RequestCharactersInTexture(label.text,label.fontSize,label.fontStyle);RefreshAtlas(label.font);
        }
        private void LateUpdate()
        {
            var camera = Camera.main; if (camera == null) return;
            var delta = transform.position - camera.transform.position;
            label.GetComponent<Renderer>().enabled = delta.sqrMagnitude <= visibleDistance * visibleDistance && !string.IsNullOrEmpty(label.text);
            if (delta.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(delta, Vector3.up);
        }
    }
}
