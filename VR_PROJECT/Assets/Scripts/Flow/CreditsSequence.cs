using System.Collections;
using UnityEngine;
using TMPro;

// 엔딩 크레딧: 화면(글자 묶음)을 하나씩 서서히 보였다가 사라지게 한 뒤, 끝나면 다음 씬으로 이동
// 사용: 빈 오브젝트에 붙이고, 자식으로 화면(Page)들을 순서대로 둠 (각 화면 아래에 TextMeshPro 글자들)
//       Pages를 비워 두면 자식 오브젝트 순서대로 사용
public class CreditsSequence : MonoBehaviour
{
    [Tooltip("보여 줄 화면들 (순서대로). 비워 두면 자식 오브젝트 순서대로")]
    [SerializeField] GameObject[] pages;

    [Header("시간 (초)")]
    [Tooltip("씬 시작 후 첫 화면까지 대기 (씬 페이드인 시간보다 길게)")]
    [SerializeField, Min(0f)] float startDelay = 1.5f;
    [SerializeField, Min(0.01f)] float fadeInTime = 1f;
    [Tooltip("화면이 다 보인 채로 머무는 시간")]
    [SerializeField, Min(0f)] float holdTime = 3f;
    [SerializeField, Min(0.01f)] float fadeOutTime = 1f;
    [Tooltip("화면과 화면 사이 빈 시간")]
    [SerializeField, Min(0f)] float gapTime = 0.4f;

    [Header("끝난 뒤")]
    [SerializeField] SceneFlow sceneFlow;
    [Tooltip("다 끝나면 이동할 씬 이름 (비우면 이동 안 함)")]
    [SerializeField] string nextScene = "Start";
    [SerializeField, Min(0f)] float endDelay = 1f;

    [Header("마지막 선택지 (선택)")]
    [Tooltip("크레딧이 끝난 뒤 나타날 오브젝트들 (예: Restart / Quit 버튼). 등록하면 자동으로 다음 씬으로 가지 않고 이것들을 보여 줌")]
    [SerializeField] GameObject[] endChoices;
    [SerializeField, Min(0.01f)] float choicesFadeInTime = 0.8f;

    IEnumerator Start()
    {
        if (pages == null || pages.Length == 0)
        {
            pages = new GameObject[transform.childCount];
            for (int i = 0; i < pages.Length; i++) pages[i] = transform.GetChild(i).gameObject;
        }

        // 처음엔 전부 투명, 선택지는 숨김
        foreach (var p in pages) if (p != null) { p.SetActive(true); SetAlpha(p, 0f); }
        if (endChoices != null) foreach (var c in endChoices) if (c != null) c.SetActive(false);

        yield return new WaitForSeconds(startDelay);

        foreach (var p in pages)
        {
            if (p == null) continue;
            yield return Fade(p, 0f, 1f, fadeInTime);
            yield return new WaitForSeconds(holdTime);
            yield return Fade(p, 1f, 0f, fadeOutTime);
            if (gapTime > 0f) yield return new WaitForSeconds(gapTime);
        }

        yield return new WaitForSeconds(endDelay);

        // 선택지가 있으면 보여 주고 끝 (이동은 버튼이 담당)
        if (endChoices != null && endChoices.Length > 0)
        {
            foreach (var c in endChoices) if (c != null) { c.SetActive(true); SetAlpha(c, 0f); }
            for (float t = 0f; t < choicesFadeInTime; t += Time.deltaTime)
            {
                foreach (var c in endChoices) if (c != null) SetAlpha(c, t / choicesFadeInTime);
                yield return null;
            }
            foreach (var c in endChoices) if (c != null) SetAlpha(c, 1f);
            yield break;
        }

        if (!string.IsNullOrEmpty(nextScene))
        {
            if (sceneFlow == null) sceneFlow = FindObjectOfType<SceneFlow>();
            if (sceneFlow != null) sceneFlow.LoadScene(nextScene);
            else Debug.LogWarning("CreditsSequence: SceneFlow가 없어 다음 씬으로 이동하지 못함");
        }
    }

    IEnumerator Fade(GameObject page, float from, float to, float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            SetAlpha(page, Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        SetAlpha(page, to);
    }

    static void SetAlpha(GameObject page, float a)
    {
        foreach (var text in page.GetComponentsInChildren<TMP_Text>(true)) text.alpha = a;
    }
}
