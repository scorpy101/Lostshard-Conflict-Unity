using UnityEngine;

namespace Lostshard.UnityGame
{
    // The desktop character meshes have no skeleton. Blend vertices into a small
    // runtime rig using the same joint regions as the desktop character animator.
    public sealed class LostshardCharacterVisual : MonoBehaviour
    {
        [SerializeField] private PlayerCameraRig cameraRig;
        [SerializeField] private CharacterController controller;
        [SerializeField] private int species;
        [SerializeField] private GameplaySession localSession;
        private Transform root;
        private Transform[] bones;
        private SkinnedMeshRenderer skin;
        private Mesh mesh;
        private float phase;

        public void SetSpecies(int value)
        {
            value = Mathf.Clamp(value, 0, 3);
            if (species == value) return;
            species = value;
            if (root != null) { Destroy(root.gameObject); root = null; }
            if (mesh != null) { Destroy(mesh); mesh = null; }
            Build();
        }

        private void Start() { if (root == null) Build(); }

        private void Build()
        {
            var source = Resources.Load<TextAsset>("StandaloneDistricts/avatar_" + species);
            if (source == null) return;
            var data = AuthoredMesh.Read(source);
            mesh = data.mesh;
            var bounds = mesh.bounds;
            var height = bounds.size.y;
            var profiles = new Vector4[] {
                new(0.48f,0.43f,0.20f,0.11f), new(0.41f,0.35f,0.17f,0.10f),
                new(0.46f,0.43f,0.22f,0.14f), new(0.46f,0.43f,0.21f,0.13f) };
            var p = profiles[species];
            var go = new GameObject("Lostshard character");
            root = go.transform;
            root.SetParent(transform, false);
            // Keep each imported species aligned with the playtest controller height.
            var targetHeight = controller != null ? controller.height : 1.55f;
            root.localScale = Vector3.one * (targetHeight / Mathf.Max(height, 0.01f));
            skin = go.AddComponent<SkinnedMeshRenderer>();
            bones = new Transform[6];
            bones[0] = root;
            Joint(1, "Head", new Vector3(0, p.x * height, 0));
            Joint(2, "Right arm", new Vector3(-p.z * height, p.y * height, 0));
            Joint(3, "Left arm", new Vector3(p.z * height, p.y * height, 0));
            Joint(4, "Right leg", new Vector3(-0.10f * height, 0.20f * height, 0));
            Joint(5, "Left leg", new Vector3(0.10f * height, 0.20f * height, 0));
            var points = mesh.vertices;
            var weights = new BoneWeight[points.Length];
            for (var i = 0; i < points.Length; i++)
            {
                var v = points[i];
                var x = Mathf.Abs(v.x) / height;
                var y = v.y / height;
                var head = Ramp(y, p.x - 0.02f, p.x + 0.07f);
                var shoulder = Ramp(y, p.y - 0.14f, p.y);
                var arm = Ramp(x, p.w - 0.02f + (1 - shoulder) * 0.035f, p.z + (1 - shoulder) * 0.035f) *
                    Ramp(y, 0.09f, 0.175f) * (1 - head);
                var leg = species == 3 ? 0 : (1 - Ramp(y, 0.14f, 0.27f)) * Ramp(x, 0.012f, 0.095f);
                var joint = head > 0.5f ? 1 : arm > 0.045f ? (v.x < 0 ? 2 : 3) : (v.x < 0 ? 4 : 5);
                var weight = joint == 1 ? head : joint == 2 || joint == 3 ? arm : leg;
                weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 - weight, boneIndex1 = joint, weight1 = weight };
            }
            var bind = new Matrix4x4[bones.Length];
            for (var i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;
            mesh.boneWeights = weights;
            mesh.bindposes = bind;
            skin.sharedMesh = mesh;
            skin.sharedMaterials = data.materials;
            skin.bones = bones;
            skin.rootBone = root;
            skin.localBounds = new Bounds(bounds.center, bounds.size + Vector3.one);
        }

        private void Joint(int i, string name, Vector3 pivot)
        {
            bones[i] = new GameObject(name).transform;
            bones[i].SetParent(root, false);
            bones[i].localPosition = pivot;
        }

        private static float Ramp(float x, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        private void LateUpdate()
        {
            if (localSession != null && localSession.Connected) SetSpecies(localSession.Outfit / 6328125);
            if (skin == null) return;
            skin.enabled = cameraRig == null || cameraRig.ShowWorldAvatar;
            if (!skin.enabled) return;
            var speed = controller != null ? new Vector2(controller.velocity.x, controller.velocity.z).magnitude : 0;
            var gait = Mathf.Clamp01(speed / 4);
            phase += Time.deltaTime * speed * 7.2f;
            var stride = Mathf.Sin(phase) * 32 * gait;
            bones[1].localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.6f) * 2, 0, Mathf.Sin(Time.time * 1.4f) * 2);
            bones[2].localRotation = Quaternion.Euler(stride, 0, 0);
            bones[3].localRotation = Quaternion.Euler(-stride, 0, 0);
            bones[4].localRotation = Quaternion.Euler(-stride, 0, 0);
            bones[5].localRotation = Quaternion.Euler(stride, 0, 0);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
