using UnityEngine;
using UnityEngine.Events;

public class RoomEntryTrigger : MonoBehaviour
{
    [Header("닫을 문 연결")]
    public DungeonDoor targetDoor;

    [Header("방 진입 시 추가 이벤트 (예: 조명 끄기, 다음 기믹 시작)")]
    public UnityEvent onPlayerEntered;

    private bool hasTriggered = false; // 한 번 닫히면 중복 실행 방지

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player"))
        {
            hasTriggered = true;

            if (targetDoor != null)
            {
                targetDoor.CloseDoor();
            }

            onPlayerEntered?.Invoke();
            Debug.Log("플레이어 방 진입 감지: 던전 문이 닫힙니다.");
        }
    }
}