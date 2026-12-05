using UnityEngine;
using UnityEngine.Events;

public class DollOrderPuzzleManager : MonoBehaviour
{
    [Header("검사할 단상 슬롯들")]
    public PedestalSlot[] slots;

    [Header("모든 순서가 맞았을 때 실행할 이벤트")]
    public UnityEvent onPuzzleCleared;

    [Header("에디터 테스트용 강제 클리어 키")]
    public KeyCode testClearKey = KeyCode.P;

    private bool isCleared = false;

    void Update()
    {
        // VR 없이 에디터 Play 모드에서 유리창 열림만 테스트할 때 사용
        if (!isCleared && Input.GetKeyDown(testClearKey))
        {
            ClearPuzzle();
        }
    }

    public void CheckAllSlots()
    {
        if (isCleared) return;

        foreach (PedestalSlot slot in slots)
        {
            if (slot == null || !slot.isCorrect)
            {
                return; // 하나라도 비어 있거나 오답이면 중단
            }
        }

        ClearPuzzle();
    }

    private void ClearPuzzle()
    {
        isCleared = true;
        Debug.Log("인형 순서 퍼즐 클리어! 유리창을 엽니다.");
        onPuzzleCleared?.Invoke();
    }
}