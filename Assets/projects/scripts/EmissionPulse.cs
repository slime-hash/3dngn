using UnityEngine;

public class EmissionPulse : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Material emissionMaterial;

    [Header("Color")]
    [SerializeField] private Color emissionColor = Color.white;

    [Header("Intensity")]
    [SerializeField] private float minIntensity = 0f;
    [SerializeField] private float maxIntensity = 5f;
    [SerializeField] private float speed = 2f;

    private void Awake()
    {
        if (emissionMaterial != null)
        {
            emissionMaterial.EnableKeyword("_EMISSION");
        }
    }

    private void Update()
    {
        if (emissionMaterial == null)
            return;

        float t = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f;

        float intensity = Mathf.Lerp(minIntensity, maxIntensity, t);

        Color finalEmission = emissionColor * intensity;

        emissionMaterial.SetColor("_EmissionColor", finalEmission);
    }
}