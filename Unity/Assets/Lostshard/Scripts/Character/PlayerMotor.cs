using UnityEngine.InputSystem.Controls;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lostshard.UnityGame
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private float walkingSpeed = 4;
        [SerializeField] private float sprintingSpeed = 6;
        [SerializeField] private float crouchingSpeed = 2;
        [SerializeField] private float standingHeight = 1.55f;
        [SerializeField] private float crouchingHeight = 1.05f;
        [SerializeField] private float jumpHeight = 1.1f;
        [SerializeField] private Vector3 lawfulRespawn=new(21.9208f,3.05f,23.033f);
        [SerializeField] private Vector3 outlawRespawn=new(25,-8.2f,-17);
        [SerializeField] private PlayerCameraRig view;

        private CharacterController body;
        private float verticalSpeed;
        private bool crouched;
        private bool walking, sprinting;
        private bool moonJump;
        [SerializeField,Range(.08f,.3f)] private float hitPushSeconds=.16f;
        private Vector3 hitVelocity;
        private float hitTime;
        private Vector3? appliedHitLanding;

        public float VerticalVelocity => verticalSpeed;
        public float LastJumpVelocity { get; private set; } = 6.55f;
        public uint JumpSequence { get; private set; }

        public PlayerPose ReadPose(int outfit, EquipmentLook held)
        {
            var flags = walking ? 1 : 0;
            if (sprinting) flags |= 2;
            if (!body.isGrounded) flags |= 4;
            if (crouched) flags |= 8;
            var pose = PlayerPose.FromTransform(transform, view != null ? view.AimPitch : 0);
            pose.Outfit = outfit;
            pose.Flags = (byte)flags;
            if ((byte)held <= 15)
                pose.Equipment = (byte)held;
            else
                pose.Held = held;
            return pose;
        }

        public void ApplyPresence(PresenceState state)
        {
            moonJump = state.HasMoonJump;
            if(state.DamageKnockback && state.Relocation is { } push && state.Respawn==RespawnSite.None)
            {
                if(appliedHitLanding is not { } previous || (previous-push).sqrMagnitude>.0001f)
                {
                    appliedHitLanding=push;
                    var delta=push-transform.position;
                    if(delta.magnitude<2.5f){hitTime=hitPushSeconds;hitVelocity=delta/Mathf.Max(.04f,hitPushSeconds);return;}
                }
                else return;
            }
            else appliedHitLanding=null;
            Vector3 destination;
            if(state.Relocation is { } relocation)destination=relocation;
            else if(state.Respawn!=RespawnSite.None)destination=state.Respawn==RespawnSite.Outlaw?outlawRespawn:lawfulRespawn;
            else return;
            hitTime=0;hitVelocity=Vector3.zero;
            body.enabled = false;
            transform.position = destination;
            verticalSpeed = 0;
            body.enabled = true;
        }

        public void SetView(PlayerCameraRig cameraRig) => view = cameraRig;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            SetHeight(standingHeight);
        }

        private void Update()
        {
            // The server selects a collision-checked landing; the controller presents the short push smoothly.
            if(hitTime>0)
            {
                var step=Mathf.Min(Time.deltaTime,hitTime);
                if(body.enabled)body.Move(hitVelocity*step);
                hitTime-=step;
            }
            var keys = Keyboard.current;
            if (keys == null || (Cursor.lockState != CursorLockMode.Locked && !(ModularBuildingController.Instance!=null&&ModularBuildingController.Instance.PickerOpen)) || view == null)
            {
                walking = sprinting = false;
                return;
            }

            var input = new Vector2(
                Pressed(keys.dKey) - Pressed(keys.aKey),
                Pressed(keys.wKey) - Pressed(keys.sKey));
            input = Vector2.ClampMagnitude(input, 1);
            walking = input.sqrMagnitude > 0;
            var delta = Time.deltaTime;
            var wantsCrouch = keys.leftCtrlKey.isPressed;
            if (wantsCrouch != crouched && (wantsCrouch || CanStand()))
            {
                crouched = wantsCrouch;
                SetHeight(crouched ? crouchingHeight : standingHeight);
            }

            const float gravity = -19.5f;
            if (body.isGrounded && verticalSpeed < 0)
                verticalSpeed = -2;
            if (body.isGrounded && !crouched && keys.spaceKey.wasPressedThisFrame)
            {
                verticalSpeed = moonJump ? 9.2f : Mathf.Sqrt(-2 * gravity * jumpHeight);
                LastJumpVelocity=verticalSpeed;JumpSequence++;
            }
            bool climbing=ModularBuildingController.Instance!=null&&ModularBuildingController.Instance.TryClimb(transform.position,out _)&&!keys.spaceKey.isPressed;
            if(climbing){verticalSpeed=input.y*2.2f;input.y=0;}else verticalSpeed += gravity * delta;

            sprinting = walking && !crouched && keys.leftShiftKey.isPressed;
            var speed = crouched ? crouchingSpeed : sprinting ? sprintingSpeed : walkingSpeed;
            var move = (transform.forward * input.y + transform.right * input.x) * (speed * delta);
            var position = transform.position;
            var limit = WorldTerrain.WorldEdge - body.radius - 0.15f;
            move.x = Mathf.Clamp(position.x + move.x, -limit, limit) - position.x;
            move.z = Mathf.Clamp(position.z + move.z, -limit, limit) - position.z;
            move.y = verticalSpeed * delta;
            var result = body.Move(move);
            if ((result & CollisionFlags.Above) != 0 && verticalSpeed > 0)
                verticalSpeed = 0;
        }

        private void SetHeight(float height)
        {
            body.height = height;
            body.center = Vector3.up * (height * 0.5f);
        }

        private bool CanStand()
        {
            var radius = body.radius - 0.035f;
            var from = transform.position + Vector3.up * (crouchingHeight - body.radius);
            var to = transform.position + Vector3.up * (standingHeight - radius);
            foreach (var collider in Physics.OverlapCapsule(from, to, radius, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
                if (!collider.transform.IsChildOf(transform))
                    return false;
            return true;
        }

        private static int Pressed(ButtonControl key) => key.isPressed ? 1 : 0;
    }
}
