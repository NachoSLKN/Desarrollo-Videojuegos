using UnityEngine;

public class Baul : MonoBehaviour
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
            Debug.LogWarning("Baul: asigna el Animator en el Inspector.", this);
            return;
        }
        anim.Play("baul");
        FindFirstObjectByType<ListaObjetivosCasa>()?.CompletarBaul();
        isOpen = true;
    }
}
