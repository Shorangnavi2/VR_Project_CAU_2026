using UnityEngine;
using System.Collections;

public class GlassCaseOpener : MonoBehaviour
{
    [Header("유리창 이동 설정")]
    public Vector3 moveOffset = new Vector3(0f, 1.5f, 0f); // 기본: 위로 1.5m 상승 (옆으로 열려면 X/Z값 조정)
    public float openDuration = 1.5f;                     // 열리는 시간 (초)
    public bool disableAfterOpen = false;                 // 다 열린 뒤 오브젝트 비활성화 여부

    [Header("효과음 (선택 사항)")]
    public AudioSource openSound;

    private Vector3 closedPos;
    private bool isOpened = false;

    void Start()
    {
        closedPos = transform.position;
    }

    // UnityEvent(onPuzzleCleared)에서 호출할 함수
    public void OpenGlass()
    {
        if (isOpened) return;
        isOpened = true;
        StartCoroutine(OpenRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        if (openSound != null) openSound.Play();

        // 안쪽 물건을 컨트롤러로 집을 수 있게 열림과 동시에 충돌체 해제
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Vector3 startPos = closedPos;
        Vector3 targetPos = closedPos + moveOffset;
        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / openDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(startPos, targetPos, smoothT);
            yield return null;
        }

        transform.position = targetPos;

        if (disableAfterOpen)
        {
            gameObject.SetActive(false);
        }
    }
}