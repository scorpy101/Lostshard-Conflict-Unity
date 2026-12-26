using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Lostshard.UnityGame
{
    [DefaultExecutionOrder(-250)]
    public sealed class PlayerViewSettings:MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Slider slider;
        [SerializeField] Text value;
        [SerializeField] PlayerCameraRig cameraRig;
        [SerializeField] GameplaySession session;
        [SerializeField] PlaytestInterface inventory;
        int closedFrame=-1;
        public static PlayerViewSettings Instance{get;private set;}
        public bool IsOpen=>panel!=null&&panel.activeSelf;
        public bool BlocksInput=>IsOpen||closedFrame==Time.frameCount;
        void Awake(){Instance=this;if(panel!=null)panel.SetActive(false);}
        public void Open()
        {
            ModularBuildingController.Instance?.ClosePicker();panel.SetActive(true);panel.transform.SetAsLastSibling();slider.SetValueWithoutNotify(cameraRig.FieldOfView);Changed(cameraRig.FieldOfView);cameraRig.SetUiMode(true);
        }
        public void Changed(float fov){cameraRig.SetFieldOfView(fov);value.text=Mathf.RoundToInt(cameraRig.FieldOfView)+"°";}
        public void ResetView(){slider.value=75;Changed(75);}
        public void Close(){panel.SetActive(false);closedFrame=Time.frameCount;PlayerPrefs.Save();cameraRig.SetUiMode(inventory.IsOpen||!session.Connected);}
        void Update(){if(IsOpen&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();}
        void OnDestroy(){if(Instance==this)Instance=null;}
    }
}
