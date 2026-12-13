using UnityEngine;
using UnityEngine.InputSystem;

namespace Lostshard.UnityGame
{
    public sealed class PlayerCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private CharacterController body;
        [SerializeField] private Renderer worldAvatar;
        [SerializeField] private float sensitivity = 0.11f;
        [SerializeField] private float distance = 3.6f;

        private float pitch;
        private int mode;

        public float AimPitch => -pitch * Mathf.Deg2Rad;

        public void Configure(Transform target, CharacterController controller, Renderer avatar)
        {
            player = target;
            body = controller;
            worldAvatar = avatar;
        }

        private void Start() => GrabCursor();

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (player == null || keyboard == null || mouse == null)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame)
                ReleaseCursor();
            else if (Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
                GrabCursor();

            if (Cursor.lockState != CursorLockMode.Locked)
                return;
            var look = mouse.delta.ReadValue() * sensitivity;
            player.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -80, 80);
            if (keyboard.f5Key.wasPressedThisFrame)
                mode = (mode + 1) % 3;
        }

        private void LateUpdate()
        {
            if (player == null || body == null)
                return;
            if (worldAvatar != null)
                worldAvatar.enabled = mode != 0;
            var focus = player.position + Vector3.up * (body.height - 0.14f);
            var aim = Quaternion.Euler(pitch, player.eulerAngles.y, 0);
            if (mode == 0)
            {
                transform.SetPositionAndRotation(focus, aim);
                return;
            }

            var direction = aim * (mode == 1 ? Vector3.back : Vector3.forward);
            var range = distance;
            foreach (var hit in Physics.SphereCastAll(focus, 0.15f, direction, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(player))
                    range = Mathf.Min(range, Mathf.Max(0.1f, hit.distance - 0.08f));
            transform.SetPositionAndRotation(focus + direction * range, Quaternion.LookRotation(-direction));
        }

        private static void GrabCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable() => ReleaseCursor();
    }
}
