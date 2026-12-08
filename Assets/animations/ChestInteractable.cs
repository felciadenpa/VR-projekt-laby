using UnityEngine;

public class ChestInteractable : MonoBehaviour
{
    [Header("Referencje")]
    [SerializeField] private Animator Chest_Lid;
    [SerializeField] private ParticleSystem ChestOpenParticle;
    [SerializeField] private string openTriggerName = "OpenTrigger";

    private bool isOpened = false;

    public void Interact()
    {
        if (isOpened) return;

        isOpened = true;

        if (Chest_Lid != null)
        {
            Chest_Lid.SetTrigger(openTriggerName);
        }

        if (ChestOpenParticle != null)
        {
            ChestOpenParticle.Play();
        }
    }

    // Pomocniczo do szybkiego testu myszką w Game view / Editorze
    private void OnMouseDown()
    {
        Interact();
    }
}
