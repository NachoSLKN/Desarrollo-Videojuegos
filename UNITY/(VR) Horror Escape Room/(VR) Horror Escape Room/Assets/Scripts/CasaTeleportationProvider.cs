using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

public sealed class CasaTeleportationProvider : TeleportationProvider
{
    [SerializeField] private CasaEscapeFlow escapeFlow;

    public override bool QueueTeleportRequest(TeleportRequest request)
    {
        return isActiveAndEnabled && escapeFlow && escapeFlow.CanTeleport(request.destinationPosition) &&
            base.QueueTeleportRequest(request);
    }
}
