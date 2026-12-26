using UnityEngine;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    public sealed class GatheringFeedback : MonoBehaviour
    {
        [SerializeField] private Camera aim;
        [SerializeField] private GameplaySession session;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text label;
        [SerializeField] private Image progress;
        private void Update()
        {
            var state = session != null ? session.State : null;
            if (state == null || aim == null || Cursor.lockState != CursorLockMode.Locked ||
                !AimTargeting.TryHit(aim,session.Player!=null?session.Player.transform:null,4.5f,out var hit))
            { panel.SetActive(false); return; }
            var tree = hit.collider.GetComponentInParent<HarvestableTree>();
            if (tree == null) { panel.SetActive(false); return; }
            state.Trees.TryGetValue((ushort)tree.Id, out var packed);
            var upper = (packed & 7) != 7 && ((packed >> 3) & 7) != 7 && hit.point.y - tree.transform.position.y >= tree.UpperCut;
            var hits = upper ? (packed >> 3) & 7 : packed & 7;
            panel.SetActive(true);
            label.text = hits == 7 ? "Felled · E to collect timber" : $"{(upper ? "Upper trunk" : "Tree")} · {hits} / 6 hits";
            progress.fillAmount = Mathf.Clamp01(hits / 6f);
        }
    }
}
