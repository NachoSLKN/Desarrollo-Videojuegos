using UnityEngine;
using UnityEngine.Rendering;

// Follows the animated arm without changing its bones or the actor's materials.
public sealed class PlasmaCharge : MonoBehaviour
{
    readonly Transform[] coils=new Transform[5];
    Transform ball;
    Light illumination;
    static Material halo;
    static Mesh quad;

    public static Transform Glow(Transform parent)
    {
        if(!halo)
        {
            var shader=Resources.Load<Shader>("GiantPlasma");
            halo=new Material(shader){name="Plasma halo",hideFlags=HideFlags.HideAndDontSave};
        }
        if(!quad)
        {
            quad=new Mesh{name="Plasma billboard",hideFlags=HideFlags.HideAndDontSave};
            quad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(.5f,.5f),new Vector3(-.5f,.5f)};
            quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            quad.triangles=new[]{0,1,2,2,3,0};
            quad.bounds=new Bounds(Vector3.zero,Vector3.one*1.5f);
        }
        var obj=new GameObject("Plasma halo",typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(parent,false);
        obj.GetComponent<MeshFilter>().sharedMesh=quad;
        var renderer=obj.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=halo;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        return obj.transform;
    }

    void Awake()
    {
        for(int i=0;i<coils.Length;i++)coils[i]=Glow(transform);
        ball=Glow(transform);
        illumination=ball.gameObject.AddComponent<Light>();
        illumination.color=new Color(.53f,1,.28f);
        illumination.shadows=LightShadows.None;
    }

    public Vector3 Draw(Vector3 start,Vector3 axis,float charge)
    {
        float length=axis.magnitude*.7f;
        float pulse=1+.045f*Mathf.Sin(charge*34);
        for(int i=0;i<coils.Length;i++)
        {
            float u=(i+1f)/6;
            float on=Mathf.SmoothStep(0,1,(charge-u*.56f)*5);
            coils[i].position=start+axis*u;
            coils[i].localScale=Vector3.one*(length*1.52f*on*pulse);
        }
        ball.position=start+axis*1.27f;
        float fill=Mathf.SmoothStep(0,1,(charge-.22f)/.78f);
        ball.localScale=Vector3.one*(length*3.1f*fill*pulse);
        illumination.range=length*2;
        illumination.intensity=length*length*3*fill;
        return ball.position;
    }
}
