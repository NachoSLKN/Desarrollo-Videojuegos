using UnityEngine;
using System.Collections;

// Only explicitly registered traffic and destructible facades use this presentation.
public sealed class FractureBurn : MonoBehaviour
{
    public bool vehicle;
    [Min(2)] public float burnSeconds=8;
    public bool Busy {get;private set;}
    FractureBurn debris;
    Material soot,flame;

    public void Ignite()
    {
        if(debris)Destroy(debris.gameObject);
        debris=new GameObject(vehicle?"Crushed chassis":"Smouldering rubble").AddComponent<FractureBurn>();
        debris.transform.SetParent(transform.parent,true);
        debris.transform.SetPositionAndRotation(transform.position,transform.rotation);
        debris.soot=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(.14f,.145f,.16f)};
        if(vehicle)
        {
            var wreck=new GameObject("Buckled panels").transform;
            wreck.SetParent(debris.transform,false);
            int budget=24;
            foreach(var part in GetComponentsInChildren<MeshFilter>())
            {
                if(!part.sharedMesh||!part.TryGetComponent<MeshRenderer>(out var mr)||!mr.enabled)continue;
                var panel=new GameObject("Panel",typeof(MeshFilter),typeof(MeshRenderer));
                panel.transform.SetPositionAndRotation(part.transform.position,part.transform.rotation);
                panel.transform.localScale=part.transform.lossyScale;
                panel.transform.SetParent(wreck,true);
                panel.GetComponent<MeshFilter>().sharedMesh=part.sharedMesh;
                var slots=mr.sharedMaterials;
                for(int i=0;i<slots.Length;i++)slots[i]=debris.soot;
                panel.GetComponent<MeshRenderer>().sharedMaterials=slots;
                if(--budget==0)break;
            }
            wreck.localScale=new Vector3(1,.49f,.87f);
            wreck.localRotation=Quaternion.Euler(4,0,9);
        }
        else
        {
            debris.transform.position-=Vector3.up*transform.lossyScale.y*1.25f;
            for(int i=0;i<6;i++)
            {
                var chunk=debris.Shape(PrimitiveType.Cube,debris.soot);
                chunk.localPosition=new Vector3(Mathf.Cos(i*4),0,Mathf.Sin(i*4))*1.55f;
                chunk.localRotation=Quaternion.Euler(i*17,i*31,12);
                chunk.localScale=new Vector3(2,.6f,1);
            }
        }
        Busy=true;
        debris.StartCoroutine(debris.Burn(this,burnSeconds,vehicle?1:2));
    }

    Transform Shape(PrimitiveType type,Material finish)
    {
        var o=GameObject.CreatePrimitive(type);
        var c=o.GetComponent<Collider>();c.enabled=false;Destroy(c);
        o.transform.SetParent(transform,false);
        var r=o.GetComponent<Renderer>();
        r.sharedMaterial=finish;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return o.transform;
    }

    IEnumerator Burn(FractureBurn source,float duration,float scale)
    {
        var flash=new GameObject("Impact flash").AddComponent<Light>();
        flash.transform.SetParent(transform,false);
        flash.transform.localPosition=Vector3.up*scale;
        flash.color=new Color(1,.51f,.21f);
        flash.range=6*scale;flash.intensity=8;
        yield return new WaitForSeconds(.16f);
        Destroy(flash.gameObject);
        flame=new Material(Resources.Load<Material>("CourseFire"));
        flame.SetColor("_BaseCoior",new Color(17,4.1f,.12f));
        var flames=new Transform[3];
        var smoke=new Transform[7];
        for(int i=0;i<3;i++)flames[i]=Shape(PrimitiveType.Quad,flame);
        for(int i=0;i<7;i++)smoke[i]=Shape(PrimitiveType.Sphere,soot);
        for(float t=0;t<duration+3;t+=Time.deltaTime)
        {
            var cam=Camera.main;
            float heat=Mathf.Clamp01((duration-t)/2);
            for(int i=0;i<3;i++)
            {
                var f=flames[i];
                float h=scale*heat*(2.65f+.29f*Mathf.Sin(11*t+i));
                f.localPosition=new Vector3((i-1)*.43f*scale,.72f+h*.55f,scale*.6f);
                f.localScale=new Vector3(h*.74f,h,1);
                if(cam)f.rotation=cam.transform.rotation;
            }
            for(int i=0;i<7;i++)
            {
                float age=Mathf.Repeat(t-i*.39f,2.73f);
                float size=t<i*.39f||t-age>duration?0:Mathf.Sin(age*1.15f)*(.27f+age*.21f);
                smoke[i].localScale=Vector3.one*(scale*size);
                smoke[i].localPosition=new Vector3(age*.54f+.36f*Mathf.Sin(i*5),1.5f+age*1.52f,.53f)*scale;
            }
            yield return null;
        }
        foreach(var f in flames)Destroy(f.gameObject);
        foreach(var puff in smoke)Destroy(puff.gameObject);
        Destroy(flame);
        if(source)source.Busy=false;
        if(!source || source.vehicle)Destroy(gameObject,32);
    }
    void OnDestroy()
    {
        if(soot)Destroy(soot);
        if(flame)Destroy(flame);
    }
}
