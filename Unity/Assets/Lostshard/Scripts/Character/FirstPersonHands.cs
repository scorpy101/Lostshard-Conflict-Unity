using System;
using UnityEngine;

namespace Lostshard.UnityGame
{
    // Separate arm geometry, same animated bone poses. No independent locomotion clock or fake bob.
    [DefaultExecutionOrder(200)]
    public sealed class FirstPersonHands : MonoBehaviour
    {
        [Serializable] public sealed class ArmPose
        {
            public GameObject root;
            public Animator viewAnimator;
            public Quaternion viewRotation=Quaternion.identity;
            public Transform[] bones;
            public string[] paths;
            public int[] jabBoneIndices;
            public Vector3[] jabLocalPositions;
            public Quaternion[] jabLocalRotations;
            public Quaternion jabForearmRotation = Quaternion.identity;
            [NonSerialized] public Transform[] source;
            [NonSerialized] public Transform rightHand;
            [NonSerialized] public Transform rightKnuckle;
            [NonSerialized] public Transform leftHand, rightForearm, rightThumb;
            [NonSerialized] public SkinnedMeshRenderer[] renderers;
            [NonSerialized] public Vector3[] restLocalPositions;
            [NonSerialized] public Quaternion[] restLocalRotations;
            [NonSerialized] public Vector3 restKnuckle;
            [NonSerialized] public Quaternion restForearmRotation;
            [NonSerialized] public bool hasRest;
        }
        [SerializeField] private Transform hand;
        [SerializeField] private PlayerCameraRig cameraRig;
        [SerializeField] private GameplaySession session;
        [SerializeField] private ArmPose[] poses;
        [SerializeField] private Vector3 viewOffset=new(0,.45f,.35f);
        [SerializeField] private PunchViewReference punchViewReference;
        [SerializeField] private Vector2 punchAimOffset = Vector2.zero;
        [SerializeField] private Vector3 jabChamber = new(.24f, -.16f, .26f);
        [SerializeField] private Vector3 jabContact = new(0, 0, .5f);
        [SerializeField] private AnimationCurve jabExtension = new(new Keyframe(0,0),new Keyframe(.16f,0),new Keyframe(.38f,1),new Keyframe(.48f,1),new Keyframe(.8f,0),new Keyframe(1,0));
        private float jumpCenterWeight;
        private SkeletonCharacterVisual skeleton;
        public Transform RightHand => skeleton!=null&&poses!=null?poses[skeleton.CurrentVariant].rightHand:null;
        public void Swing() { if(skeleton!=null)skeleton.Swing(); }
        private void Awake() => BindSkeleton();
        private bool BindSkeleton()
        {
            skeleton=session!=null&&session.Player!=null?session.Player.GetComponentInChildren<SkeletonCharacterVisual>(true):null;
            if(skeleton==null||poses==null)return false;
            for(int i=0;i<poses.Length;i++)
            {
                var pose=poses[i];var model=skeleton.AnimatorForVariant(i).transform;
                pose.source=new Transform[pose.paths.Length];
                for(int b=0;b<pose.paths.Length;b++)pose.source[b]=model.Find(pose.paths[b]);
                var index=Array.IndexOf(pose.source,skeleton.AnimatorForVariant(i).GetBoneTransform(HumanBodyBones.RightHand));
                if(index>=0)pose.rightHand=pose.bones[index];
                var knuckle=Array.IndexOf(pose.source,skeleton.AnimatorForVariant(i).GetBoneTransform(HumanBodyBones.RightMiddleProximal));
                if(knuckle>=0)pose.rightKnuckle=pose.bones[knuckle];
                Transform ViewBone(HumanBodyBones bone)
                {
                    int at=Array.IndexOf(pose.source,skeleton.AnimatorForVariant(i).GetBoneTransform(bone));
                    return at>=0?pose.bones[at]:null;
                }
                pose.leftHand=ViewBone(HumanBodyBones.LeftHand);
                pose.rightForearm=ViewBone(HumanBodyBones.RightLowerArm);
                pose.rightThumb=ViewBone(HumanBodyBones.RightThumbProximal);
                pose.renderers=pose.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            }
            return true;
        }
        private void LateUpdate()
        {
            if(hand==null||poses==null)return;
            if(skeleton==null&&!BindSkeleton())return;
            var visible=session.Connected&&cameraRig!=null&&!cameraRig.ShowWorldAvatar&&Cursor.lockState==CursorLockMode.Locked;
            hand.gameObject.SetActive(visible);
            if(!visible)return;
            // The same skeleton at eye height: no jump zoom or rotating the entire rig to fake a punch.
            var player=session.Player.transform;
            var eyeHeight=player.InverseTransformPoint(cameraRig.transform.position).y;
            hand.localPosition=viewOffset-Vector3.up*eyeHeight;
            hand.localRotation=Quaternion.identity;
            var selected=skeleton.CurrentVariant;
            for(int i=0;i<poses.Length;i++)poses[i].root.SetActive(i==selected);
            var pose=poses[selected];
            var model=skeleton.ActiveAnimator.transform;
            pose.root.transform.SetLocalPositionAndRotation(model.localPosition,pose.viewRotation);
            pose.root.transform.localScale=model.localScale;
            foreach(var renderer in pose.renderers)
                if(renderer.sharedMesh.blendShapeCount>0)renderer.SetBlendShapeWeight(0,100*Mathf.SmoothStep(0,1,skeleton.PunchWeight));
            if(pose.viewAnimator!=null)
            {
                var view=pose.viewAnimator;var world=skeleton.ActiveAnimator;
                foreach(var parameter in world.parameters)
                {
                    if(parameter.type==AnimatorControllerParameterType.Float)view.SetFloat(parameter.nameHash,world.GetFloat(parameter.nameHash));
                    else if(parameter.type==AnimatorControllerParameterType.Bool)view.SetBool(parameter.nameHash,world.GetBool(parameter.nameHash));
                }
                view.SetFloat("Backward",0);
                if(world.parameters.Length>0&&world.GetLayerIndex("Punch posture")>=0)
                {
                    view.SetFloat("CrouchX",0);
                    view.SetFloat("CrouchZ",Mathf.Clamp01(world.GetFloat("Speed")/2));
                }
                for(int layer=0;layer<world.layerCount;layer++)
                {
                    view.SetLayerWeight(layer,world.GetLayerWeight(layer));
                    var state=world.GetCurrentAnimatorStateInfo(layer);
                    if(view.HasState(layer,state.fullPathHash))view.Play(state.fullPathHash,layer,state.normalizedTime);
                }
                view.Update(0);
            }
            else for(int b=0;b<pose.bones.Length;b++)
            {
                var source=pose.source[b];if(source==null)continue;
                pose.bones[b].SetLocalPositionAndRotation(source.localPosition,source.localRotation);
                pose.bones[b].localScale=source.localScale;
            }
            jumpCenterWeight=Mathf.MoveTowards(jumpCenterWeight,skeleton.VisuallyGrounded?0:1,Time.deltaTime/.08f);
            if(jumpCenterWeight>0&&pose.leftHand!=null&&pose.rightHand!=null)
            {
                var midpoint=cameraRig.transform.InverseTransformPoint((pose.leftHand.position+pose.rightHand.position)*.5f);
                hand.position-=cameraRig.transform.right*midpoint.x*jumpCenterWeight;
            }
            bool bareJab=skeleton.CurrentAction=="Punch"&&skeleton.PunchWeight>0&&skeleton.HeldItem==EquipmentLook.Empty
                && (BuildingPlanController.Instance==null||!BuildingPlanController.Instance.PlanActive)
                && pose.rightForearm!=null&&pose.rightKnuckle!=null&&pose.jabBoneIndices!=null&&pose.jabBoneIndices.Length>0;
            if((!bareJab||!pose.hasRest)&&pose.rightForearm!=null&&pose.rightKnuckle!=null&&pose.jabBoneIndices!=null)
            {
                if(pose.restLocalPositions==null||pose.restLocalPositions.Length!=pose.jabBoneIndices.Length)
                {
                    pose.restLocalPositions=new Vector3[pose.jabBoneIndices.Length];
                    pose.restLocalRotations=new Quaternion[pose.jabBoneIndices.Length];
                }
                for(int j=0;j<pose.jabBoneIndices.Length;j++)
                {
                    var bone=pose.bones[pose.jabBoneIndices[j]];
                    pose.restLocalPositions[j]=bone.localPosition;pose.restLocalRotations[j]=bone.localRotation;
                }
                pose.restKnuckle=cameraRig.transform.InverseTransformPoint(pose.rightKnuckle.position);
                pose.restForearmRotation=Quaternion.Inverse(cameraRig.transform.rotation)*pose.rightForearm.rotation;
                pose.hasRest=true;
            }
            if(skeleton.CurrentAction=="Punch"&&skeleton.PunchWeight>0&&pose.rightHand!=null)
            {
                if(bareJab)
                {
                    // One saved, closed native fist and forearm pose; no independently swiveling wrist.
                    // The compact stroke enters from the right and reaches the aiming line at contact.
                    float blend=Mathf.SmoothStep(0,1,skeleton.PunchWeight);
                    for(int j=0;j<pose.jabBoneIndices.Length;j++)
                    {
                        var bone=pose.bones[pose.jabBoneIndices[j]];
                        bone.localPosition=Vector3.Lerp(pose.restLocalPositions[j],pose.jabLocalPositions[j],blend);
                        bone.localRotation=Quaternion.Slerp(pose.restLocalRotations[j],pose.jabLocalRotations[j],blend);
                    }
                    var contact=jabContact+new Vector3(punchAimOffset.x,punchAimOffset.y,0);
                    var direction=(contact-jabChamber).normalized;
                    var rotation=Quaternion.LookRotation(direction,Vector3.up)*pose.jabForearmRotation;
                    pose.rightForearm.rotation=cameraRig.transform.rotation*Quaternion.Slerp(pose.restForearmRotation,rotation,blend);
                    var stroke=Vector3.Lerp(jabChamber,contact,jabExtension.Evaluate(skeleton.ActionPhase));
                    var target=cameraRig.transform.TransformPoint(Vector3.Lerp(pose.restKnuckle,stroke,blend));
                    pose.rightForearm.position+=target-pose.rightKnuckle.position;
                }
                else if(punchViewReference!=null)
                {
                    punchViewReference.Sample(selected,skeleton.ActionPhase,out var point,out var rotation);
                    var target=pose.root.transform.TransformPoint(point);var targetRotation=pose.root.transform.rotation*rotation;
                    var correction=targetRotation*Quaternion.Inverse(pose.rightHand.rotation);
                    hand.rotation=Quaternion.Slerp(Quaternion.identity,correction,skeleton.PunchWeight)*hand.rotation;
                    hand.position+=(target-pose.rightHand.position)*skeleton.PunchWeight;
                }
            }
        }
    }
}
