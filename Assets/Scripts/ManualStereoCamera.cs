using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using AttitudeSensor = UnityEngine.InputSystem.AttitudeSensor;

/// <summary>
/// A manual stereoscopic camera setup for Cardboard VR style rendering without requiring
/// the official Google Cardboard XR Plugin. Attach this script to your main camera or camera rig.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ManualStereoCamera : MonoBehaviour
{
    [Header("VR Settings")]
    [Tooltip("Distance between the eyes in meters. Average is around 0.064 (64mm).")]
    [SerializeField] private float interpupillaryDistance = 0.064f;

    [Tooltip("Field of view for each eye camera.")]
    [SerializeField] private float fieldOfView = 85f;

    [Tooltip("Enable head tracking using the device's gyroscope. (Falls back to Right-Click Mouse dragging in Editor)")]
    [SerializeField] private bool enableGyro = true;

    [Tooltip("Automatically recenter the view when the script starts.")]
    [SerializeField] private bool calibrateOnStartup = true;

    // The baseline rotation required to align Unity's coordinate system with the Android Gyroscope in Landscape Left format.
    private static readonly Quaternion LandscapeLeftBaseRotation = Quaternion.Euler(90f, 90f, 0f);

    private Camera leftEyeCamera;
    private Camera rightEyeCamera;
    private Transform baseTransform;

    private bool isInitialized = false;
    private int originalSleepTimeout;
    private Quaternion initialCameraRotation = Quaternion.identity;

#if UNITY_EDITOR
    private float editorYaw = 0f;
    private float editorPitch = 0f;
#endif

    private void OnValidate()
    {
        // Enforce a minimum IPD, but allow infinite maximum so developers can support massive-scale scenes
        interpupillaryDistance = Mathf.Max(0.001f, interpupillaryDistance);
        // Ensure FOV stays within tolerable VR bounds
        fieldOfView = Mathf.Clamp(fieldOfView, 60f, 110f);
    }

    void OnEnable()
    {
        if (!isInitialized)
        {
            StartCoroutine(DeferredInitialize());
        }
    }

    private IEnumerator DeferredInitialize()
    {
        yield return null; // Wait for the activation frame to fully complete

        if (isActiveAndEnabled && !isInitialized)
        {
            InitializeVR();
        }
    }

    void OnDisable()
    {
        CleanupVRRig();
    }

    void Update()
    {
        if (enableGyro && baseTransform != null)
        {
            UpdateHeadRotation();
        }

#if UNITY_EDITOR
        if (leftEyeCamera != null) leftEyeCamera.transform.localPosition = new Vector3(-interpupillaryDistance / 2f, 0, 0);
        if (rightEyeCamera != null) rightEyeCamera.transform.localPosition = new Vector3(interpupillaryDistance / 2f, 0, 0);
#endif

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            RecenterView();
        }
    }

    private void InitializeVR()
    {
        interpupillaryDistance = Mathf.Max(0.001f, interpupillaryDistance);
        fieldOfView = Mathf.Clamp(fieldOfView, 60f, 110f);

        CleanupVRRig();
        SetupCameras();

        originalSleepTimeout = Screen.sleepTimeout;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (enableGyro)
        {
            SetupGyro();
            if (calibrateOnStartup)
            {
                RecenterView();
            }
        }

        isInitialized = true;
    }

    private void SetupCameras()
    {
        Camera mainCam = GetComponent<Camera>();
        if (mainCam != null)
        {
            mainCam.enabled = false;
        }

        // Create Left Eye
        GameObject leftEyeObj = new GameObject("LeftEyeCamera");
        leftEyeObj.transform.SetParent(transform, false);
        leftEyeObj.transform.localPosition = new Vector3(-interpupillaryDistance / 2f, 0, 0);

        leftEyeCamera = leftEyeObj.AddComponent<Camera>();
        if (mainCam != null) leftEyeCamera.CopyFrom(mainCam);
        leftEyeCamera.fieldOfView = fieldOfView;
        leftEyeCamera.rect = new Rect(0f, 0f, 0.5f, 1f);
        leftEyeCamera.ResetAspect();

        // Create Right Eye
        GameObject rightEyeObj = new GameObject("RightEyeCamera");
        rightEyeObj.transform.SetParent(transform, false);
        rightEyeObj.transform.localPosition = new Vector3(interpupillaryDistance / 2f, 0, 0);

        rightEyeCamera = rightEyeObj.AddComponent<Camera>();
        if (mainCam != null) rightEyeCamera.CopyFrom(mainCam);
        rightEyeCamera.fieldOfView = fieldOfView;
        rightEyeCamera.rect = new Rect(0.5f, 0f, 0.5f, 1f);
        rightEyeCamera.ResetAspect();
    }

    private void SetupGyro()
    {
        GameObject baseObj = new GameObject("VRBaseRotator");
        Transform originalParent = transform.parent;

        initialCameraRotation = transform.localRotation;

        baseObj.transform.SetParent(originalParent, false);
        baseObj.transform.localPosition = transform.localPosition;
        baseObj.transform.localScale = transform.localScale;

        baseTransform = baseObj.transform;

        baseTransform.localRotation = initialCameraRotation * LandscapeLeftBaseRotation;

        transform.SetParent(baseTransform, false);
        transform.localPosition = Vector3.zero;
        transform.localScale = Vector3.one;

        // BRUTE FORCE SENSOR INITIALIZATION FIX
        var sensor = AttitudeSensor.current ?? InputSystem.AddDevice<AttitudeSensor>();
        if (sensor != null)
        {
            InputSystem.EnableDevice(sensor);
        }
    }

    private void UpdateHeadRotation()
    {
#if UNITY_EDITOR
        UpdateEditorHeadRotation();
#else
        if (AttitudeSensor.current != null)
        {
            UpdateDeviceHeadRotation();
        }
#endif
    }

