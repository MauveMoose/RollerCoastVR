using UnityEngine;

public class GazeClick : MonoBehaviour
{
    [Header("Gaze settings")]
    [Tooltip("The length of the laser pointer")]
    [SerializeField] private float maxDistance = 10f;
    [SerializeField] private float gazeTime = 2f;

    [Header("Reticle")]
    [SerializeField] private ReticleProgressUI progressUI;

    private GazeButton3D currentTarget;
    private float currentGazeTimer = 0f;
    private bool hasClickedCurrentTarget = false;

    void Update()
    {
        // Simply fire the Raycast every frame. 
        // ManualStereoCamera takes care of rotating "transform.forward" for us!
        UpdateGazeInteraction();
    }

    void ClearCurrentTarget()
    {
        if (currentTarget != null)
        {
            currentTarget.OnGazeExit();
            currentTarget = null;
        }
        currentGazeTimer = 0f;
        hasClickedCurrentTarget = false;

        if (progressUI != null)
        {
            progressUI.ClearProgress();
        }
    }

    void UpdateGazeInteraction()
    {
        Ray ray = new Ray(transform.position, transform.forward);
        Debug.DrawRay(transform.position, transform.forward * maxDistance, Color.red);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            GazeButton3D button = hit.collider.GetComponentInParent<GazeButton3D>();
            if (button != null)
            {
                // If the user gazes at a new object, select it and reset the timer
                if (button != currentTarget)
                {
                    ClearCurrentTarget();
                    currentTarget = button;
                    currentTarget.OnGazeEnter();
                }

                if (!hasClickedCurrentTarget)
                {
                    currentGazeTimer += Time.deltaTime;
                    float progress = gazeTime > 0f ? Mathf.Clamp01(currentGazeTimer / gazeTime) : 1f;

                    if (progressUI != null)
                    {
                        progressUI.SetProgress(progress);
                    }

                    if (progress >= 1f)
                    {
                        currentTarget.OnGazeClick();
                        hasClickedCurrentTarget = true;
                    }
                }
                return;
            }
        }

        // If we didn't hit a GazeButton, clear the selection
        if (currentTarget != null || currentGazeTimer > 0f || hasClickedCurrentTarget)
        {
            ClearCurrentTarget();
        }
    }
}
