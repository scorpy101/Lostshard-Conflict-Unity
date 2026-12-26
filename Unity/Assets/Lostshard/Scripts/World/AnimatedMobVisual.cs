using UnityEngine;
namespace Lostshard.UnityGame
{
    // Presentation only. Position, health and attack phases come from the existing server snapshot.
    public sealed class AnimatedMobVisual:MonoBehaviour
    {
        [SerializeField]Animator animator;
        [SerializeField]Renderer[] skins;
        [SerializeField]float walkSpeed=.9f,runSpeed=2.35f,windupSeconds=.72f,attackContact=.6f,attackLength=.8f;
        [SerializeField]bool passive;
        [SerializeField]Color hitTint=new(1.8f,.16f,.14f,1);
        [SerializeField]float hitFlashSeconds=.26f;
        [SerializeField]Transform deathPivot;
        [SerializeField]Vector3 deathOffset;
        [SerializeField]AnimationCurve deathFall=AnimationCurve.EaseInOut(0,0,.42f,1);
        float deadSeconds;
        Color[] baseColors;bool flashed;
        byte mode,health=255;float hurtUntil,attackUntil,speed;string current="";MaterialPropertyBlock flash;
        public string CurrentState=>current;
        public Animator Animator=>animator;
        void Awake(){flash=new MaterialPropertyBlock();baseColors=new Color[skins.Length];for(int i=0;i<skins.Length;i++)baseColors[i]=skins[i]!=null&&skins[i].sharedMaterial!=null&&skins[i].sharedMaterial.HasProperty("_BaseColor")?skins[i].sharedMaterial.GetColor("_BaseColor"):Color.white;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;}
        public void Present(byte nextMode,byte nextHealth,float movementSpeed)
        {
            if(health!=255&&nextHealth<health)hurtUntil=Time.time+hitFlashSeconds;
            if(nextMode==2&&mode!=2&&mode!=3){attackUntil=Time.time+windupSeconds+Mathf.Max(.15f,attackLength*(1-attackContact));Play("Attack",true);animator.speed=attackLength*attackContact/Mathf.Max(.1f,windupSeconds);}
            if(nextMode==3&&mode!=2&&mode!=3){attackUntil=Time.time+.3f;Play("Attack",true,attackContact);}
            mode=nextMode;health=nextHealth;speed=movementSpeed;
        }
        void Play(string name,bool restart=false,float time=0){if(!restart&&name==current)return;current=name;animator.CrossFadeInFixedTime(name,.075f,0,time);}
        void Update()
        {
            bool hit=Time.time<hurtUntil;
            if(deathPivot!=null)
            {
                bool dead=mode==5||health==0;
                deadSeconds=dead?Mathf.Min(.6f,deadSeconds+Time.deltaTime):0;
                var fall=deathFall.Evaluate(deadSeconds);
                deathPivot.localRotation=Quaternion.AngleAxis(90*fall,Vector3.forward);
                deathPivot.localPosition=deathOffset*fall;
            }
            if(mode==5||health==0){Play("Death");animator.speed=1;}
            else if(hit){Play("Hurt");animator.speed=1;}
            else if(!passive&&(mode==2||mode==3||Time.time<attackUntil)){if(current!="Attack")Play("Attack",false,attackContact);}
            else if((mode==1||mode==8||mode==7)&&speed>.04f){bool run=speed>1.55f;Play(run?"Run":"Walk");animator.speed=Mathf.Clamp(speed/(run?runSpeed:walkSpeed),.55f,1.7f);}
            else{Play("Idle");animator.speed=1;}
            if(hit||flashed)for(int i=0;i<skins.Length;i++)
            {
                var r=skins[i];if(r==null)continue;
                var color=Color.Lerp(baseColors[i],hitTint,hit?Mathf.Clamp01((hurtUntil-Time.time)/.12f):0);color.a=baseColors[i].a;
                r.GetPropertyBlock(flash);flash.SetColor("_BaseColor",color);flash.SetColor("_Color",color);r.SetPropertyBlock(flash);
            }
            flashed=hit;
        }
    }
}
