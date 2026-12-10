using UnityEngine;
using UnityEngine.Events;

// 레이로 가리키고 트리거를 누르면 반응하는 물체 (RayItemInteractor가 호출)
public interface IRayClickable
{
    void OnRayClick();
}

// 범용 클릭 컴포넌트: On Click에 원하는 함수를 연결 (예: LightSwitch.ToggleLight)
// 가리켰을 때 표시가 필요하면 같은 오브젝트에 Highlightable을 추가
public class Clickable : MonoBehaviour, IRayClickable
{
    [Tooltip("연속으로 눌리는 것 방지 (초)")]
    [SerializeField, Min(0f)] float cooldown = 0.3f;
    public UnityEvent onClick;

    float lastClickTime = -999f;

    public void OnRayClick()
    {
        if (Time.time - lastClickTime < cooldown) return;
        lastClickTime = Time.time;
        onClick?.Invoke();
    }
}
