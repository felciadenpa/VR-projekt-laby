using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Animuje model 3D dłoni VR przypięty do kontrolera na podstawie przycisków Grip i Trigger
/// oraz stanu chwytania z NearFarInteractora. Dodaje też delikatne wibracje (haptics) przy łapaniu.
/// </summary>
public class VRControllerHandVisual : MonoBehaviour
{
    public enum HandSide { Left, Right }

    [Header("Konfiguracja dłoni")]
    public HandSide handSide = HandSide.Left;
    public Transform handVisualRoot;
    public bool hideHandWhileGrabbing = false;

    [Header("Animacja palców")]
    [Tooltip("Oś zginania palców w lokalnym układzie kości (dla modeli XR Hands domyślnie X).")]
    public Vector3 fingerCurlAxis = new Vector3(1f, 0f, 0f);
    public Vector3 thumbCurlAxis = new Vector3(0.4f, 0.7f, 0.4f);
    [Range(20f, 95f)] public float maxFingerCurlAngle = 68f;
    [Range(10f, 60f)] public float maxThumbCurlAngle = 35f;
    public float animationSmoothSpeed = 16f;

    [Header("Wibracje (Haptics)")]
    [Range(0f, 1f)] public float hoverHapticAmplitude = 0.12f;
    public float hoverHapticDuration = 0.04f;
    [Range(0f, 1f)] public float grabHapticAmplitude = 0.35f;
    public float grabHapticDuration = 0.08f;

    private NearFarInteractor nearFarInteractor;
    private HapticImpulsePlayer hapticPlayer;
    private InputAction gripAction;
    private InputAction triggerAction;

    private readonly List<BoneCurlData> indexBones = new List<BoneCurlData>();
    private readonly List<BoneCurlData> gripBones = new List<BoneCurlData>();
    private readonly List<BoneCurlData> thumbBones = new List<BoneCurlData>();
    private Renderer[] handRenderers;

    private float currentGrip;
    private float currentTrigger;
    private bool isInitialized;

    private struct BoneCurlData
    {
        public Transform bone;
        public Quaternion restLocalRotation;
    }

    public void Initialize(HandSide side, Transform spawnedHandRoot)
    {
        handSide = side;
        handVisualRoot = spawnedHandRoot;
        Setup();
    }

    private void Start()
    {
        if (!isInitialized)
        {
            Setup();
        }
    }

    private void Setup()
    {
        if (isInitialized) return;
        isInitialized = true;

        nearFarInteractor = GetComponentInChildren<NearFarInteractor>(true);
        hapticPlayer = GetComponent<HapticImpulsePlayer>();
        if (hapticPlayer == null)
        {
            hapticPlayer = GetComponentInChildren<HapticImpulsePlayer>(true);
        }

        string handTag = handSide == HandSide.Left ? "{LeftHand}" : "{RightHand}";

        gripAction = new InputAction($"{handSide}HandGrip", InputActionType.Value);
        gripAction.AddBinding($"<XRController>{handTag}/grip");
        gripAction.Enable();

        triggerAction = new InputAction($"{handSide}HandTrigger", InputActionType.Value);
        triggerAction.AddBinding($"<XRController>{handTag}/trigger");
        triggerAction.Enable();

        if (nearFarInteractor != null)
        {
            nearFarInteractor.hoverEntered.AddListener(OnHoverEntered);
            nearFarInteractor.selectEntered.AddListener(OnSelectEntered);
            nearFarInteractor.selectExited.AddListener(OnSelectExited);
        }

        CacheHandBones();
    }

    private void CacheHandBones()
    {
        indexBones.Clear();
        gripBones.Clear();
        thumbBones.Clear();

        if (handVisualRoot == null) return;

        handRenderers = handVisualRoot.GetComponentsInChildren<Renderer>(true);
        Transform[] allTransforms = handVisualRoot.GetComponentsInChildren<Transform>(true);

        foreach (Transform t in allTransforms)
        {
            string n = t.name;
            bool isJoint = n.Contains("Proximal") || n.Contains("Intermediate") || n.Contains("Distal");
            if (!isJoint) continue;

            BoneCurlData data = new BoneCurlData
            {
                bone = t,
                restLocalRotation = t.localRotation
            };

            if (n.Contains("Thumb"))
            {
                thumbBones.Add(data);
            }
            else if (n.Contains("Index"))
            {
                indexBones.Add(data);
            }
            else if (n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little") || n.Contains("Pinky"))
            {
                gripBones.Add(data);
            }
        }
    }

    private void Update()
    {
        if (handVisualRoot == null) return;

        float targetGrip = gripAction != null ? gripAction.ReadValue<float>() : 0f;
        float targetTrigger = triggerAction != null ? triggerAction.ReadValue<float>() : 0f;

        // Gdy trzymamy obiekt, dłoń naturalnie zaciska się na przedmiocie
        if (nearFarInteractor != null && nearFarInteractor.hasSelection)
        {
            targetGrip = Mathf.Max(targetGrip, 0.85f);
            targetTrigger = Mathf.Max(targetTrigger, 0.65f);
        }

        float dt = Time.deltaTime * animationSmoothSpeed;
        currentGrip = Mathf.Lerp(currentGrip, targetGrip, dt);
        currentTrigger = Mathf.Lerp(currentTrigger, targetTrigger, dt);

        float indexCurl = Mathf.Max(currentTrigger, currentGrip * 0.85f);
        float thumbCurl = Mathf.Max(currentGrip * 0.7f, currentTrigger * 0.5f);

        ApplyCurl(gripBones, fingerCurlAxis, currentGrip * maxFingerCurlAngle);
        ApplyCurl(indexBones, fingerCurlAxis, indexCurl * maxFingerCurlAngle);
        ApplyCurl(thumbBones, thumbCurlAxis, thumbCurl * maxThumbCurlAngle);
    }

    private static void ApplyCurl(List<BoneCurlData> bones, Vector3 axis, float angle)
    {
        Quaternion delta = Quaternion.Euler(axis * angle);
        for (int i = 0; i < bones.Count; i++)
        {
            if (bones[i].bone != null)
            {
                bones[i].bone.localRotation = bones[i].restLocalRotation * delta;
            }
        }
    }

    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        SendHaptics(hoverHapticAmplitude, hoverHapticDuration);
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        SendHaptics(grabHapticAmplitude, grabHapticDuration);
        SetHandVisible(!hideHandWhileGrabbing);
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        SetHandVisible(true);
    }

    private void SendHaptics(float amplitude, float duration)
    {
        if (hapticPlayer != null && amplitude > 0f && duration > 0f)
        {
            hapticPlayer.SendHapticImpulse(amplitude, duration);
        }
    }

    private void SetHandVisible(bool visible)
    {
        if (handRenderers == null) return;
        for (int i = 0; i < handRenderers.Length; i++)
        {
            if (handRenderers[i] != null)
            {
                handRenderers[i].enabled = visible;
            }
        }
    }

    private void OnDestroy()
    {
        if (nearFarInteractor != null)
        {
            nearFarInteractor.hoverEntered.RemoveListener(OnHoverEntered);
            nearFarInteractor.selectEntered.RemoveListener(OnSelectEntered);
            nearFarInteractor.selectExited.RemoveListener(OnSelectExited);
        }

        if (gripAction != null)
        {
            gripAction.Disable();
            gripAction.Dispose();
        }

        if (triggerAction != null)
        {
            triggerAction.Disable();
            triggerAction.Dispose();
        }
    }
}
