using UnityEngine;
using System.Collections;

public sealed class MemorialGlance : MonoBehaviour
{
    public Transform eye;
    bool played;
    public IEnumerator Finale(Camera view)
    {
        if(played || !eye || !view)yield break;
        played=true;
        Quaternion start=eye.localRotation;
        Vector3 focus=eye.position;
        for(float t=0;t<2.1f;t+=Time.unscaledDeltaTime)
        {
            var pos=focus+transform.forward*Mathf.Lerp(1.45f,.85f,Mathf.SmoothStep(0,1,t/2.1f))+transform.right*.14f;
            view.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(focus-pos));
            float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,.87f,t));
            eye.localRotation=start;
            eye.Rotate(transform.up,17*turn,Space.World);
            yield return null;
        }
    }
}
