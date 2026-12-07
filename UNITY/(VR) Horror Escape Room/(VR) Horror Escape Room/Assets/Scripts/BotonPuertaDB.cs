using UnityEngine;

public class BotonPuertaDB : MonoBehaviour
{
    public Animator anim;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Mano"))
            Interact();
    }

    public void Interact()
    {
        if (anim)
            FindFirstObjectByType<ListaObjetivosCasa>()?.CompletarPuerta();
    }

    // Retains the callback serialized on the existing XR control.
    public void ToggleFromControl() => Interact();
}
