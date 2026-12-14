using UnityEngine;
using System;

public static class StreetSignals
{
    public enum Kind { Blast, Collapse, Shot, War, Hit, Witness, Report }
    public static event Action<Component,Kind,Vector3> Raised;
    public static void Emit(Component source,Kind kind,Vector3 point)
    {
        if(kind is Kind.Blast or Kind.Collapse || (kind==Kind.Shot && source is GiantProjectile))
            ExplosionSlowMotion.Trigger();
        Raised?.Invoke(source,kind,point);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Raised=null;
}
