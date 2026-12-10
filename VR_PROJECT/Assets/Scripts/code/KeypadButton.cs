using UnityEngine;

// 레이로 가리키고 트리거를 누르면 입력됨 (IRayClickable, RayItemInteractor가 호출)
public class KeypadButton : MonoBehaviour, IRayClickable
{
    [Header("이 버튼의 값 (0~9, *, # 중 입력)")]
    public string buttonValue;

    [Header("이 버튼 클릭 시 재생할 음성/효과음")]
    public AudioClip voiceClip;

    [Header("도어락 매니저 연결 (비워두면 부모에서 자동으로 찾음)")]
    public KeypadManager keypadManager;

    [Tooltip("연속으로 눌리는 것 방지 (초)")]
    [Min(0f)] public float cooldown = 0.25f;

    float lastPressTime = -999f;

    void Awake()
    {
        if (keypadManager == null) keypadManager = GetComponentInParent<KeypadManager>();
        if (keypadManager == null) keypadManager = FindObjectOfType<KeypadManager>();
        if (keypadManager == null) Debug.LogWarning($"[키패드] {name}: KeypadManager를 찾지 못함", this);
    }

    public void OnRayClick() => PressButton();

    // VR(XR Simple Interactable)의 Select Entered 이벤트 등에서도 호출 가능
    public void PressButton()
    {
        if (Time.time - lastPressTime < cooldown) return;
        lastPressTime = Time.time;

        if (keypadManager != null)
        {
            keypadManager.InputKey(buttonValue, voiceClip);
        }
    }
}
