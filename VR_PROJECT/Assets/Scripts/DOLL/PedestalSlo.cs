using UnityEngine;

public class PedestalSlot : MonoBehaviour
{
    [Header("이 단상에 놓여야 하는 정답 인형 번호")]
    public int requiredDollID;

    [Header("퍼즐 매니저 연결")]
    public DollOrderPuzzleManager puzzleManager;

    [Header("현재 상태 (디버그 확인용)")]
    public bool isCorrect = false;
    private DollItem currentDoll = null;

    private void OnTriggerEnter(Collider other)
    {
        // 이미 다른 인형이 올라가 있다면 중복 감지 방지
        if (currentDoll != null) return;

        DollItem doll = other.GetComponentInParent<DollItem>();
        if (doll != null)
        {
            currentDoll = doll;
            isCorrect = (doll.dollID == requiredDollID);

            Debug.Log($"[{gameObject.name}] 인형 {doll.dollID}번 배치 (정답 여부: {isCorrect})");
            puzzleManager?.CheckAllSlots();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        DollItem doll = other.GetComponentInParent<DollItem>();
        if (doll != null && doll == currentDoll)
        {
            currentDoll = null;
            isCorrect = false;

            Debug.Log($"[{gameObject.name}] 인형 {doll.dollID}번 제거됨");
            puzzleManager?.CheckAllSlots();
        }
    }
}