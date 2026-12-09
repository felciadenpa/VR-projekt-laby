using System.Collections;
using UnityEngine;

/// <summary>
/// Przykładowy wróg kompatybilny z VRWeapon (IDamageable).
/// Po otrzymaniu wystarczających obrażeń rozpada się na fizyczne kawałki i wypisuje wygraną w konsoli.
/// </summary>
public class EnemyTarget : MonoBehaviour, IDamageable
{
    [Header("Zdrowie wroga")]
    [Tooltip("Ile obrażeń wróg musi przyjąć, żeby się rozpaść (domyślnie 15 = 1 celne uderzenie bronią ze skrzyni).")]
    public float maxHealth = 15f;
    public string winConsoleMessage = "WYGRYWASZ! Wróg został pokonany!";

    [Header("Efekt rozwalenia na części")]
    public int pieceCount = 14;
    public float explosionForce = 5.5f;
    public float explosionRadius = 2.5f;
    public float upwardModifier = 0.8f;
    public float debrisLifetime = 6f;

    [Header("Efekt trafienia (gdy HP > 0)")]
    public Color hitFlashColor = Color.red;
    public float hitFlashDuration = 0.12f;

    private float currentHealth;
    private bool isDestroyed;
    private Renderer enemyRenderer;
    private Material originalMaterial;

    private void Awake()
    {
        currentHealth = maxHealth;
        enemyRenderer = GetComponentInChildren<Renderer>();
        if (enemyRenderer != null)
        {
            originalMaterial = enemyRenderer.sharedMaterial;
        }
    }

    public void TakeDamage(float damage, Vector3 hitPoint, Vector3 hitVelocity)
    {
        if (isDestroyed) return;

        currentHealth -= damage;
        Debug.Log($"[Enemy] Trafienie za {damage:F1} obrażeń! Pozostałe HP: {Mathf.Max(0f, currentHealth):F1}");

        if (currentHealth <= 0f)
        {
            Shatter(hitPoint, hitVelocity);
        }
        else
        {
            StartCoroutine(FlashHit());
        }
    }

    private IEnumerator FlashHit()
    {
        if (enemyRenderer == null) yield break;

        Material instanceMat = enemyRenderer.material;
        Color prevColor = instanceMat.HasProperty("_BaseColor")
            ? instanceMat.GetColor("_BaseColor")
            : instanceMat.color;

        if (instanceMat.HasProperty("_BaseColor"))
            instanceMat.SetColor("_BaseColor", hitFlashColor);
        else
            instanceMat.color = hitFlashColor;

        yield return new WaitForSeconds(hitFlashDuration);

        if (enemyRenderer != null && !isDestroyed)
        {
            if (instanceMat.HasProperty("_BaseColor"))
                instanceMat.SetColor("_BaseColor", prevColor);
            else
                instanceMat.color = prevColor;
        }
    }

    private void Shatter(Vector3 hitPoint, Vector3 hitVelocity)
    {
        isDestroyed = true;

        Debug.Log(winConsoleMessage);

        Bounds bounds = enemyRenderer != null
            ? enemyRenderer.bounds
            : new Bounds(transform.position, transform.lossyScale);

        GameObject debrisParent = new GameObject($"{gameObject.name}_Debris");
        debrisParent.transform.position = bounds.center;

        for (int i = 0; i < pieceCount; i++)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = $"Shard_{i}";
            piece.transform.SetParent(debrisParent.transform);

            Vector3 randomOffset = new Vector3(
                Random.Range(-bounds.extents.x * 0.7f, bounds.extents.x * 0.7f),
                Random.Range(-bounds.extents.y * 0.8f, bounds.extents.y * 0.8f),
                Random.Range(-bounds.extents.z * 0.7f, bounds.extents.z * 0.7f)
            );
            piece.transform.position = bounds.center + randomOffset;
            piece.transform.rotation = Random.rotation;

            float baseSize = Mathf.Max(0.12f, Mathf.Min(bounds.size.x, bounds.size.z) * 0.32f);
            piece.transform.localScale = new Vector3(
                baseSize * Random.Range(0.6f, 1.4f),
                baseSize * Random.Range(0.6f, 1.5f),
                baseSize * Random.Range(0.6f, 1.4f)
            );

            if (originalMaterial != null)
            {
                Renderer pieceRenderer = piece.GetComponent<Renderer>();
                if (pieceRenderer != null)
                {
                    pieceRenderer.sharedMaterial = originalMaterial;
                }
            }

            Rigidbody pieceRb = piece.AddComponent<Rigidbody>();
            pieceRb.mass = 0.4f;
            pieceRb.AddExplosionForce(explosionForce, hitPoint, explosionRadius, upwardModifier, ForceMode.Impulse);
            pieceRb.AddForce(Vector3.ClampMagnitude(hitVelocity * 0.35f, 6f), ForceMode.Impulse);
            pieceRb.AddTorque(Random.insideUnitSphere * 8f, ForceMode.Impulse);
        }

        if (debrisLifetime > 0f)
        {
            Destroy(debrisParent, debrisLifetime);
        }

        Destroy(gameObject);
    }
}
