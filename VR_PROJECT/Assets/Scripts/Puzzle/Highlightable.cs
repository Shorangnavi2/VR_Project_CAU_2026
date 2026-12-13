using UnityEngine;

public enum HighlightState { None, Hover, Valid, Invalid }

// 표시 방식
// Auto: 모델(렌더러)이 있으면 Tint, 없으면 Box
// Tint: 모델 색에 하이라이트 색을 섞음 (곱하기라 어두운 물체·어두운 방에서는 잘 안 보일 수 있음)
// Box : 물체를 감싸는 반투명 발광 상자를 띄움 (조명과 상관없이 잘 보임. 버튼·키패드 키에 적합)
public enum HighlightMode { Auto, Tint, Box }

public class Highlightable : MonoBehaviour
{
    [Tooltip("보였다 숨겼다 할 표시물 (예: 자리의 반투명 상자). 오브젝트는 항상 켜 두고 렌더러만 숨기므로 여기에 Collider(Is Trigger)를 둬도 됨. 비워두면 아래 Mode 방식 사용")]
    [SerializeField] GameObject highlightVisual;
    [SerializeField] Color hoverColor   = new(1f, 0.9f, 0.3f);
    [SerializeField] Color validColor   = new(0.3f, 1f, 0.4f);
    [SerializeField] Color invalidColor = new(1f, 0.3f, 0.3f);
    [SerializeField, Range(0f, 1f)] float tintStrength = 0.5f;

    [Header("표시 방식 (Highlight Visual이 비어 있을 때)")]
    [Tooltip("Auto: 모델이 있으면 색 섞기, 없으면 상자 / Tint: 색 섞기 / Box: 감싸는 발광 상자")]
    [SerializeField] HighlightMode mode = HighlightMode.Auto;
    [Tooltip("Box 방식의 밝기 (발광 상자의 진하기)")]
    [SerializeField, Range(0f, 1f)] float boxAlpha = 0.45f;
    [Tooltip("Box 방식에서 물체보다 바깥으로 얼마나 크게 (m)")]
    [SerializeField, Min(0f)] float boxPadding = 0.004f;

    static readonly int ColorId     = Shader.PropertyToID("_Color");      // Built-in Standard
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");  // URP Lit (나중 대비)

    Renderer[] renderers;
    Color[] originals;
    MaterialPropertyBlock block;
    HighlightState state = HighlightState.None;

    bool useBox;
    Renderer boxRenderer;
    Material boxMaterial;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        // 표시물 오브젝트는 항상 켜 둠 (그 안의 Collider가 계속 동작하도록). 편집 중 꺼 두었어도 여기서 켬
        if (highlightVisual != null) highlightVisual.SetActive(true);
        renderers = highlightVisual != null
            ? highlightVisual.GetComponentsInChildren<Renderer>(true)
            : GetComponentsInChildren<Renderer>(true);
        originals = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            originals[i] = ReadColor(renderers[i].sharedMaterial);

        useBox = highlightVisual == null &&
                 (mode == HighlightMode.Box || (mode == HighlightMode.Auto && renderers.Length == 0));
        SetVisualVisible(false);   // 처음엔 렌더러만 숨김
    }

    // 표시물의 렌더러만 보이기/숨기기 (오브젝트·Collider는 그대로)
    void SetVisualVisible(bool visible)
    {
        if (highlightVisual == null || renderers == null) return;
        foreach (var r in renderers)
            if (r != null) r.enabled = visible;
    }

    static Color ReadColor(Material m)
    {
        if (m == null) return Color.white;
        if (m.HasProperty(BaseColorId)) return m.GetColor(BaseColorId);
        if (m.HasProperty(ColorId)) return m.GetColor(ColorId);
        return Color.white;
    }

    Color TargetColor(HighlightState s) => s switch
    {
        HighlightState.Valid   => validColor,
        HighlightState.Invalid => invalidColor,
        _                      => hoverColor,
    };

    public void SetState(HighlightState newState)
    {
        if (newState == state || renderers == null) return;
        state = newState;

        if (useBox)
        {
            if (state == HighlightState.None) { if (boxRenderer != null) boxRenderer.enabled = false; return; }
            if (!EnsureBox()) return;
            var c = TargetColor(state); c.a = boxAlpha;
            boxMaterial.SetColor(ColorId, c);
            boxRenderer.enabled = true;
            return;
        }

        SetVisualVisible(state != HighlightState.None);

        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null) continue;
            if (state == HighlightState.None) { r.SetPropertyBlock(null); continue; }

            Color target = TargetColor(state);
            Color c = highlightVisual != null
                ? new Color(target.r, target.g, target.b, originals[i].a)   // 표시물: 색만 바꾸고 투명도 유지
                : Color.Lerp(originals[i], target, tintStrength);          // 모델: 원래 색에 섞기

            r.GetPropertyBlock(block);
            block.SetColor(ColorId, c);
            block.SetColor(BaseColorId, c);
            r.SetPropertyBlock(block);
        }
    }

    // Box 방식: 처음 하이라이트될 때 물체를 감싸는 상자를 만듦 (Collider 없음 → 레이·플레이어를 막지 않음)
    bool EnsureBox()
    {
        if (boxRenderer != null) return true;

        var shader = Resources.Load<Shader>("HighlightOverlay");
        if (shader == null) { Debug.LogWarning($"[{name}] HighlightOverlay 셰이더를 찾지 못해 Box 하이라이트를 쓸 수 없음", this); useBox = false; return false; }

        if (!TryGetLocalBounds(out var center, out var size)) { center = Vector3.zero; size = Vector3.one * 0.05f; }

        // 바깥 여백(m)을 로컬 크기로 환산
        Vector3 s = transform.lossyScale;
        Vector3 pad = new(
            boxPadding * 2f / Mathf.Max(Mathf.Abs(s.x), 1e-6f),
            boxPadding * 2f / Mathf.Max(Mathf.Abs(s.y), 1e-6f),
            boxPadding * 2f / Mathf.Max(Mathf.Abs(s.z), 1e-6f));

        var go = new GameObject("HighlightBox");
        go.layer = 2;   // Ignore Raycast
        go.transform.SetParent(transform, false);
        go.transform.localPosition = center;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = size + pad;

        go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        boxRenderer = go.AddComponent<MeshRenderer>();
        boxMaterial = new Material(shader);
        boxRenderer.sharedMaterial = boxMaterial;
        boxRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        boxRenderer.receiveShadows = false;
        boxRenderer.enabled = false;
        return true;
    }

    // 상자 크기: 같은 오브젝트의 Box Collider 우선, 없으면 자식 모델들의 범위
    bool TryGetLocalBounds(out Vector3 center, out Vector3 size)
    {
        var bc = GetComponent<BoxCollider>();
        if (bc != null) { center = bc.center; size = bc.size; return true; }

        bool any = false;
        Vector3 min = Vector3.one * float.MaxValue, max = Vector3.one * float.MinValue;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == boxRenderer) continue;
            var b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = transform.InverseTransformPoint(corner);
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            any = true;
        }
        center = any ? (min + max) * 0.5f : Vector3.zero;
        size = any ? max - min : Vector3.zero;
        return any;
    }

    void OnDisable() => SetState(HighlightState.None);   // 인벤토리로 들어가 숨겨질 때 원상복구

    void OnDestroy()
    {
        if (boxMaterial != null) Destroy(boxMaterial);
    }
}
