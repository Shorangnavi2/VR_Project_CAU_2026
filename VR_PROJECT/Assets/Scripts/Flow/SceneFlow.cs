using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// 씬 이동 + 화면 페이드 (VR용)
// - LoadScene("씬이름"): 잠깐 기다림(클리어 소리) → 검게 페이드아웃 → 씬 불러오기
// - 씬이 시작되면 검은 화면에서 밝게 페이드인
// - 카메라 앞 검은 막은 실행 중에 자동으로 만들어짐 (따로 배치할 것 없음)
// 사용: 씬마다 빈 오브젝트에 이 컴포넌트 1개. PuzzleManager의 On Cleared → SceneFlow.LoadScene("Main_Merge")
public class SceneFlow : MonoBehaviour
{
    [Header("이동 전 대기 (클리어 소리가 끝나도록)")]
    [SerializeField, Min(0f)] float delayBeforeFade = 1f;

    [Header("페이드")]
    [SerializeField, Min(0.01f)] float fadeOutTime = 0.8f;
    [SerializeField, Min(0.01f)] float fadeInTime = 0.8f;
    [Tooltip("씬 시작 시 검은 화면에서 밝아지기")]
    [SerializeField] bool fadeInOnStart = true;
    [SerializeField] Color fadeColor = Color.black;
    [Tooltip("자동 연결됨 (ScreenFade.shader). 비어 있으면 페이드 없이 바로 이동")]
    [SerializeField] Shader fadeShader;

    static readonly int ColorId = Shader.PropertyToID("_Color");
    const float QuadDistance = 0.05f;   // 카메라 앞 거리 (m)

    Material mat;
    Renderer quadRenderer;
    float alpha;
    bool busy;

    IEnumerator Start()
    {
        // XR 카메라가 늦게 준비되는 경우를 대비해 몇 프레임 기다리며 찾기
        for (int i = 0; i < 30 && !EnsureQuad(); i++) yield return null;

        if (fadeInOnStart && !busy)
        {
            SetAlpha(1f);
            yield return Fade(1f, 0f, fadeInTime);
        }
        else if (!busy) SetAlpha(0f);
    }

    // ---- UnityEvent(On Cleared 등)에서 부르는 함수들 ----
    public void LoadScene(string sceneName)
    {
        if (busy) return;
        if (string.IsNullOrEmpty(sceneName)) { Debug.LogError("SceneFlow: 씬 이름이 비어 있음"); return; }
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"SceneFlow: '{sceneName}' 씬을 불러올 수 없음 (이름 오타 또는 Build Settings에 없음)");
            return;
        }
        StopAllCoroutines();
        StartCoroutine(LoadRoutine(sceneName));
    }

    public void ReloadCurrentScene() => LoadScene(SceneManager.GetActiveScene().name);

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---- 내부 ----
    IEnumerator LoadRoutine(string sceneName)
    {
        busy = true;
        if (delayBeforeFade > 0f) yield return new WaitForSecondsRealtime(delayBeforeFade);
        if (EnsureQuad()) yield return Fade(alpha, 1f, fadeOutTime);

        var op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone) yield return null;   // 불러오는 동안 화면은 검은 상태 유지
    }

    IEnumerator Fade(float from, float to, float time)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float a)
    {
        alpha = a;
        if (mat == null || quadRenderer == null) return;
        var c = fadeColor; c.a = a;
        mat.SetColor(ColorId, c);
        quadRenderer.enabled = a > 0.001f;
    }

    bool EnsureQuad()
    {
        if (quadRenderer != null) return true;
        if (fadeShader == null) fadeShader = Shader.Find("Hidden/SceneFlow/ScreenFade");
        if (fadeShader == null) return false;

        var cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
        if (cam == null) return false;

        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "SceneFlow_FadeQuad";
        Destroy(go.GetComponent<Collider>());          // 레이/플레이어를 막지 않도록 콜라이더 제거
        go.layer = cam.gameObject.layer;
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, Mathf.Max(QuadDistance, cam.nearClipPlane * 2f));
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * 2f;     // 시야를 충분히 덮는 크기

        mat = new Material(fadeShader);
        quadRenderer = go.GetComponent<Renderer>();
        quadRenderer.sharedMaterial = mat;
        quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadRenderer.receiveShadows = false;
        SetAlpha(alpha);
        return true;
    }

    void OnDestroy()
    {
        if (mat != null) Destroy(mat);
    }
}
