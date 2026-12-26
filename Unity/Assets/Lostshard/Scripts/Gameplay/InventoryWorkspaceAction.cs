using UnityEngine;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    [RequireComponent(typeof(Button))]
    public sealed class InventoryWorkspaceAction : MonoBehaviour
    {
        [SerializeField] private CombatIntent intent;
        [SerializeField] private bool claimPlot;
        public void Bind(PlaytestInterface owner)
        {
            GetComponent<Button>().onClick.AddListener(() =>
            {
                if (claimPlot) owner.Claim();
                else owner.Act(intent);
            });
        }
    }
}
