using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class KeypadManager : MonoBehaviour
{
    [Header("비밀번호 설정")]
    public string correctPassword = "12345"; // 정답 비밀번호 (5자리)
    [Tooltip("추가 정답 목록. 여기 있는 번호를 입력해도 문이 열림 (기본 비밀번호와 함께 모두 정답)")]
    public string[] alternativePasswords = new string[0];
    public int maxDigits = 5;                // 최대 유지 자릿수

    [Header("현재 입력 상태 (디버그 확인용)")]
    public string currentInput = "";

    [Header("디스플레이 UI (선택 사항)")]
    public TMP_Text displayText;

    [Header("사운드 설정")]
    public AudioSource audioSource;
    public AudioClip defaultClickClip;       // 개별 음성이 없을 때 재생할 기본 클릭음
    public AudioClip successClip;            // 정답 효과음
    public AudioClip errorClip;              // 오답 경고음

    [Header("비밀번호 일치 시 실행할 이벤트")]
    public UnityEvent onDoorUnlocked;

    private bool isUnlocked = false;

    void Start()
    {
        UpdateDisplay();
    }

    // 개별 버튼(KeypadButton)에서 호출하는 함수
    public void InputKey(string key, AudioClip voiceClip = null)
    {
        if (isUnlocked) return;

        // '#' 버튼: 비밀번호 확인
        if (key == "#")
        {
            if (voiceClip != null) PlaySound(voiceClip);
            CheckPassword();
            return;
        }

        // 버튼별 음성이 연결되어 있으면 해당 음성 재생, 없으면 기본 클릭음 재생
        if (voiceClip != null)
            PlaySound(voiceClip);
        else
            PlaySound(defaultClickClip);

        // 입력 추가 후 5자리를 초과하면 맨 앞(처음 입력한) 문자 삭제
        currentInput += key;
        if (currentInput.Length > maxDigits)
        {
            currentInput = currentInput.Substring(currentInput.Length - maxDigits);
        }

        Debug.Log($"[도어락] 현재 입력: {currentInput}");
        UpdateDisplay();
    }

    private void CheckPassword()
    {
        if (IsCorrect(currentInput))
        {
            isUnlocked = true;
            PlaySound(successClip);
            Debug.Log("[도어락] 비밀번호 일치! 문을 엽니다.");
            onDoorUnlocked?.Invoke();
        }
        else
        {
            PlaySound(errorClip);
            Debug.Log($"[도어락] 비밀번호 오답 ({currentInput}) - 경고음 실행");
            currentInput = "";
            UpdateDisplay();
        }
    }

    // 기본 비밀번호 또는 추가 정답 목록 중 하나와 같으면 정답
    private bool IsCorrect(string input)
    {
        if (input == correctPassword) return true;
        if (alternativePasswords == null) return false;
        foreach (var p in alternativePasswords)
            if (!string.IsNullOrEmpty(p) && input == p) return true;
        return false;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private void UpdateDisplay()
    {
        if (displayText != null)
        {
            displayText.text = currentInput;
        }
    }
}