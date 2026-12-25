using UnityEngine;

public class FlameFlicker : MonoBehaviour
{
    [Header("Base Transform Control")]
    public float baseScaleMultiplier = 1f;

    [Header("Scale Flicker")]
    public float minScale = 0.85f;
    public float maxScale = 1.15f;
    public float flickerSpeed = 8f;

    [Header("Position Wobble")]
    public float wobbleAmount = 0.02f;

    [Header("Light Flicker (optional)")]
    public Light flameLight;
    public float minIntensity = 0.8f;
    public float maxIntensity = 1.4f;

    private Vector3 originalScale;
    private Vector3 basePosition;

    void Start()
    {
        originalScale = transform.localScale;
        basePosition = transform.localPosition;
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0f);
        float scaleY = Mathf.Lerp(minScale, maxScale, noise);
        float scaleX = Mathf.Lerp(minScale, maxScale, 1 - noise);

        transform.localScale = new Vector3(
            originalScale.x * baseScaleMultiplier * scaleX,
            originalScale.y * baseScaleMultiplier * scaleY,
            originalScale.z * baseScaleMultiplier
        );

        float wobbleX = Mathf.PerlinNoise(Time.time * flickerSpeed * 0.7f, 99f) - 0.5f;
        transform.localPosition = basePosition + new Vector3(0f, wobbleX * wobbleAmount, 0f);

        if (flameLight != null)
        {
            float lightNoise = Mathf.PerlinNoise(Time.time * flickerSpeed * 1.3f, 42f);
            flameLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, lightNoise);
        }
    }
}