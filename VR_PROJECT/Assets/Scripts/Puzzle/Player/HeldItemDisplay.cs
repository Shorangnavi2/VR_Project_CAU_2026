using UnityEngine;
using UnityEngine.InputSystem;

// 인벤토리의 활성 아이템을 오른손(holdPoint)에 실제 물체로 표시
// 오른손 중지(Grip) 버튼으로 확대 보기 (손에 보이는 크기만 바뀜. 자리에 놓으면 원래 크기)
public class HeldItemDisplay : MonoBehaviour
{
    [SerializeField] PlayerInventory inventory;
    [Tooltip("Right Controller 아래에 만든 빈 오브젝트")]
    [SerializeField] Transform holdPoint;
    [Tooltip("손에 보일 때 가장 긴 변의 최대 길이 (m). 이보다 크면 균일하게 축소")]
    [SerializeField] float maxDisplaySize = 0.15f;
    [Tooltip("holdPoint 기준 추가 위치 조정")]
    [SerializeField] Vector3 localOffset = Vector3.zero;

    [Header("확대 보기 (배율은 각 물건 PuzzleItem의 Inspect Zoom, 기본 2배)")]
    [Tooltip("체크: 버튼을 누르고 있는 동안만 확대 / 해제: 누를 때마다 확대·원래 크기 전환")]
    [SerializeField] bool holdToZoom = true;
    [SerializeField] InputAction zoomAction = new InputAction("Zoom", InputActionType.Button, "<XRController>{RightHand}/{GripButton}");

    PuzzleItem shown;
    bool zoomed;

    void OnEnable()
    {
        zoomAction.performed += OnZoomPressed;
        zoomAction.canceled += OnZoomReleased;
        zoomAction.Enable();

        if (inventory == null) { Debug.LogWarning("HeldItemDisplay: Inventory가 연결되지 않음"); return; }
        inventory.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        zoomAction.performed -= OnZoomPressed;
        zoomAction.canceled -= OnZoomReleased;
        zoomAction.Disable();
        zoomed = false;

        if (inventory == null) return;
        inventory.Changed -= Refresh;
        Hide(shown);
        shown = null;
    }

    void OnZoomPressed(InputAction.CallbackContext _)
    {
        SetZoom(holdToZoom ? true : !zoomed);
    }

    void OnZoomReleased(InputAction.CallbackContext _)
    {
        if (holdToZoom) SetZoom(false);
    }

    void SetZoom(bool value)
    {
        if (zoomed == value) return;
        zoomed = value;
        if (inventory != null) Refresh();
    }

    void Refresh()
    {
        var next = inventory.Active;
        if (shown != null && shown != next) Hide(shown);
        shown = next;
        if (shown != null && holdPoint != null)
            shown.HoldAt(holdPoint, maxDisplaySize, localOffset, zoomed ? shown.inspectZoom : 1f);
    }

    void Hide(PuzzleItem item)
    {
        if (item == null) return;
        // 인벤토리에서 빠진 물건(지금 자리에 놓이는 중)은 숨기지 않음 → 배치 과정을 방해하지 않기 위해
        if (!InInventory(item)) return;
        item.HideInInventory();
    }

    bool InInventory(PuzzleItem item)
    {
        foreach (var i in inventory.Items)
            if (i == item) return true;
        return false;
    }
}
