using UnityEngine;

public class BotonPuertaDB : MonoBehaviour
{
    public Animator anim;
    private bool isOpen = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Mano"))
            Interact();
    }

    public void Interact()
    {
        if (isOpen) return;
        if (anim == null)
        {
            Debug.LogWarning("BotonPuertaDB: asigna el Animator.", this);
            return;
        }
        anim.Play("AnimacionPuertaDeslizanteAbrir");
        FindFirstObjectByType<ListaObjetivosCasa>()?.CompletarPuerta();
        isOpen = true;
    }

    public void ToggleFromControl()
    {
        if (!isOpen)
            Interact();
        else if (anim != null)
        {
            anim.Play("AnimacionPuertaDeslizanteCerrar");
            isOpen = false;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Mano") || !isOpen) return;
        if (anim == null) return;
        anim.Play("AnimacionPuertaDeslizanteCerrar");
        isOpen = false;
    }
}
