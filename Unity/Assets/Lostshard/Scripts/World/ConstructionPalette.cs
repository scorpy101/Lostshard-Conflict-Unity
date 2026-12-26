using UnityEngine;
namespace Lostshard.UnityGame
{
    [CreateAssetMenu(menuName="Lostshard/Construction palette")]
    public sealed class ConstructionPalette:ScriptableObject
    {
        public Material timber,stone,clay,glass,metal,validPreview,blockedPreview;
        public GameObject buildingPlan;
        public Material For(int material)=>material==1?stone:material==2?clay:BuildingPlan.IsWindow(material)?glass:timber;
    }
    public sealed class PlacedBuildCell:MonoBehaviour{public WorldBlock Block;}
}
