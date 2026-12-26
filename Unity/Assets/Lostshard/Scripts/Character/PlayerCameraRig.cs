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
        [SerializeField,Range(55,100)] private float fieldOfView=75;
        public const string FovPreference="lostshard.camera.fov";
        public float FieldOfView=>GetComponent<Camera>().fieldOfView;
        public void SetFieldOfView(float value)
        {
            if(float.IsNaN(value)||float.IsInfinity(value))value=75;
            fieldOfView=Mathf.Clamp(value,55,100);GetComponent<Camera>().fieldOfView=fieldOfView;PlayerPrefs.SetFloat(FovPreference,fieldOfView);
        }

        private float pitch;
        [SerializeField,Range(0,2)] private float damageKickDegrees=.7f;
        [SerializeField,Range(.1f,.5f)] private float damageKickSeconds=.24f;
        private float damageKickAt=-10,damageStrength;
        public void DamageKick(float strength){damageKickAt=Time.unscaledTime;damageStrength=Mathf.Clamp01(strength);}
        private Quaternion DamageRotation()
        {
            var t=(Time.unscaledTime-damageKickAt)/Mathf.Max(.01f,damageKickSeconds);
            if(t>=1||t<0)return Quaternion.identity;
            var pulse=Mathf.Sin(t*Mathf.PI)*(1-t)*damageStrength*damageKickDegrees;
            return Quaternion.Euler(-pulse,0,pulse*.55f*Mathf.Cos(t*Mathf.PI*3));
        }
        private int mode;
		private bool uiMode;
		private int uiChangedFrame = -1;

        public float AimPitch => -pitch * Mathf.Deg2Rad;
        public bool ShowWorldAvatar => mode != 0;

        public void Configure(Transform target, CharacterController controller, Renderer avatar)
        {
            player = target;
            body = controller;
            worldAvatar = avatar;
        }

        private void Awake()=>SetFieldOfView(PlayerPrefs.GetFloat(FovPreference,fieldOfView));
        private void Start()=>GrabCursor();

		public void SetUiMode(bool enabled)
		{
			uiMode = enabled;
			uiChangedFrame = Time.frameCount;

			if (enabled)
				ReleaseCursor();
			else
				GrabCursor();
		}

		private void Update()
		{
			if (uiMode || uiChangedFrame == Time.frameCount)
				return;

			var keyboard = Keyboard.current;
			var mouse = Mouse.current;

			if (player == null || keyboard == null || mouse == null)
				return;

			if (keyboard.escapeKey.wasPressedThisFrame)
				ReleaseCursor();
			else if (Cursor.lockState != CursorLockMode.Locked
					 && mouse.leftButton.wasPressedThisFrame)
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
                transform.SetPositionAndRotation(focus, aim*DamageRotation());
                return;
            }

            var direction = aim * (mode == 1 ? Vector3.back : Vector3.forward);
            var range = distance;
            foreach (var hit in Physics.SphereCastAll(focus, 0.15f, direction, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(player))
                    range = Mathf.Min(range, Mathf.Max(0.1f, hit.distance - 0.08f));
            transform.SetPositionAndRotation(focus + direction * range, Quaternion.LookRotation(-direction)*DamageRotation());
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
