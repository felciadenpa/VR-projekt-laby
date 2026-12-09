using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Płynnie otwiera i zamyka drzwi po kliknięciu w VR (XRSimpleInteractable) lub myszką w edytorze.
/// </summary>
public class DoorInteractable : MonoBehaviour
{
    [Header("Ustawienia otwierania drzwi")]
    [Tooltip("Kąt otwarcia drzwi w stopniach wokół osi Y.")]
    [SerializeField] private float openAngle = 95f;
    [Tooltip("Zaznacz, jeśli drzwi mają otwierać się w drugą stronę.")]
    [SerializeField] private bool invertDirection = false;
    [Tooltip("Prędkość płynnego obracania drzwi.")]
    [SerializeField] private float openSpeed = 4f;
    [SerializeField] private float toggleCooldown = 0.35f;

    private bool isOpen = false;
    private float lastToggleTime = -999f;
    private Quaternion closedLocalRotation;
    private Quaternion openLocalRotation;
    private XRSimpleInteractable simpleInteractable;

    private void Awake()
    {
        closedLocalRotation = transform.localRotation;
        RecalculateOpenRotation();

        simpleInteractable = GetComponent<XRSimpleInteractable>();
        if (simpleInteractable == null)
        {
            simpleInteractable = gameObject.AddComponent<XRSimpleInteractable>();
        }
    }

    private void OnEnable()
    {
        if (simpleInteractable != null)
        {
            simpleInteractable.selectEntered.AddListener(OnSelectEntered);
        }
    }

    private void OnDisable()
    {
        if (simpleInteractable != null)
        {
            simpleInteractable.selectEntered.RemoveListener(OnSelectEntered);
        }
    }

    private void RecalculateOpenRotation()
    {
        float signedAngle = invertDirection ? -openAngle : openAngle;
        openLocalRotation = closedLocalRotation * Quaternion.Euler(0f, signedAngle, 0f);
    }

    private void Update()
    {
        Quaternion target = isOpen ? openLocalRotation : closedLocalRotation;
        if (Quaternion.Angle(transform.localRotation, target) > 0.05f)
        {
            transform.localRotation = Quaternion.Slerp(transform.localRotation, target, Time.deltaTime * openSpeed);
        }
        else
        {
            transform.localRotation = target;
        }
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        Interact();
    }

    public void Interact()
    {
        if (Time.time - lastToggleTime < toggleCooldown) return;
        lastToggleTime = Time.time;

        RecalculateOpenRotation();
        isOpen = !isOpen;
    }

    // Do szybkiego testowania kliknięciem myszki w Game View
    private void OnMouseDown()
    {
        Interact();
    }
}
