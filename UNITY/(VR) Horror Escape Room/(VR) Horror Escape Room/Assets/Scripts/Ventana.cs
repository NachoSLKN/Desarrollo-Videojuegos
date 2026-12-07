
using UnityEngine;

public class Ventana : MonoBehaviour
{
    public Animator anim;
    public Animator Fantasma;

    private bool isOpen = false;
    public bool IsOpen => isOpen;
    public event System.Action Opened;
    public bool isGhostWindow = false;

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
            Debug.LogWarning("Ventana: falta asignar el Animator.", this);
            return;
        }

        anim.Play("VentanaAbierta");
        isOpen = true;

        ListaObjetivosCasa objetivos =
            FindFirstObjectByType<ListaObjetivosCasa>();

        if (objetivos != null)
            objetivos.CompletarVentana();

        if (isGhostWindow)
        {
            if (Fantasma != null)
            {
                Fantasma.Play("FantasmaIdleBucle");

                if (objetivos != null)
                    objetivos.CompletarFantasma();
            }
            else
            {
                Debug.LogWarning(
                    "Ventana: falta asignar el Animator del fantasma.",
                    this
                );
            }
        }
        Opened?.Invoke();
    }
}
