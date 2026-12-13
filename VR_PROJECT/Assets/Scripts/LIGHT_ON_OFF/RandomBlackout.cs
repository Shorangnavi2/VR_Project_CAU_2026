using System.Collections;
using UnityEngine;

// 랜덤 간격마다 조명을 "지직" 깜빡인 뒤 잠깐 끄는 연출
// 목적: 불이 꺼지면 보이는 글씨(벽) / 켜져야 보이는 글씨(인형 숫자) 기믹을 플레이어가 알아차리게
// - Light Switch를 연결하면 그 스위치의 조명(Target Lights)과 전구 발광(Bulb Renderers)을 사용
// - 스위치로 불을 꺼 둔 동안에는 동작하지 않고, 끝날 때는 항상 스위치 상태로 되돌림
public class RandomBlackout : MonoBehaviour
{
    [Header("대상")]
    [Tooltip("연결하면 이 스위치의 조명을 사용 (권장)")]
    [SerializeField] LightSwitch lightSwitch;
    [Tooltip("Light Switch가 비어 있을 때만 사용할 조명들")]
    [SerializeField] Light[] lights;

    [Header("시작")]
    [Tooltip("켜면 씬 시작부터 동작. 끄면 Begin()을 불러야 시작 (예: Stage2 진입 트리거)")]
    [SerializeField] bool startAutomatically = true;

    [Header("간격 (초) - 이 범위에서 매번 랜덤")]
    [SerializeField, Min(1f)] float minInterval = 15f;
    [SerializeField, Min(1f)] float maxInterval = 20f;

    [Header("깜빡임 → 정전")]
    [Tooltip("정전 전에 짧게 깜빡이는 횟수")]
    [SerializeField, Min(0)] int flickerCount = 2;
    [SerializeField, Min(0.02f)] float flickerOffTime = 0.08f;
    [SerializeField, Min(0.02f)] float flickerOnTime = 0.07f;
    [Tooltip("완전히 꺼져 있는 시간 (초)")]
    [SerializeField, Min(0.1f)] float blackoutDuration = 1.2f;

    [Header("소리 (선택, Audio Source가 비어 있으면 2D로 자동 생성)")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip flickerClip;
    [SerializeField, Range(0f, 1f)] float volume = 0.7f;

    bool busy;      // 이 연출이 조명을 꺼 둔 상태인지
    bool running;   // 반복 동작 중인지

    void Awake()
    {
        if (audioSource == null && flickerClip != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }
    }

    void OnEnable()
    {
        if (startAutomatically) Begin();
    }

    void OnDisable() => Stop();

    // 반복 시작 (이미 동작 중이면 무시). 트리거 등의 UnityEvent에서 호출
    public void Begin()
    {
        if (running || !isActiveAndEnabled) return;
        running = true;
        StartCoroutine(Loop());
    }

    // 반복 정지 (정전 도중이면 조명을 스위치 상태로 되돌림). 퍼즐 클리어 등에서 호출
    public void Stop()
    {
        StopAllCoroutines();
        if (busy) SetLights(SwitchIsOn());
        busy = false;
        running = false;
    }

    bool SwitchIsOn() => lightSwitch == null || lightSwitch.isLightOn;

    IEnumerator Loop()
    {
        while (true)
        {
            float wait = Random.Range(minInterval, Mathf.Max(minInterval, maxInterval));
            yield return new WaitForSeconds(wait);
            if (SwitchIsOn()) yield return Blackout();   // 스위치로 꺼 둔 상태면 이번 차례는 건너뜀
        }
    }

    IEnumerator Blackout()
    {
        busy = true;
        if (audioSource != null && flickerClip != null) audioSource.PlayOneShot(flickerClip, volume);

        for (int i = 0; i < flickerCount; i++)
        {
            SetLights(false);
            yield return new WaitForSeconds(flickerOffTime);
            if (!SwitchIsOn()) { busy = false; yield break; }   // 도중에 스위치로 껐으면 그대로 둠
            SetLights(true);
            yield return new WaitForSeconds(flickerOnTime);
        }

        SetLights(false);
        yield return new WaitForSeconds(blackoutDuration);
        SetLights(SwitchIsOn());   // 정전 중 스위치를 눌렀다면 그 상태를 따름
        busy = false;
    }

    void SetLights(bool on)
    {
        var targets = lightSwitch != null ? lightSwitch.targetLights : lights;
        if (targets != null)
            foreach (var l in targets)
                if (l != null) l.gameObject.SetActive(on);

        // 스위치에 전구 발광 렌더러가 등록되어 있으면 같이 끄고 켬 (LightSwitch와 같은 방식)
        if (lightSwitch != null && lightSwitch.bulbRenderers != null)
            foreach (var r in lightSwitch.bulbRenderers)
            {
                if (r == null) continue;
                var mat = r.material;
                if (on) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", lightSwitch.emissionOnColor); }
                else mat.SetColor("_EmissionColor", Color.black);
            }
    }
}
