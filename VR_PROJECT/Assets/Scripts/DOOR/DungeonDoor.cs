using UnityEngine;
using System.Collections;

public class DungeonDoor : MonoBehaviour
{
    [Header("문 이동 설정")]
    public float sinkDepth = 3.1f;      // 바닥 아래로 내려갈 깊이 (문 높이 + 0.1m 추천)
    public float moveDuration = 1.5f;   // 열리고 닫히는 데 걸리는 시간 (초)

    [Header("사운드 (선택 사항)")]
    public AudioSource doorAudio;       // 돌문 끌리는 효과음

    [Header("에디터 테스트용 단축키")]
    public KeyCode testOpenKey = KeyCode.O;
    public KeyCode testCloseKey = KeyCode.C;

    private Vector3 closedPos;
    private Vector3 openPos;
    private Coroutine moveCoroutine;

    void Start()
    {
        // 게임 시작 시 닫혀 있는 현재 위치를 기준점으로 저장
        closedPos = transform.position;
        openPos = closedPos + Vector3.down * sinkDepth;
    }

    void Update()
    {
        // VR 없이 에디터에서 테스트할 때 사용
        if (Input.GetKeyDown(testOpenKey)) OpenDoor();
        if (Input.GetKeyDown(testCloseKey)) CloseDoor();
    }

    // 퍼즐 클리어 이벤트(UnityEvent)에서 호출할 함수
    public void OpenDoor()
    {
        StartMove(openPos);
    }

    // 플레이어가 방에 들어왔을 때 트리거에서 호출할 함수
    public void CloseDoor()
    {
        StartMove(closedPos);
    }

    private void StartMove(Vector3 targetPos)
    {
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(MoveDoorRoutine(targetPos));
    }

    private IEnumerator MoveDoorRoutine(Vector3 targetPos)
    {
        if (doorAudio != null) doorAudio.Play();

        Vector3 startPos = transform.position;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            // SmoothStep으로 시작과 끝이 묵직하게 감속되는 연출
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(startPos, targetPos, smoothT);
            yield return null;
        }

        transform.position = targetPos;
        moveCoroutine = null;
    }
}