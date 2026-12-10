using UnityEngine;

[ExecuteInEditMode]
public class Reveal : MonoBehaviour
{
    [SerializeField] Material Mat;
    [SerializeField] Light SpotLight;

    void Update()
    {
        if (Mat == null) return;

        // 조명이 켜져 있을 때만 위치·방향·각도를 넘김
        if (SpotLight != null && SpotLight.isActiveAndEnabled)
        {
            Mat.SetVector("_LightPos", SpotLight.transform.position);
            Mat.SetVector("_LightDir", SpotLight.transform.forward);
            Mat.SetFloat("_LightAngle", SpotLight.spotAngle);
        }
        else
        {
            // 조명이 꺼졌거나(손전등을 인벤토리에 넣음 등) 연결이 없으면 각도 0 → 글자 숨김
            Mat.SetFloat("_LightAngle", 0f);
        }
    }

    // Reveal 자체가 꺼질 때(이 스크립트가 손전등에 붙어 같이 꺼지는 경우 등)도 글자 숨김
    void OnDisable()
    {
        if (Mat != null) Mat.SetFloat("_LightAngle", 0f);
    }
}
