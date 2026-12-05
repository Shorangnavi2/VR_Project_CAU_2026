using UnityEngine;
using System.Collections;

public class ResonanceJump : MonoBehaviour
{
    [Header("순서 및 점프 설정")]
    public float startDelay = 0.5f;    // 점프 시작 대기 시간 (1번 인형도 벨 소리와 안 겹치게 0.5초 권장)
    public float jumpHeight = 0.4f;    // 뛰어오르는 높이 (m)
    public float jumpDuration = 0.6f;  // 1회 점프 체공 시간 (초)

    [Header("음성 출력 설정")]
    public AudioSource audioSource;    // 인형에 부착된 AudioSource
    public AudioClip numberVoiceClip;  // 출력할 숫자 음성 (0~9)
    [Range(0f, 1f)]
    public float voiceVolume = 1f;     // 음성 볼륨

    private bool isJumping = false;

    void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    // 기존 벨 스크립트에서 호출하는 함수명 그대로 유지
    public void TriggerJump()
    {
        if (!isJumping)
        {
            StartCoroutine(JumpRoutine());
        }
    }

    private IEnumerator JumpRoutine()
    {
        isJumping = true;

        // 1. 지정된 순서까지 대기
        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        // 2. 점프 시작과 동시에 숫자 음성 재생
        if (audioSource != null && numberVoiceClip != null)
        {
            audioSource.PlayOneShot(numberVoiceClip, voiceVolume);
        }

        // 3. 점프 직전 위치를 기준점으로 포물선 1회 점프
        Vector3 startPos = transform.position;
        float elapsed = 0f;

        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / jumpDuration);
            float height = Mathf.Sin(t * Mathf.PI) * jumpHeight;

            transform.position = startPos + Vector3.up * height;
            yield return null;
        }

        transform.position = startPos;
        isJumping = false;
    }
}