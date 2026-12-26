using UnityEngine;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    public sealed class OwnerReputationControls : MonoBehaviour
    {
        [SerializeField] private InputField count;
        public void UnlimitedBuilding(){FindFirstObjectByType<PlaytestInterface>().OwnerCommand("/buildmode on");}
        public void SurvivalBuilding(){FindFirstObjectByType<PlaytestInterface>().OwnerCommand("/buildmode off");}
        public void Preview(string value)
        {
            var owner=FindFirstObjectByType<PlaytestInterface>();
            if(value=="input")value=count.text.Trim();
            if(value!="clear" && !byte.TryParse(value,out _))return;
            owner.OwnerCommand("/testmurders "+value);
        }
    }
}
