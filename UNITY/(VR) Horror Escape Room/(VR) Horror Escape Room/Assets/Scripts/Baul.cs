using UnityEngine;

public class Baul : MonoBehaviour
{
    public Animator anim;
    [SerializeField] private PuertaDeslizanteZona roomDoor;
    private bool isOpen;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Mano"))
            Interact();
    }

    public void Interact()
    {
        if (isOpen || !anim || (roomDoor && !roomDoor.CanOpenChest)) return;

        isOpen = true;
        anim.Play("baul");
        FindFirstObjectByType<ListaObjetivosCasa>()?.CompletarBaul();
    }

    public void RestoreOpen()
    {
        if (isOpen || !anim) return;
        isOpen = true;
        anim.Play("baul", 0, 1f);
    }
}
