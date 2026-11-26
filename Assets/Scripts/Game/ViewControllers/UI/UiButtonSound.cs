using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // Button accepts pointer/keyboard input and invokes its click; no sound on press or cancel.
    [DisallowMultipleComponent,RequireComponent(typeof(Button))]
    public sealed class UiButtonSound : ClutterHuntController
    {
        private Button button;
        public static void Bind(Button target)
        {
            if(target==null||target.name=="DimBackground"||target.name=="Backdrop"||target.GetComponent<UiButtonSound>()!=null)return;
            target.gameObject.AddComponent<UiButtonSound>();
        }
        private void Awake(){button=GetComponent<Button>();button.onClick.AddListener(GameAudioView.PlayButtonClick);}
        private void OnDestroy(){if(button!=null)button.onClick.RemoveListener(GameAudioView.PlayButtonClick);}
    }
}
