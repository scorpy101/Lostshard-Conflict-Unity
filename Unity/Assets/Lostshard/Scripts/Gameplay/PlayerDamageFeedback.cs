using UnityEngine;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    // Own damage is projected by the server; this component only presents its hit event.
    public sealed class PlayerDamageFeedback : MonoBehaviour
    {
        [SerializeField] private GameplaySession session;
        [SerializeField] private PlayerCameraRig cameraRig;
        [SerializeField] private Image screenTint;
        [SerializeField] private Color hitColor = new(.9f,.025f,.02f,.17f);
        [SerializeField,Range(.12f,.6f)] private float fadeSeconds=.3f;
        private LostshardGameplay gameplay;
        private int previousHealth=-1;
        private byte previousImpact;
        private float pulseAt=-10,strength;

        private void OnEnable()
        {
            if(session!=null){gameplay=session.GetComponent<LostshardGameplay>();gameplay.PresenceReceived+=Present;}
            if(screenTint!=null)screenTint.color=new Color(hitColor.r,hitColor.g,hitColor.b,0);
        }
        private void OnDisable(){if(gameplay!=null)gameplay.PresenceReceived-=Present;}
        private void Present(PresenceState state)
        {
            if(previousHealth>=0&&(state.ImpactSequence!=previousImpact||state.Health<previousHealth))
            {
                strength=Mathf.Clamp(.65f+Mathf.Max(0,previousHealth-state.Health)/60f,.65f,1);
                pulseAt=Time.unscaledTime;
                if(cameraRig!=null)cameraRig.DamageKick(strength);
            }
            previousHealth=state.Health;previousImpact=state.ImpactSequence;
        }
        private void Update()
        {
            if(screenTint==null)return;
            float fade=1-Mathf.Clamp01((Time.unscaledTime-pulseAt)/Mathf.Max(.01f,fadeSeconds));
            var color=hitColor;color.a*=Mathf.SmoothStep(0,1,fade)*strength*(session!=null&&session.Connected?1:0);
            screenTint.color=color;
        }
    }
}
