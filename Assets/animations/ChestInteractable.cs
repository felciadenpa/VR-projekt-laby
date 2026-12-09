using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ChestInteractable : MonoBehaviour
{
    [Header("Referencje skrzyni")]
    [SerializeField] private Animator Chest_Lid;
    [SerializeField] private ParticleSystem ChestOpenParticle;
    [SerializeField] private string openTriggerName = "OpenTrigger";
    [SerializeField] private string closeTriggerName = "CloseTrigger";
    [SerializeField] private float toggleCooldown = 0.45f;

    [Header("Losowanie broni (FREE - Low Poly Medieval Weapons)")]
    [SerializeField] private List<GameObject> weaponPrefabs = new List<GameObject>();
    [Tooltip("Opcjonalny punkt spawnu broni. Jeśli pusty, broń pojawi się nad skrzynią wg Weapon Spawn Offset.")]
    [SerializeField] private Transform weaponSpawnPoint;
    [SerializeField] private Vector3 weaponSpawnOffset = new Vector3(0f, 0.55f, 0f);
    [SerializeField] private float weaponSpawnDelay = 0.25f;
    [SerializeField] private float weaponScaleMultiplier = 1f;

    private bool isOpened = false;
    private float lastToggleTime = -999f;
    private int lastWeaponIndex = -1;
    private VRWeapon currentUnclaimedWeapon;
    private Coroutine spawnCoroutine;

    public void Interact()
    {
        if (Time.time - lastToggleTime < toggleCooldown) return;
        lastToggleTime = Time.time;

        if (!isOpened)
        {
            OpenChest();
        }
        else
        {
            CloseChest();
        }
    }

    private void OpenChest()
    {
        isOpened = true;

        if (Chest_Lid != null)
        {
            Chest_Lid.ResetTrigger(closeTriggerName);
            Chest_Lid.SetTrigger(openTriggerName);
        }

        if (ChestOpenParticle != null)
        {
            ChestOpenParticle.Play();
        }

        ClearUnclaimedWeapon();

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
        }
        spawnCoroutine = StartCoroutine(SpawnRandomWeaponDelayed());
    }

    private void CloseChest()
    {
        isOpened = false;

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }

        if (Chest_Lid != null)
        {
            Chest_Lid.ResetTrigger(openTriggerName);
            Chest_Lid.SetTrigger(closeTriggerName);
        }

        if (ChestOpenParticle != null)
        {
            ChestOpenParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // Jeśli gracz nie wziął poprzedniej broni ze skrzyni, usuwamy ją przy zamknięciu
        ClearUnclaimedWeapon();
    }

    private IEnumerator SpawnRandomWeaponDelayed()
    {
        if (weaponSpawnDelay > 0f)
        {
            yield return new WaitForSeconds(weaponSpawnDelay);
        }

        if (isOpened)
        {
            SpawnRandomWeapon();
        }
        spawnCoroutine = null;
    }

    private void SpawnRandomWeapon()
    {
        if (weaponPrefabs == null || weaponPrefabs.Count == 0)
        {
            Debug.LogWarning("[ChestInteractable] Lista weaponPrefabs jest pusta! Dodaj prefaby broni w Inspectorze.", this);
            return;
        }

        int nextIndex = PickDifferentRandomIndex();
        GameObject prefab = weaponPrefabs[nextIndex];
        if (prefab == null) return;

        lastWeaponIndex = nextIndex;

        Vector3 spawnPos = GetSpawnPosition();
        GameObject weaponInstance = Instantiate(prefab, spawnPos, transform.rotation);
        weaponInstance.name = prefab.name;

        if (!Mathf.Approximately(weaponScaleMultiplier, 1f))
        {
            weaponInstance.transform.localScale *= weaponScaleMultiplier;
        }

        VRWeapon vrWeapon = ConfigureGrabbableWeapon(weaponInstance, spawnPos);
        currentUnclaimedWeapon = vrWeapon;
        vrWeapon.OnFirstGrabbed += HandleWeaponClaimed;
    }

    private int PickDifferentRandomIndex()
    {
        if (weaponPrefabs.Count == 1) return 0;

        int index;
        int safety = 0;
        do
        {
            index = Random.Range(0, weaponPrefabs.Count);
            safety++;
        }
        while ((index == lastWeaponIndex || weaponPrefabs[index] == null) && safety < 20);

        return index;
    }

    private Vector3 GetSpawnPosition()
    {
        if (weaponSpawnPoint != null)
        {
            return weaponSpawnPoint.position;
        }

        Transform referenceTransform = transform.parent != null ? transform.parent : transform;
        return referenceTransform.TransformPoint(weaponSpawnOffset);
    }

    private VRWeapon ConfigureGrabbableWeapon(GameObject weaponObj, Vector3 spawnPos)
    {
        // Upewnij się, że broń ma wypukły Collider (wymagane przez dynamiczny Rigidbody i XR Grab)
        MeshCollider[] meshColliders = weaponObj.GetComponentsInChildren<MeshCollider>(true);
        foreach (MeshCollider mc in meshColliders)
        {
            mc.convex = true;
        }

        if (weaponObj.GetComponentInChildren<Collider>(true) == null)
        {
            BoxCollider box = weaponObj.AddComponent<BoxCollider>();
            Renderer[] renderers = weaponObj.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
                box.center = weaponObj.transform.InverseTransformPoint(bounds.center);
                Vector3 lossy = weaponObj.transform.lossyScale;
                box.size = new Vector3(
                    lossy.x != 0f ? bounds.size.x / Mathf.Abs(lossy.x) : bounds.size.x,
                    lossy.y != 0f ? bounds.size.y / Mathf.Abs(lossy.y) : bounds.size.y,
                    lossy.z != 0f ? bounds.size.z / Mathf.Abs(lossy.z) : bounds.size.z
                );
            }
        }

        Rigidbody rb = weaponObj.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = weaponObj.AddComponent<Rigidbody>();
        }
        rb.mass = 1.5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        XRGrabInteractable grab = weaponObj.GetComponent<XRGrabInteractable>();
        if (grab == null)
        {
            grab = weaponObj.AddComponent<XRGrabInteractable>();
        }
        grab.useDynamicAttach = true;
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grab.throwOnDetach = true;
        grab.smoothPosition = true;
        grab.smoothRotation = true;

        VRWeapon vrWeapon = weaponObj.GetComponent<VRWeapon>();
        if (vrWeapon == null)
        {
            vrWeapon = weaponObj.AddComponent<VRWeapon>();
        }
        vrWeapon.InitializeFromChest(spawnPos);

        return vrWeapon;
    }

    private void HandleWeaponClaimed(VRWeapon claimedWeapon)
    {
        if (claimedWeapon != null)
        {
            claimedWeapon.OnFirstGrabbed -= HandleWeaponClaimed;
        }

        if (currentUnclaimedWeapon == claimedWeapon)
        {
            currentUnclaimedWeapon = null;
        }
    }

    private void ClearUnclaimedWeapon()
    {
        if (currentUnclaimedWeapon != null)
        {
            currentUnclaimedWeapon.OnFirstGrabbed -= HandleWeaponClaimed;
            if (!currentUnclaimedWeapon.HasBeenGrabbed)
            {
                Destroy(currentUnclaimedWeapon.gameObject);
            }
            currentUnclaimedWeapon = null;
        }
    }

    // Pomocniczo do szybkiego testu myszką w Game view / Editorze
    private void OnMouseDown()
    {
        Interact();
    }
}
