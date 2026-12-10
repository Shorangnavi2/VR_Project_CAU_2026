using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;

// 손에 든 물건(PuzzleItem)을 빠르게 왕복으로 흔들면 On Shake 실행 (예: 벨 → TuningForkJumpTrigger.ActivateFork)
// 소리: 흔들 때마다(빠른 움직임 구간마다) 짧은 '짤랑', 발동 순간 '공명' 1회
[RequireComponent(typeof(PuzzleItem))]
public class ShakeToActivate : MonoBehaviour
{
    [Header("흔들기 판정")]
    [Tooltip("이 속도(m/s)를 넘는 움직임만 '흔듦'으로 셈")]
    [SerializeField, Min(0.1f)] float speedThreshold = 1.5f;
    [Tooltip("빠르게 움직인 구간 수. 방향이 반대로 바뀔 때마다 1 증가 (2 = 한 번 왕복: 앞→뒤)")]
    [SerializeField, Min(1)] int requiredSwings = 2;
    [Tooltip("이 시간(초) 안에 필요한 횟수를 채워야 함")]
    [SerializeField, Min(0.1f)] float swingWindow = 0.6f;
    [Tooltip("발동 후 다시 발동하기까지 대기 (초). 인형 점프가 모두 끝나는 시간 이상으로")]
    [SerializeField, Min(0f)] float cooldown = 5.5f;

    [Header("발동 시")]
    public UnityEvent onShake;

    [Header("소리 (Audio Source가 비어 있으면 3D 소리로 자동 생성)")]
    [SerializeField] AudioSource audioSource;
    [Tooltip("발동 순간 1회 재생 (공명)")]
    [SerializeField] AudioClip activateClip;
    [SerializeField, Range(0f, 1f)] float activateVolume = 1f;
    [Tooltip("흔들 때마다 무작위로 하나 재생 (짤랑)")]
    [SerializeField] AudioClip[] swingClips;
    [SerializeField, Range(0f, 1f)] float swingVolume = 1f;
    [Tooltip("짤랑 음높이 무작위 범위 (0.05 = ±5%)")]
    [SerializeField, Range(0f, 0.2f)] float swingPitchJitter = 0.05f;
    [Tooltip("짤랑 소리 사이 최소 간격 (초)")]
    [SerializeField, Min(0f)] float swingMinInterval = 0.08f;

    [Header("진동 (선택)")]
    [Tooltip("진동을 줄 컨트롤러 (Right Controller의 XR Controller)")]
    [SerializeField] XRBaseController hapticController;
    [SerializeField, Range(0f, 1f)] float hapticAmplitude = 0.6f;
    [SerializeField, Min(0f)] float hapticDuration = 0.15f;

    // 손에 들린 직후/순간이동 무시용
    const int SettleFrames = 3;          // 들린 직후 무시할 프레임 수
    const float TeleportSpeed = 10f;     // 이보다 빠르면 순간이동으로 보고 무시 (m/s)

    PuzzleItem item;
    bool wasHeld;
    int settleCount;
    Vector3 lastPos;
    Vector3 lastScale;
    Vector3 lastSwingDir;
    int swingCount;
    float firstSwingTime;
    float lastFireTime = -999f;
    float lastSwingSoundTime = -999f;

    void Awake()
    {
        item = GetComponent<PuzzleItem>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;          // 3D: 벨 위치에서 들림
            audioSource.minDistance = 0.5f;
            audioSource.maxDistance = 10f;
            audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        }
    }

    void OnDisable() => ResetTracking();   // 인벤토리에 들어가 꺼질 때 초기화

    void Update()
    {
        bool held = item != null && item.IsHeld;
        if (!held) { wasHeld = false; return; }

        // 플레이어(XR Origin) 기준 위치로 측정 → 이동·회전(스냅 턴)으로 생기는 움직임은 무시
        Vector3 pos = transform.root.InverseTransformPoint(transform.position);

        if (!wasHeld) { wasHeld = true; ResetTracking(); lastPos = pos; lastScale = transform.lossyScale; return; }

        // 확대 보기 켜기/끄기로 크기가 바뀌면 위치가 순간 이동하므로 흔들기로 세지 않음
        if (transform.lossyScale != lastScale) { lastScale = transform.lossyScale; ResetTracking(); lastPos = pos; return; }
        if (settleCount < SettleFrames) { settleCount++; lastPos = pos; return; }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Vector3 velocity = (pos - lastPos) / dt;
        lastPos = pos;

        float speed = velocity.magnitude;
        if (speed > TeleportSpeed || speed < speedThreshold) return;

        Vector3 dir = velocity / speed;
        float now = Time.time;

        if (swingCount == 0 || now - firstSwingTime > swingWindow)
        {
            // 첫 번째 빠른 움직임(또는 시간 초과 후 새 시작): 방향 기록
            swingCount = 1; firstSwingTime = now; lastSwingDir = dir;
            PlaySwing(speed);
            return;
        }

        // 직전 흔듦과 반대 방향(90도 이상 꺾임)이면 1회 추가
        if (Vector3.Dot(dir, lastSwingDir) < 0f)
        {
            swingCount++;
            lastSwingDir = dir;
            PlaySwing(speed);
            if (swingCount >= requiredSwings) TryFire(now);
        }
    }

    // 흔드는 속도에 비례한 크기로 짤랑 1회
    void PlaySwing(float speed)
    {
        if (audioSource == null || swingClips == null || swingClips.Length == 0) return;
        if (Time.time - lastSwingSoundTime < swingMinInterval) return;
        lastSwingSoundTime = Time.time;

        var clip = swingClips[Random.Range(0, swingClips.Length)];
        if (clip == null) return;
        float t = Mathf.InverseLerp(speedThreshold, speedThreshold * 2.5f, speed);
        audioSource.pitch = 1f + Random.Range(-swingPitchJitter, swingPitchJitter);
        audioSource.PlayOneShot(clip, swingVolume * Mathf.Lerp(0.4f, 1f, t));
    }

    void TryFire(float now)
    {
        swingCount = 0;
        if (now - lastFireTime < cooldown) return;
        lastFireTime = now;

        if (audioSource != null && activateClip != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(activateClip, activateVolume);
        }
        if (hapticController != null) hapticController.SendHapticImpulse(hapticAmplitude, hapticDuration);
        onShake?.Invoke();
    }

    void ResetTracking()
    {
        settleCount = 0;
        swingCount = 0;
        lastSwingDir = Vector3.zero;
    }
}
