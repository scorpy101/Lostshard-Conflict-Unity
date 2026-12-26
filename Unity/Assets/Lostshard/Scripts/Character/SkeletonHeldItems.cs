using UnityEngine;
using UnityEngine.Rendering;

namespace Lostshard.UnityGame
{
    // Cosmetic only: selection and remote equipment use the existing inventory/presence protocol.
    [DefaultExecutionOrder(300)]
    public sealed class SkeletonHeldItems : MonoBehaviour
    {
        [SerializeField] private HeldItemCatalog catalog;
        [SerializeField] private GameObject buildingPlanPrefab;
        [SerializeField] private Vector3 gripPosition=new(0,.015f,.015f);
        [SerializeField] private Vector3 gripEuler=new(0,0,90);
        [SerializeField] private Vector3[] variantGripPosition;
        [SerializeField] private Vector3[] variantGripEuler;
        [SerializeField] private Vector3 viewGripEuler=new(18,0,-8);
        [SerializeField] private Vector3 toolOrientationCorrection=new(0,-90,0);
        private SkeletonCharacterVisual visual;
        private FirstPersonHands hands;
        private GameObject worldItem,viewItem;
        private EquipmentLook selected=(EquipmentLook)255;
        private int variant=-1;
        public static bool IsActionable(EquipmentLook look)=>look is EquipmentLook.WoodenSword or EquipmentLook.StoneSword
            or EquipmentLook.WoodenAxe or EquipmentLook.StoneAxe or EquipmentLook.WoodenPick or EquipmentLook.StonePick
            or EquipmentLook.CopperPick or EquipmentLook.Bow or EquipmentLook.FishingRod or EquipmentLook.Berries;
        private void Awake(){visual=GetComponent<SkeletonCharacterVisual>();}
        private void LateUpdate()
        {
            if(visual==null||visual.ActiveAnimator==null||catalog==null)return;
            if(visual.IsLocal&&hands==null)hands=FindFirstObjectByType<FirstPersonHands>();
            var look=visual.HeldItem;
            var plan=look==EquipmentLook.BuildingPlan|| (visual.IsLocal?BuildingPlanController.Instance!=null&&BuildingPlanController.Instance.PlanActive:look is EquipmentLook.Planks or EquipmentLook.StoneBlock or EquipmentLook.Terracotta or EquipmentLook.Door or EquipmentLook.GlassBlock);
            if(plan)look=(EquipmentLook)254;
            if(look!=selected)
            {
                if(worldItem!=null)Destroy(worldItem);if(viewItem!=null)Destroy(viewItem);
                worldItem=viewItem=null;selected=look;variant=-1;
                var prefab=plan?buildingPlanPrefab:IsActionable(look)?catalog.Find(look):null;
                if(prefab!=null){worldItem=Instantiate(prefab);worldItem.name="Held "+look+" - world";if(visual.IsLocal){viewItem=Instantiate(prefab);viewItem.name="Held "+look+" - first person";}}
            }
            if(worldItem==null)return;
            if(variant!=visual.CurrentVariant)
            {
                variant=visual.CurrentVariant;
                Bind(worldItem,visual.ActiveAnimator.GetBoneTransform(HumanBodyBones.RightHand));
                if(viewItem!=null&&hands!=null&&hands.RightHand!=null)Bind(viewItem,hands.RightHand);
            }
            if(plan&&viewItem!=null&&Camera.main!=null)viewItem.transform.rotation=Camera.main.transform.rotation*Quaternion.Euler(15,-15,-12);
            foreach(var renderer in worldItem.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=visual.WorldVisible?ShadowCastingMode.On:ShadowCastingMode.ShadowsOnly;
            if(viewItem!=null&&hands!=null&&hands.RightHand!=null&&viewItem.transform.parent!=hands.RightHand)Bind(viewItem,hands.RightHand);
        }
        private void Bind(GameObject item,Transform hand)
        {
            var index=visual.CurrentVariant;
            var position=variantGripPosition!=null&&variantGripPosition.Length>index?variantGripPosition[index]:gripPosition;
            var rotation=variantGripEuler!=null&&variantGripEuler.Length>index?variantGripEuler[index]:gripEuler;
            item.transform.SetParent(hand,false);item.transform.localRotation=Quaternion.Euler(rotation)*Quaternion.Euler(toolOrientationCorrection);
            if(item==viewItem)item.transform.localRotation*=Quaternion.Euler(viewGripEuler);
            // Imported Meshy bone units are not necessarily metres. Keep the authored model dimensions in world units.
            var scale=hand.lossyScale;item.transform.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(scale.x)),1/Mathf.Max(.001f,Mathf.Abs(scale.y)),1/Mathf.Max(.001f,Mathf.Abs(scale.z)));
            item.transform.localPosition=Vector3.Scale(position,item.transform.localScale);
        }
        private void OnDestroy(){if(worldItem!=null)Destroy(worldItem);if(viewItem!=null)Destroy(viewItem);}
    }
}
