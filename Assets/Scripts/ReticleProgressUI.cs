using UnityEngine;
using UnityEngine.UI;

public class ReticleProgressUI : MonoBehaviour
{
    [SerializeField] private Image fillImage;
    [SerializeField] private float lerpSpeed = 12f;

    private float targetProgress = 0f;

    private void Reset()
    {
        fillImage = GetComponent<Image>();
    }

    private void Awake()
    {
        if (fillImage == null) fillImage = GetComponent<Image>();
    }

    public void SetProgress(float progress)
    {
        targetProgress = Mathf.Clamp01(progress);
    }

    public void ClearProgress()
    {
        targetProgress = 0f;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(fillImage != null)
        {
            fillImage.fillAmount = Mathf.Lerp(fillImage.fillAmount, targetProgress, lerpSpeed * Time.deltaTime);
        }
    }
}
