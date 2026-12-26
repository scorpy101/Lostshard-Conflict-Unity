using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    // The static stand-in remains available until a rigged character is assigned.
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypeAvatarMotion : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [Header("Optional character model")]
        [SerializeField] private GameObject modelPrefab;
        [SerializeField] private RuntimeAnimatorController animatorController;
        [SerializeField] private Vector3 modelOffset;
        [SerializeField] private Vector3 modelRotation;
        [SerializeField] private Vector3 modelScale = Vector3.one;

        private CharacterController body;
        private PlayerCameraRig cameraRig;
        private Animator animator;
        private Renderer[] modelRenderers;
        private readonly HashSet<int> parameters = new();
        private Vector3 origin;
        private Quaternion rotation;
        private float phase;

        public void Configure(Transform avatar)
        {
            visual = avatar;
            if (visual != null) { origin = visual.localPosition; rotation = visual.localRotation; }
        }

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            cameraRig = Camera.main != null ? Camera.main.GetComponent<PlayerCameraRig>() : null;
            Configure(visual);
            if (modelPrefab == null) return;
            var model = Instantiate(modelPrefab, transform);
            model.name = "Character Visual";
            model.transform.localPosition = modelOffset;
            model.transform.localRotation = Quaternion.Euler(modelRotation);
            model.transform.localScale = modelScale;
            if (visual != null) visual.gameObject.SetActive(false);
            modelRenderers = model.GetComponentsInChildren<Renderer>(true);
            animator = model.GetComponentInChildren<Animator>();
            if (animator == null && animatorController != null) animator = model.AddComponent<Animator>();
            if (animator == null) return;
            if (animatorController != null) animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            foreach (var parameter in animator.parameters) parameters.Add(parameter.nameHash);
        }

        private void LateUpdate()
        {
            if (body == null) return;
            var speed = new Vector2(body.velocity.x, body.velocity.z).magnitude;
            if (modelRenderers != null)
            {
                var visible = cameraRig == null || cameraRig.ShowWorldAvatar;
                foreach (var renderer in modelRenderers) if (renderer != null) renderer.enabled = visible;
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    SetFloat("Speed", speed);
                    SetFloat("VerticalSpeed", body.velocity.y);
                    SetBool("Grounded", body.isGrounded);
                    SetBool("Moving", speed > 0.1f);
                }
                return;
            }
            if (visual == null) return;
            var amount = Mathf.Clamp01(speed / 4f);
            phase += Time.deltaTime * Mathf.Lerp(2f, 10f, amount);
            visual.localPosition = origin + Vector3.up * (Mathf.Sin(phase * 2) * 0.025f * amount);
            visual.localRotation = rotation * Quaternion.Euler(5f * amount, 0, Mathf.Sin(phase) * 3f * amount);
        }

        private void SetFloat(string name, float value)
        {
            var hash = Animator.StringToHash(name);
            if (parameters.Contains(hash)) animator.SetFloat(hash, value, 0.12f, Time.deltaTime);
        }

        private void SetBool(string name, bool value)
        {
            var hash = Animator.StringToHash(name);
            if (parameters.Contains(hash)) animator.SetBool(hash, value);
        }
    }
}
