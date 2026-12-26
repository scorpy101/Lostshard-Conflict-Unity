using UnityEngine;
using UnityEngine.Rendering;

namespace Lostshard.UnityGame
{
    // The server owns reputation; this component only presents the resulting appearance and pose.
    [DefaultExecutionOrder(100)]
    public sealed class SkeletonCharacterVisual : MonoBehaviour
    {
        [SerializeField] private GameObject[] variants;
        [SerializeField] private Animator[] animators;
        [SerializeField] private PlayerCameraRig cameraRig;
        [SerializeField] private CharacterController body;
        [SerializeField] private GameplaySession localSession;
        [SerializeField] private Vector3[] gaitSpeeds;
        [SerializeField] private Vector3 jumpSamples = new(.27f,.44f,.63f);
        [SerializeField, Range(.04f,.4f)] private float facingTurnSeconds=.12f;
        [SerializeField] private float punchSeconds=.36f;
        [SerializeField] private bool useToolActions;
        private float actionSeconds;
        public string CurrentAction { get; private set; } = "Punch";
        public float ActionPhase=>Mathf.Clamp01((Time.time-swingAt)/Mathf.Max(.01f,actionSeconds));
        [SerializeField, Range(.05f,.3f)] private float fallingGraceSeconds=.16f;
        private float facingAngle,facingVelocity;
        private Vector3 remoteVelocity,lastRemotePosition;
        private PlayerMotor motor;
        private uint jumpSequence;
        private bool airborne, touchedGround;
        private float launchVelocity=6.55f,remoteVerticalVelocity,lastRemoteTime,lastRemoteY;
        private Renderer[][] skins;
        private SkeletonHeadFlame[] flames;
        private int current = -1;
        private float remoteSpeed;
        private EquipmentLook remoteHeld;
        private bool remoteGrounded = true, remoteDown, remoteCrouched;
        private Vector3[] originalScales;
        private float swingAt = -10;
        private float lastGroundedAt;
        public bool MovingBackward { get; private set; }
        public bool VisuallyGrounded => !airborne;
        public float FacingYaw => facingAngle;
        public EquipmentLook HeldItem => localSession!=null?localSession.HeldItem:remoteHeld;
        public bool IsLocal => localSession!=null;
        public bool WorldVisible => cameraRig==null||cameraRig.ShowWorldAvatar;
        public int CurrentVariant => current;
        public Animator ActiveAnimator => current >= 0 ? animators[current] : null;
        public Animator AnimatorForVariant(int index)=>animators[index];
        public float PunchWeight => Mathf.Clamp01((Time.time-swingAt)/.055f)*Mathf.Clamp01(((actionSeconds>0?actionSeconds:punchSeconds)-(Time.time-swingAt))/.12f);
        public void ConfigureLocal(GameplaySession session, CharacterController controller, PlayerCameraRig rig)
        { localSession = session; body = controller; cameraRig = rig; motor=controller!=null?controller.GetComponent<PlayerMotor>():null; }
        private void Awake()
        {
            skins = new Renderer[variants.Length][]; flames = new SkeletonHeadFlame[variants.Length]; originalScales = new Vector3[variants.Length];
            for (var i = 0; i < variants.Length; i++)
            {
                skins[i] = variants[i].GetComponentsInChildren<SkinnedMeshRenderer>(true);
                flames[i] = variants[i].GetComponentInChildren<SkeletonHeadFlame>(true);
                originalScales[i] = animators[i].transform.localScale;
            }
            motor=body!=null?body.GetComponent<PlayerMotor>():null;
            SetVariant(0);
        }
        public void PresentRemote(RemotePose pose)
        {
            SetVariant(Mathf.Clamp(pose.Pose.Outfit, 0, 2));
            remoteSpeed = (pose.Pose.Flags & 1) == 0 ? 0 : (pose.Pose.Flags & 2) != 0 ? 6 : 4;
            remoteCrouched = (pose.Pose.Flags & 8) != 0;
            remoteHeld=pose.Pose.Held!=EquipmentLook.Empty?pose.Pose.Held:(EquipmentLook)(pose.Pose.Equipment&15);
            if (remoteCrouched) remoteSpeed = Mathf.Min(remoteSpeed, 2);
            var now=Time.unscaledTime;
            var point=new Vector3(pose.Pose.X,pose.Pose.Y,pose.Pose.Z);
            if(lastRemoteTime>0 && now-lastRemoteTime>.02f)
            {
                remoteVelocity=(point-lastRemotePosition)/Mathf.Max(.05f,now-lastRemoteTime);
                remoteVerticalVelocity=remoteVelocity.y;
            }
            lastRemotePosition=point;
            lastRemoteTime=now;lastRemoteY=pose.Pose.Y;
            remoteGrounded = (pose.Pose.Flags & 4) == 0; remoteDown = pose.Down;
        }
        public void Swing()
        {
            if(Time.time-swingAt < actionSeconds*.8f)return;
            swingAt=Time.time;
            CurrentAction = useToolActions ? HeldItem switch
            {
                EquipmentLook.WoodenSword or EquipmentLook.StoneSword => "Sword",
                EquipmentLook.WoodenAxe or EquipmentLook.StoneAxe => "Chop",
                EquipmentLook.WoodenPick or EquipmentLook.StonePick or EquipmentLook.CopperPick => "Mine",
                _ => "Punch"
            } : "Punch";
            actionSeconds=useToolActions?(CurrentAction=="Punch"?.48f:CurrentAction=="Sword"?.68f:.8f):punchSeconds;
            if(ActiveAnimator!=null && ActiveAnimator.layerCount>1)ActiveAnimator.Play(CurrentAction,1,0);
            var posture=ActiveAnimator!=null?ActiveAnimator.GetLayerIndex("Punch posture"):-1;
            if(posture>=0&&CurrentAction=="Punch")ActiveAnimator.Play("Running upper body",posture,0);
        }
        public void SetVariant(int value)
        {
            value = Mathf.Clamp(value, 0, variants.Length - 1);
            if (current == value) return;
            current = value;
            for (var i = 0; i < variants.Length; i++) variants[i].SetActive(i == current);
        }
        private void Update()
        {
            if (localSession != null)
            {
                var s = localSession.State;
                SetVariant(s != null && s.Alignment == Alignment.Outlaw ? 2 : s != null && s.Murders >= 5 ? 1 : 0);
            }
            if (current < 0) return;
            var speed = body != null ? new Vector2(body.velocity.x, body.velocity.z).magnitude : remoteSpeed;
            var grounded = body != null ? body.isGrounded : remoteGrounded;
            var crouched = body != null ? body.height < 1.3f : remoteCrouched;
            var animator = animators[current];
            var grip=animator.GetLayerIndex("Held fingers");
            if(grip>=0)animator.SetLayerWeight(grip,SkeletonHeldItems.IsActionable(HeldItem)?1:IsLocal&&BuildingPlanController.Instance!=null&&BuildingPlanController.Instance.PlanActive?.7f:0);
            if(animator.layerCount>1)
            {
                animator.SetLayerWeight(1,PunchWeight);
            }
            var punchPosture=animator.GetLayerIndex("Punch posture");
            if(punchPosture>=0)animator.SetLayerWeight(punchPosture,CurrentAction=="Punch"?PunchWeight:0);
            animator.SetFloat("Speed", remoteDown ? 0 : speed, .06f, Time.deltaTime);
            var reference=gaitSpeeds!=null&&gaitSpeeds.Length>current?gaitSpeeds[current].z:3.5f;
            animator.SetFloat("GaitRate",speed>reference?speed/Mathf.Max(.1f,reference):1);
            if(grounded){touchedGround=true;lastGroundedAt=Time.time;}
            if(motor!=null && motor.JumpSequence!=jumpSequence){jumpSequence=motor.JumpSequence;launchVelocity=motor.LastJumpVelocity;airborne=true;}
            var velocity=motor!=null?motor.VerticalVelocity:remoteVerticalVelocity;
            // A descending stair can lose contact for a frame. Only an actual jump or sustained fall changes pose.
            if(!grounded && touchedGround && Time.time-lastGroundedAt>fallingGraceSeconds && velocity < -2.5f)airborne=true;
            if(airborne)
            {
                var phase=Mathf.Clamp01(.5f-velocity/(2*Mathf.Max(1,launchVelocity)));
                var sample=phase<.5f?Mathf.Lerp(jumpSamples.x,jumpSamples.y,phase*2):Mathf.Lerp(jumpSamples.y,jumpSamples.z,(phase-.5f)*2);
                animator.SetFloat("JumpPhase",grounded?jumpSamples.z:sample);
                if(grounded)airborne=false;
            }
            animator.SetBool("Grounded",!airborne);
            animator.transform.localScale = Vector3.Scale(originalScales[current], new Vector3(1, crouched && !useToolActions ? .72f : 1, 1));
            var movement=body!=null?body.velocity:remoteVelocity;movement.y=0;
            var target=0f;
            MovingBackward=false;
            if(movement.sqrMagnitude>.03f)
            {
                var local=transform.InverseTransformDirection(movement);
                MovingBackward=local.z < -.1f;
                // Keep the chest in the aim-facing hemisphere. S+D is reverse W+A, never a 180-degree turn.
                if(MovingBackward)local=-local;
                target=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
            }
            animator.SetFloat("Backward",MovingBackward?1:0,.08f,Time.deltaTime);
            // Strikes face the aiming direction; movement facing never changes the camera or server aim.
            if(Time.time-swingAt<actionSeconds)target=0;
            facingAngle=Mathf.SmoothDampAngle(facingAngle,target,ref facingVelocity,facingTurnSeconds);
            if(useToolActions)
            {
                animator.SetBool("Crouched",crouched);
                var direction=Quaternion.Euler(0,-facingAngle,0)*transform.InverseTransformDirection(movement);
                direction=Vector3.ClampMagnitude(direction/2,1);
                animator.SetFloat("CrouchX",direction.x,.08f,Time.deltaTime);
                animator.SetFloat("CrouchZ",direction.z,.08f,Time.deltaTime);
            }
            variants[current].transform.localRotation = Quaternion.Euler(0,facingAngle,remoteDown ? 78 : 0);
            var visible = cameraRig == null || cameraRig.ShowWorldAvatar;
            foreach (var skin in skins[current]) skin.shadowCastingMode = visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            if (flames[current] != null) flames[current].SetVisible(visible && !remoteDown);
        }
    }
}
