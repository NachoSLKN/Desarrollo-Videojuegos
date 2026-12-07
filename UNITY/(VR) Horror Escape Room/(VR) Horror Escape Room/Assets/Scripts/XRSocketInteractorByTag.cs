
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class XRSocketInteractorByTag : XRSocketInteractor
{
    [SerializeField] private string msTargetTag;

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return interactable != null
            && base.CanSelect(interactable)
            && interactable.transform.CompareTag(msTargetTag);
    }
}
