using UnityEngine;
using UnityEngine.Rendering;

// Each sensor casts light on the world. The tapered ribbon shows its path in the air.
public sealed class CombatSearchlight : MonoBehaviour
{
    Light lamp;
    Transform flare,owner;
    LineRenderer shaft;
    MaterialPropertyBlock props;
    readonly RaycastHit[] hits=new RaycastHit[16];
    public void Build(Transform actor, Material material){
        owner=actor;
        lamp=gameObject.AddComponent<Light>();
        lamp.type=LightType.Spot;
        lamp.innerSpotAngle=7;lamp.spotAngle=15;
        lamp.range=48;lamp.color=new Color(.39f,.68f,1);
        lamp.shadows=LightShadows.None;
        flare=PlasmaCharge.Glow(transform);
        flare.gameObject.layer=gameObject.layer;
        shaft=gameObject.AddComponent<LineRenderer>();
        shaft.sharedMaterial=material;
        shaft.positionCount=2;shaft.useWorldSpace=false;
        shaft.shadowCastingMode=ShadowCastingMode.Off;
        shaft.receiveShadows=false;
        shaft.SetPosition(0,Vector3.zero);
        props=new MaterialPropertyBlock();
        Illuminate(0,false);
    }
    public void Illuminate(float strength,bool preview){
        bool lit=strength>.001f;
        lamp.enabled=lit && !preview;
        shaft.enabled=lit;
        flare.gameObject.SetActive(lit);
        if(!lit)return;
        props??=new MaterialPropertyBlock();
        float length=preview?7:lamp.range;
        if(!preview){
            int count=Physics.RaycastNonAlloc(transform.position,transform.forward,hits,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(!hits[i].transform.IsChildOf(owner))length=Mathf.Min(length,hits[i].distance);
        }
        lamp.intensity=85*strength;
        flare.localScale=Vector3.one*(.115f*strength);
        shaft.SetPosition(1,Vector3.forward*(length/Mathf.Max(.001f,transform.lossyScale.z)));
        shaft.startWidth=.19f;shaft.endWidth=.19f+length*.21f;
        props.SetFloat("_Strength",strength);
        shaft.SetPropertyBlock(props);
    }
}