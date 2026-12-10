using UnityEngine;
using TMPro;

public class GlowInTheLightText : MonoBehaviour
{
    [Header("연결 설정")]
    public Light roomLight; // 방의 메인 조명 (이 조명이 켜져야 글자가 보임)
    public TMP_Text hiddenText; // 숨겨진 글자 (TextMeshPro)

    [Header("세부 설정")]
    public float lightThreshold = 0.1f; // 이 밝기 수치를 초과해야 빛이 있는 것으로 판정
    public float fadeSpeed = 3f; // 글자가 나타나고 사라지는 속도

    void Start()
    {
        if (hiddenText == null) return;

        // 게임 시작 시 현재 조명 상태에 맞춰 초기 투명도를 즉시 적용
        Color c = hiddenText.color;
        c.a = IsLightOn() ? 1f : 0f;
        hiddenText.color = c;
    }

    void Update()
    {
        if (hiddenText == null) return;

        // 빛이 있으면 1(보임), 없으면 0(투명)
        float targetAlpha = IsLightOn() ? 1f : 0f;

        Color currentColor = hiddenText.color;
        currentColor.a = Mathf.Lerp(currentColor.a, targetAlpha, Time.deltaTime * fadeSpeed);
        hiddenText.color = currentColor;
    }

    // 조명이 실제로 켜져 있고 임계치보다 밝은지 판정
    private bool IsLightOn()
    {
        return roomLight != null
            && roomLight.gameObject.activeInHierarchy
            && roomLight.enabled
            && roomLight.intensity > lightThreshold;
    }
}