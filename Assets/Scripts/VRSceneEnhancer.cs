using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

/// <summary>
/// Automatycznie ulepsza konfigurację VR w scenie scenalabyVR:
/// - Włącza płynny obrót (Continuous Turn) na joysticku zamiast skokowego (Snap Turn).
/// - Zamienia domyślne modele kontrolerów na animowane dłonie VR 3D z wibracjami przy chwytaniu.
/// - Dodaje fizykę i XRGrabInteractable do wybranych przedmiotów w scenie, aby można je było łapać i rzucać.
/// </summary>
public class VRSceneEnhancer : MonoBehaviour
{
    [Header("Płynny obrót na joysticku")]
    [Tooltip("Włącza płynny obrót (Smooth Turn) zamiast skokowego obrotu o 45 stopni.")]
    public bool enableSmoothTurn = true;
    [Range(30f, 180f)]
    [Tooltip("Prędkość płynnego obrotu w stopniach na sekundę.")]
    public float smoothTurnSpeed = 75f;

    [Header("Ulepszone dłonie VR na kontrolerach")]
    [Tooltip("Zamienia domyślne modele kontrolerów na animowane dłonie 3D.")]
    public bool replaceControllersWithHands = true;
    public GameObject leftHandModelPrefab;
    public GameObject rightHandModelPrefab;
    public Material handMaterial;
    public Vector3 leftHandPositionOffset = new Vector3(0f, -0.02f, -0.06f);
    public Vector3 leftHandRotationOffset = new Vector3(0f, 0f, 0f);
    public Vector3 rightHandPositionOffset = new Vector3(0f, -0.02f, -0.06f);
    public Vector3 rightHandRotationOffset = new Vector3(0f, 0f, 0f);
    [Tooltip("Pozwala łapać przedmioty zarówno z bliska, jak i promieniem z daleka.")]
    public bool allowFarGrab = true;

    [Header("Przedmioty do łapania (VR Grab)")]
    [Tooltip("Automatycznie dodaje XRGrabInteractable, Rigidbody i wypukły Collider do pasujących obiektów w scenie.")]
    public bool autoSetupGrabbableProps = true;
    public List<string> grabbableNamePrefixes = new List<string>
    {
        "Mug",
        "Plate",
        "Meat",
        "Candlestick_Triple",
        "Stool_square",
        "Torch_Wall"
    };

    private void Awake()
    {
        EnsureInteractionManager();
    }

    private void Start()
    {
        if (enableSmoothTurn)
        {
            ConfigureSmoothTurn();
        }

        ConfigureControllerHands();

        if (autoSetupGrabbableProps)
        {
            SetupGrabbableProps();
        }

        SetupEnemies();
    }

    private void SetupEnemies()
    {
        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (GameObject obj in allObjects)
        {
            if (obj.name.StartsWith("Enemy", System.StringComparison.OrdinalIgnoreCase)
                && obj.GetComponent<EnemyTarget>() == null)
            {
                obj.AddComponent<EnemyTarget>();
            }
        }
    }

    private void EnsureInteractionManager()
    {
        if (FindFirstObjectByType<XRInteractionManager>() == null)
        {
            GameObject managerObj = new GameObject("XR Interaction Manager");
            managerObj.AddComponent<XRInteractionManager>();
        }
    }

    private void ConfigureSmoothTurn()
    {
        ControllerInputActionManager[] actionManagers = FindObjectsByType<ControllerInputActionManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (ControllerInputActionManager manager in actionManagers)
        {
            manager.smoothTurnEnabled = true;
        }

        ContinuousTurnProvider[] turnProviders = FindObjectsByType<ContinuousTurnProvider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (ContinuousTurnProvider provider in turnProviders)
        {
            provider.turnSpeed = smoothTurnSpeed;
        }
    }

