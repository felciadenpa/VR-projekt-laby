using UnityEngine;

public class HeartPulse : MonoBehaviour
{
    // Maksymalny i minimalny rozmiar serca
    public float maxScale = 1.15f;
    public float minScale = 0.85f;

    // Prędkość pulsowania
    public float pulseSpeed = 2f;

    private Vector3 originalScale;

    void Start()
    {
        // Zapisujemy oryginalną skalę obiektu na start
        originalScale = transform.localScale;
    }

    void Update()
    {
        // Używamy funkcji PingPong, która odbija się między 0 a 1
        float scaleMultiplier = Mathf.Lerp(minScale, maxScale, Mathf.PingPong(Time.time * pulseSpeed, 1f));

        // Aplikujemy nową skalę do obiektu
        transform.localScale = originalScale * scaleMultiplier;
    }
}