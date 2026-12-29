using UnityEngine;

public class RagdollController : MonoBehaviour
{
    [Header("Main Components")]
    public Animator animator;

    private Rigidbody[] ragdollRigidbodies;
    private Collider[] ragdollColliders;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        ragdollRigidbodies =
            GetComponentsInChildren<Rigidbody>();

        ragdollColliders =
            GetComponentsInChildren<Collider>();

        SetRagdollActive(false);
    }

    public void ActivateRagdoll()
    {
        if (animator != null)
        {
            animator.enabled = false;
        }

        SetRagdollActive(true);
    }

    private void SetRagdollActive(bool active)
    {
        foreach (Rigidbody body in ragdollRigidbodies)
        {
            body.isKinematic = !active;
            body.useGravity = active;
        }

        foreach (Collider bodyCollider in ragdollColliders)
        {
            // Dejamos intacto el collider principal del NPC.
            if (bodyCollider.gameObject == gameObject)
            {
                continue;
            }

            bodyCollider.enabled = active;
        }
    }
}