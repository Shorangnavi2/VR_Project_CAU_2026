using UnityEngine;

public class KeypadButton : MonoBehaviour
{
    [Header("이 버튼의 값 (0~9, *, # 중 입력)")]
    public string buttonValue;

    [Header("이 버튼 클릭 시 재생할 음성/효과음")]
    public AudioClip voiceClip;

    [Header("도어락 매니저 연결")]
    public KeypadManager keypadManager;

    // VR(XR Simple Interactable)의 Select Entered 이벤트에 연결
    public void PressButton()
    {
        if (keypadManager != null)
        {
            keypadManager.InputKey(buttonValue, voiceClip);
        }
    }
}