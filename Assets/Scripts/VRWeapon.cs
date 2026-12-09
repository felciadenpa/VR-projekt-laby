using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Interfejs dla przyszłych wrogów lub obiektów zniszczalnych.
/// Wystarczy zaimplementować IDamageable na skrypcie wroga, a broń VR sama zada mu obrażenia przy uderzeniu.
/// </summary>
public interface IDamageable
{
    void TakeDamage(float damage, Vector3 hitPoint, Vector3 hitVelocity);
}

/// <summary>
/// Komponent broni VR: obsługuje prezentację broni nad otwartą skrzynią przed podniesieniem,
/// przełączanie fizyki po złapaniu oraz zadawanie obrażeń przy zamachu (gotowe pod przyszłych wrogów).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class VRWeapon : MonoBehaviour
{
    [Header("Statystyki broni (pod przyszłą walkę)")]
    public float baseDamage = 25f;
    [Tooltip("Minimalna prędkość zamachu (m/s), żeby uderzenie zadało obrażenia.")]
    public float minSwingSpeed = 0.6f;
    [Tooltip("Minimalny odstęp (sekundy) między kolejnymi trafieniami tej samej broni.")]
    public float hitCooldown = 0.25f;
    [Tooltip("Czas (s) po rzuceniu bronią, w którym rzucona broń nadal zadaje obrażenia.")]
    public float thrownDamageWindow = 3.0f;

    [Header("Prezentacja w skrzyni (przed pierwszym podniesieniem)")]
    public bool showcaseFloatUntilGrabbed = true;
    public float showcaseRotationSpeed = 45f;
    public float showcaseBobHeight = 0.04f;
    public float showcaseBobSpeed = 2.2f;

    public bool IsHeld { get; private set; }
    public bool HasBeenGrabbed { get; private set; }
    public float CurrentSwingSpeed { get; private set; }

    public event Action<VRWeapon> OnFirstGrabbed;

    private Rigidbody rb;
    private XRGrabInteractable grabInteractable;
    private Vector3 previousPosition;
    private Vector3 showcaseBasePosition;
    private float showcaseTimer;
    private float lastHitTime = -999f;
    private float lastReleaseTime = -999f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grabInteractable = GetComponent<XRGrabInteractable>();
        previousPosition = transform.position;
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(HandleGrabbed);
            grabInteractable.selectExited.AddListener(HandleReleased);
        }
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(HandleGrabbed);
            grabInteractable.selectExited.RemoveListener(HandleReleased);
        }
    }

    public void InitializeFromChest(Vector3 spawnPosition)
    {
        showcaseBasePosition = spawnPosition;
        transform.position = spawnPosition;
        previousPosition = spawnPosition;
        baseDamage = EstimateDefaultDamage(gameObject.name);

        if (showcaseFloatUntilGrabbed && rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    private void Update()
    {
        // Delikatne unoszenie się i obrót broni nad skrzynią dopóki gracz jej nie złapie
        if (showcaseFloatUntilGrabbed && !HasBeenGrabbed)
        {
            showcaseTimer += Time.deltaTime;
            float yOffset = Mathf.Sin(showcaseTimer * showcaseBobSpeed) * showcaseBobHeight;
            transform.position = showcaseBasePosition + Vector3.up * yOffset;
            transform.Rotate(Vector3.up, showcaseRotationSpeed * Time.deltaTime, Space.World);
        }
    }

    private void FixedUpdate()
    {
        if (Time.fixedDeltaTime > 0f)
        {
            CurrentSwingSpeed = (transform.position - previousPosition).magnitude / Time.fixedDeltaTime;
        }
        previousPosition = transform.position;
    }

    private void HandleGrabbed(SelectEnterEventArgs args)
    {
        IsHeld = true;

        if (!HasBeenGrabbed)
        {
            HasBeenGrabbed = true;
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
            OnFirstGrabbed?.Invoke(this);
        }
    }

    private void HandleReleased(SelectExitEventArgs args)
    {
        IsHeld = false;
        lastReleaseTime = Time.time;
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        bool recentlyThrown = (Time.time - lastReleaseTime) <= thrownDamageWindow;
        if (!IsHeld && !recentlyThrown) return;
        if (Time.time - lastHitTime < hitCooldown) return;
        if (CurrentSwingSpeed < minSwingSpeed) return;

        IDamageable damageable = collision.collider.GetComponentInParent<IDamageable>();
        if (damageable == null) return;

        lastHitTime = Time.time;
        Vector3 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        Vector3 hitVelocity = collision.relativeVelocity;
        float scaledDamage = baseDamage * Mathf.Clamp(CurrentSwingSpeed / 2.5f, 0.75f, 2.0f);

        damageable.TakeDamage(scaledDamage, hitPoint, hitVelocity);
    }

    private static float EstimateDefaultDamage(string weaponName)
    {
        string lower = weaponName.ToLowerInvariant();
        if (lower.Contains("greatsword") || lower.Contains("halberd") || lower.Contains("warhammer") || lower.Contains("sledgehammer") || lower.Contains("guisarme"))
            return 40f;
        if (lower.Contains("mace") || lower.Contains("spear"))
            return 30f;
        if (lower.Contains("sword"))
            return 25f;
        if (lower.Contains("dagger"))
            return 15f;
        if (lower.Contains("shield"))
            return 10f;
        return 20f;
    }
}