    private void ConfigureControllerHands()
    {
        ControllerInputActionManager[] controllers = FindObjectsByType<ControllerInputActionManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (ControllerInputActionManager controller in controllers)
        {
            Transform controllerTransform = controller.transform;
            string objName = controllerTransform.name;

            bool isLeft = objName.IndexOf("Left", System.StringComparison.OrdinalIgnoreCase) >= 0;
            bool isRight = objName.IndexOf("Right", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (!isLeft && !isRight) continue;

            // Upewnij się, że Near-Far Interactor ma włączone łapanie
            NearFarInteractor nearFar = controllerTransform.GetComponentInChildren<NearFarInteractor>(true);
            if (nearFar != null)
            {
                nearFar.enableNearCasting = true;
                nearFar.enableFarCasting = allowFarGrab;
            }

            if (!replaceControllersWithHands) continue;

            GameObject handPrefab = isLeft ? leftHandModelPrefab : rightHandModelPrefab;
            if (handPrefab == null) continue;

            // Ukryj domyślny plastikowy model kontrolera
            Transform defaultVisual = controllerTransform.Find(isLeft ? "Left Controller Visual" : "Right Controller Visual");
            if (defaultVisual != null)
            {
                defaultVisual.gameObject.SetActive(false);
            }

            // Nie duplikuj, jeśli dłoń została już dodana
            if (controllerTransform.GetComponent<VRControllerHandVisual>() != null) continue;

            GameObject spawnedHand = Instantiate(handPrefab, controllerTransform);
            spawnedHand.name = isLeft ? "VR Left Hand Visual" : "VR Right Hand Visual";
            spawnedHand.transform.localPosition = isLeft ? leftHandPositionOffset : rightHandPositionOffset;
            spawnedHand.transform.localRotation = Quaternion.Euler(isLeft ? leftHandRotationOffset : rightHandRotationOffset);
            spawnedHand.transform.localScale = Vector3.one;

            if (handMaterial != null)
            {
                Renderer[] renderers = spawnedHand.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in renderers)
                {
                    Material[] mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        mats[i] = handMaterial;
                    }
                    r.sharedMaterials = mats;
                }
            }

            VRControllerHandVisual handVisual = controllerTransform.gameObject.AddComponent<VRControllerHandVisual>();
            handVisual.Initialize(isLeft ? VRControllerHandVisual.HandSide.Left : VRControllerHandVisual.HandSide.Right, spawnedHand.transform);
        }
    }

    private void SetupGrabbableProps()
    {
        Transform stuffRoot = GameObject.Find("Stuff")?.transform;
        if (stuffRoot == null) return;

        for (int i = 0; i < stuffRoot.childCount; i++)
        {
            GameObject child = stuffRoot.GetChild(i).gameObject;
            if (!MatchesGrabbableName(child.name)) continue;

            MakeObjectGrabbable(child);
        }
    }

    private bool MatchesGrabbableName(string objectName)
    {
        for (int i = 0; i < grabbableNamePrefixes.Count; i++)
        {
            string prefix = grabbableNamePrefixes[i];
            if (!string.IsNullOrEmpty(prefix) && objectName.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public static void MakeObjectGrabbable(GameObject target)
    {
        if (target == null) return;

        // 1. Upewnij się, że wszystkie MeshCollidery są wypukłe (wymagane dla dynamicznego Rigidbody)
        MeshCollider[] meshColliders = target.GetComponentsInChildren<MeshCollider>(true);
        foreach (MeshCollider mc in meshColliders)
        {
            mc.convex = true;
        }

        if (target.GetComponentInChildren<Collider>(true) == null)
        {
            target.AddComponent<BoxCollider>();
        }

        // 2. Dodaj fizykę (Rigidbody)
        Rigidbody rb = target.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = target.AddComponent<Rigidbody>();
        }
        rb.mass = EstimateMass(target.name);
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.useGravity = true;

        // 3. Dodaj XRGrabInteractable z naturalnym dynamicznym punktem chwytu
        XRGrabInteractable grab = target.GetComponent<XRGrabInteractable>();
        if (grab == null)
        {
            grab = target.AddComponent<XRGrabInteractable>();
        }
        grab.useDynamicAttach = true;
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grab.throwOnDetach = true;
        grab.smoothPosition = true;
        grab.smoothRotation = true;
    }

    private static float EstimateMass(string name)
    {
        if (name.StartsWith("Stool", System.StringComparison.OrdinalIgnoreCase)) return 3.0f;
        if (name.StartsWith("Candlestick", System.StringComparison.OrdinalIgnoreCase)) return 1.2f;
        if (name.StartsWith("Torch", System.StringComparison.OrdinalIgnoreCase)) return 1.0f;
        return 0.5f;
    }
}
