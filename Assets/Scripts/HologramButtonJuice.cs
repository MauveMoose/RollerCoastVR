using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class HologramButtonJuice : MonoBehaviour
{
    [Header("Animation Settings")]
    [Tooltip("How fast the hologram reacts when the user looks at it")]
    public float transitionSpeed = 10f;
    
    private Renderer _renderer;
    private Material _hologramMaterial;
    private float _targetGlow = 0f;
    private float _currentGlow = 0f;

    void Start()
    {
        _renderer = GetComponent<Renderer>();
        // Create an instance of the material so we don't modify the shared asset
        _hologramMaterial = _renderer.material;
    }

    void Update()
    {
        // Smoothly interpolate the glow to make it feel organic and responsive
        if (Mathf.Abs(_currentGlow - _targetGlow) > 0.001f)
        {
            _currentGlow = Mathf.Lerp(_currentGlow, _targetGlow, Time.deltaTime * transitionSpeed);
            if (_hologramMaterial.HasProperty("_HoverGlow"))
            {
                _hologramMaterial.SetFloat("_HoverGlow", _currentGlow);
            }
        }
    }

    // Call this from your Gaze interaction logic when the reticle hits the button
    public void OnGazeEnter()
    {
        _targetGlow = 1f;
    }

    // Call this from your Gaze interaction logic when the reticle leaves the button
    public void OnGazeExit()
    {
        _targetGlow = 0f;
    }
}
