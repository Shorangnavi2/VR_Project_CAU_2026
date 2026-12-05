using UnityEngine;

public class LightSwitch : MonoBehaviour
{
    [Header("제어할 조명 연결")]
    public Light[] targetLights; // 방의 메인 조명들 (여러 개 등록 가능)

    [Header("전구 발광(Emission) 제어 (선택 사항)")]
    public Renderer[] bulbRenderers; // 전구 유리 메쉬 (끄면 전구 빛도 같이 꺼짐)
    public Color emissionOnColor = Color.white; // 켜졌을 때 전구 발광 색상

    [Header("사운드 및 초기 상태")]
    public AudioSource clickSound; // 딸깍거리는 스위치 효과음
    public bool isLightOn = true;  // 게임 시작 시 불이 켜져 있는지 여부

    [Header("에디터 테스트용 단축키")]
    public KeyCode testKey = KeyCode.L; // VR 없이 테스트할 때 누를 키

    void Start()
    {
        ApplyLightState();
    }

    void Update()
    {
        // VR 기기 없이 에디터 Play 모드에서 키보드로 테스트
        if (Input.GetKeyDown(testKey))
        {
            ToggleLight();
        }
    }

    // VR 버튼(XR Simple Interactable)이나 UI 버튼 이벤트에 연결할 함수
    public void ToggleLight()
    {
        isLightOn = !isLightOn;
        ApplyLightState();

        if (clickSound != null)
        {
            clickSound.Play();
        }
    }

    private void ApplyLightState()
    {
        // 1. 연결된 모든 Light 오브젝트 켜기/끄기
        foreach (Light lightObj in targetLights)
        {
            if (lightObj != null)
            {
                lightObj.gameObject.SetActive(isLightOn);
            }
        }

        // 2. 전구 모델링의 발광(Emission) 켜기/끄기
        foreach (Renderer rend in bulbRenderers)
        {
            if (rend != null)
            {
                Material mat = rend.material;
                if (isLightOn)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emissionOnColor);
                }
                else
                {
                    mat.SetColor("_EmissionColor", Color.black);
                }
            }
        }
    }
}