#if UNITY_EDITOR
    private void UpdateEditorHeadRotation()
    {
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            editorYaw += delta.x * 0.2f;
            editorPitch -= delta.y * 0.2f;
            editorPitch = Mathf.Clamp(editorPitch, -85f, 85f);
        }

        transform.localRotation = Quaternion.Inverse(LandscapeLeftBaseRotation) * Quaternion.Euler(editorPitch, editorYaw, 0f);
    }
#endif

#if !UNITY_EDITOR
    private void UpdateDeviceHeadRotation()
    {
        // ATTITUDE SENSOR ROTATION FIX
        Quaternion gyroAttitude = AttitudeSensor.current.attitude.ReadValue();
        Quaternion unityRotation = new Quaternion(gyroAttitude.x, gyroAttitude.y, -gyroAttitude.z, -gyroAttitude.w);
        transform.localRotation = unityRotation;
    }
#endif

    public void RecenterView()
    {
        if (baseTransform != null)
        {
#if UNITY_EDITOR
            editorYaw = 0f;
            editorPitch = 0f;
#endif
            baseTransform.localRotation = initialCameraRotation * LandscapeLeftBaseRotation;
            UpdateHeadRotation();

            Vector3 camForward = transform.forward;
            camForward.y = 0;
            if (camForward.sqrMagnitude > 0.001f)
            {
                camForward.Normalize();

                Vector3 targetForward = baseTransform.parent != null
                    ? baseTransform.parent.TransformDirection(initialCameraRotation * Vector3.forward)
                    : (initialCameraRotation * Vector3.forward);

                targetForward.y = 0;
                if (targetForward.sqrMagnitude > 0.001f)
                {
                    targetForward.Normalize();
                    float angle = Vector3.SignedAngle(camForward, targetForward, Vector3.up);
                    baseTransform.Rotate(0, angle, 0, Space.World);
                }
            }
        }
    }

    private void CleanupVRRig()
    {
        // CLEANUP FIX: Conserve battery when off
        if (AttitudeSensor.current != null)
        {
            InputSystem.DisableDevice(AttitudeSensor.current);
        }

        if (leftEyeCamera != null) Destroy(leftEyeCamera.gameObject);
        if (rightEyeCamera != null) Destroy(rightEyeCamera.gameObject);

        Transform orphanLeft = transform.Find("LeftEyeCamera");
        if (orphanLeft != null) Destroy(orphanLeft.gameObject);

        Transform orphanRight = transform.Find("RightEyeCamera");
        if (orphanRight != null) Destroy(orphanRight.gameObject);

        if (gameObject.activeInHierarchy)
        {
            if (baseTransform != null)
            {
                transform.SetParent(baseTransform.parent, false);
                transform.localRotation = initialCameraRotation;
                Destroy(baseTransform.gameObject);
            }

            if (transform.parent != null && transform.parent.name == "VRBaseRotator")
            {
                Transform strayBase = transform.parent;
                transform.SetParent(strayBase.parent, false);
                transform.localRotation = initialCameraRotation;
                Destroy(strayBase.gameObject);
            }
        }

        Camera mainCam = GetComponent<Camera>();
        if (mainCam != null) mainCam.enabled = true;

        if (isInitialized)
        {
            Screen.sleepTimeout = originalSleepTimeout;
        }

        leftEyeCamera = null;
        rightEyeCamera = null;
        baseTransform = null;
        isInitialized = false;
    }
}
