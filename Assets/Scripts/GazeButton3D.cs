using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class GazeButton3D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Transform targetTransform;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hoverColor = new Color(1f, 0.95f, 0.6f);
    [SerializeField] private float colorLerpSpeed = 10f;

    [Header("Scale")]
    [SerializeField] private Vector3 normalScale = Vector3.one;
    [SerializeField] private Vector3 hoverScale = new Vector3(1.08f, 1.08f, 1.08f);
    [SerializeField] private float scaleSpeed = 8f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;

    [Header("Events")]
    public UnityEvent onClick;

    private bool isHovered = false;
    private bool hoverSoundPlayed = false;
    private Color currentColor;

    // NEW: We will track the hologram glow intensity here
    private float currentGlow = 0f;

    private MaterialPropertyBlock materialBlock;

    private void Awake()
    {
        if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
        if (targetTransform == null) targetTransform = transform;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        materialBlock = new MaterialPropertyBlock();
        currentColor = normalColor;

        if (targetTransform != null)
        {
            targetTransform.localScale = normalScale;
        }

        if (targetRenderer != null)
        {
            targetRenderer.GetPropertyBlock(materialBlock);
            materialBlock.SetColor("_BaseColor", currentColor);
            materialBlock.SetColor("_Color", currentColor);

            // NEW: Initialize the hologram glow at 0
            materialBlock.SetFloat("_HoverGlow", 0f);

            targetRenderer.SetPropertyBlock(materialBlock);
        }
    }

    public void OnGazeEnter()
    {
        isHovered = true;

        if (!hoverSoundPlayed && audioSource != null && hoverClip != null)
        {
            audioSource.PlayOneShot(hoverClip);
            hoverSoundPlayed = true;
        }
    }

    public void OnGazeExit()
    {
        isHovered = false;
        hoverSoundPlayed = false;
    }

    public void OnGazeClick()
    {
        if (audioSource != null && clickClip != null)
        {
            audioSource.PlayOneShot(clickClip);
        }

        onClick?.Invoke();
    }

    void Update()
    {
        if (targetRenderer != null)
        {
            // Lerp the base color
            Color targetColor = isHovered ? hoverColor : normalColor;
            currentColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * colorLerpSpeed);

            // NEW: Lerp the Hologram energy glow
            float targetGlow = isHovered ? 1f : 0f;
            currentGlow = Mathf.Lerp(currentGlow, targetGlow, Time.deltaTime * colorLerpSpeed);

            targetRenderer.GetPropertyBlock(materialBlock);

            // Push colors to the GPU
            materialBlock.SetColor("_BaseColor", currentColor);
            materialBlock.SetColor("_Color", currentColor);

            // NEW: Push the specific hologram effect to our custom Shader
            materialBlock.SetFloat("_HoverGlow", currentGlow);

            targetRenderer.SetPropertyBlock(materialBlock);
        }

        if (targetTransform != null)
        {
            Vector3 targetScale = isHovered ? hoverScale : normalScale;
            targetTransform.localScale = Vector3.Lerp(targetTransform.localScale, targetScale, Time.deltaTime * scaleSpeed);
        }
    }
}
