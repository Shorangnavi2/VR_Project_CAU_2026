using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

public class RayItemInteractor : MonoBehaviour
{
    [SerializeField] XRRayInteractor ray;          // 오른손 Ray Interactor
    [SerializeField] PlayerInventory inventory;
    [SerializeField] bool swapWhenOccupied = true; // 찬 자리에 놓으면 맞바꾸기

    [Header("입력 (기본: 오른손 트리거 / B / A). 트리거는 물건 집기 + 클릭(Clickable, 키패드 등)")]
    [SerializeField] InputAction pickAction  = new("Pick",  InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
    [SerializeField] InputAction cycleAction = new("Cycle", InputActionType.Button, "<XRController>{RightHand}/{SecondaryButton}");
    [SerializeField] InputAction placeAction = new("Place", InputActionType.Button, "<XRController>{RightHand}/{PrimaryButton}");

    [Header("하이라이트")]
    [SerializeField] bool highlight = true;
    [Tooltip("클릭 가능한 물체(버튼, 키패드 키 등)에 Highlightable이 없으면 실행 중 자동으로 붙임 (발광 상자 방식)")]
    [SerializeField] bool autoHighlightClickables = true;
    Highlightable hoveredItem, hoveredSlot;

    [Header("소리 (Audio Source가 비어 있으면 2D로 자동 생성)")]
    [SerializeField] AudioSource sfxSource;
    [Tooltip("집기 성공 시 (인벤토리에 들어갈 때)")]
    [SerializeField] AudioClip grabClip;
    [SerializeField, Range(0f, 1f)] float grabVolume = 1f;
    [Tooltip("자리에 놓기 성공 시 (맞바꾸기 포함)")]
    [SerializeField] AudioClip placeClip;
    [SerializeField, Range(0f, 1f)] float placeVolume = 1f;

    void Awake()
    {
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;   // 2D: 위치와 상관없이 같은 크기
        }
    }

    void PlaySfx(AudioClip clip, float volume)
    {
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip, volume);
    }

    void OnEnable()
    {
        pickAction.performed  += OnPick;
        cycleAction.performed += OnCycle;
        placeAction.performed += OnPlace;
        pickAction.Enable(); cycleAction.Enable(); placeAction.Enable();
    }

    void OnDisable()
    {
        pickAction.performed  -= OnPick;
        cycleAction.performed -= OnCycle;
        placeAction.performed -= OnPlace;
        pickAction.Disable(); cycleAction.Disable(); placeAction.Disable();

        Apply(ref hoveredItem, null, HighlightState.None);
        Apply(ref hoveredSlot, null, HighlightState.None);
    }

    void Update()
    {
        if (!highlight) return;
        Highlightable itemH = null, slotH = null;
        var slotState = HighlightState.None;

        if (TryGetHit(out var hit))
        {
            var slot = hit.collider.GetComponentInParent<PlacementSlot>();
            var item = hit.collider.GetComponentInParent<PuzzleItem>();
            if (item == null && slot != null) item = slot.Current;
            if (item != null && !item.Locked) itemH = item.GetComponent<Highlightable>();   // 고정된 물건은 표시 안 함

            // 클릭 가능한 물체(버튼, 키패드 등): 같은 오브젝트의 Highlightable로 가리킴 표시
            if (item == null && slot == null)
            {
                var clickable = hit.collider.GetComponentInParent<IRayClickable>();
                if (clickable is Component c)
                {
                    itemH = c.GetComponent<Highlightable>();
                    if (itemH == null && autoHighlightClickables) itemH = c.gameObject.AddComponent<Highlightable>();
                }
            }

            var active = inventory.Active;
            if (slot != null && active != null)
            {
                slotH = slot.GetComponent<Highlightable>();
                bool ok = slot.Fits(active) && (slot.Current == null || (swapWhenOccupied && !slot.Current.Locked));
                slotState = ok ? HighlightState.Valid : HighlightState.Invalid;
            }
        }
        Apply(ref hoveredItem, itemH, HighlightState.Hover);
        Apply(ref hoveredSlot, slotH, slotState);
    }

    static void Apply(ref Highlightable current, Highlightable next, HighlightState state)
    {
        if (current != null && current != next) current.SetState(HighlightState.None);
        current = next;
        if (current != null) current.SetState(state);
    }

    bool TryGetHit(out RaycastHit hit)
    {
        hit = default;
        return ray != null && ray.isActiveAndEnabled && ray.TryGetCurrent3DRaycastHit(out hit);
    }

    void OnPick(InputAction.CallbackContext _)
    {
        if (!TryGetHit(out var hit)) return;

        var item = hit.collider.GetComponentInParent<PuzzleItem>();
        if (item == null)
        {
            // 클릭 가능한 물체(버튼, 키패드 등)면 클릭
            var clickable = hit.collider.GetComponentInParent<IRayClickable>();
            if (clickable != null) { clickable.OnRayClick(); return; }

            // 자리의 영역(트리거)에 먼저 맞은 경우: 그 자리에 놓인 물건을 집음
            var slot = hit.collider.GetComponentInParent<PlacementSlot>();
            if (slot != null) item = slot.Current;
        }
        if (item == null) return;
        if (item.Locked) return;   // 고정된 물건 (예: 퍼즐 클리어 후)

        if (!inventory.Add(item)) { Debug.Log("인벤토리가 가득 참"); return; }
        PlaySfx(grabClip, grabVolume);
    }

    void OnCycle(InputAction.CallbackContext _) => inventory.Cycle();

    void OnPlace(InputAction.CallbackContext _)
    {
        var active = inventory.Active;
        if (active == null) { Debug.Log("들고 있는 물건이 없음"); return; }
        if (!TryGetHit(out var hit)) return;

        var slot = hit.collider.GetComponentInParent<PlacementSlot>();
        if (slot == null) { Debug.Log("놓을 수 있는 곳이 아님"); return; }
        if (!slot.Fits(active)) { Debug.Log($"{active.definition.displayName}: 여기엔 안 맞음"); return; }

        var previous = slot.Current;
        if (previous != null && !swapWhenOccupied) { Debug.Log("이미 차 있음"); return; }
        if (previous != null && previous.Locked) { Debug.Log("고정된 자리"); return; }

        inventory.TakeActive();
        if (previous != null) slot.Release();
        slot.Place(active);
        if (previous != null) inventory.Add(previous);   // 원래 있던 물건은 인벤토리로
        PlaySfx(placeClip, placeVolume);
    }
}
