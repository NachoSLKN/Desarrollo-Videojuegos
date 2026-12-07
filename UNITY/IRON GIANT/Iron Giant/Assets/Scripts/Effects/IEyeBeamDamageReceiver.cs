using UnityEngine;

/// <summary>Receives damage from the existing eye-beam raycast.</summary>
public interface IEyeBeamDamageReceiver
{
    void TakeBeamDamage(float damage, Vector3 hitPoint, Vector3 beamDirection);
}