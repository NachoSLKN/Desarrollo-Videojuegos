using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class GiantProjectile : MonoBehaviour
{
    private Transform owner;
    private Vector3 direction;
    private bool plasma;
    private float lifetime = 2f;
    private static Material plasmaMaterial, explosiveMaterial;

    public static void Spawn(Transform owner, Vector3 position, Vector3 direction, bool plasma)
    {
        var model = GameObject.CreatePrimitive(plasma ? PrimitiveType.Sphere : PrimitiveType.Capsule);
        model.name = plasma ? "Plasma verde" : "Misil de cómic";
        model.GetComponent<Collider>().enabled = false;
        model.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, direction));
        model.transform.localScale = plasma ? Vector3.one * 0.3f : new Vector3(0.11f, 0.23f, 0.11f);
        float size=Mathf.Max(1f,owner.lossyScale.y);
        model.transform.localScale*=size;
        Material material = GetMaterial(plasma);
        var renderer = model.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        if(plasma){
            PlasmaCharge.Glow(model.transform).localScale=Vector3.one*4.4f;
            var glow=model.AddComponent<Light>();
            glow.range=1.2f*size;
            glow.color=new Color(.14f,1,.48f);
            glow.intensity=2;
            Accent(model.transform,PrimitiveType.Sphere,Vector3.zero,new Vector3(.73f,1.3f,.73f),true);
        }else{
            Accent(model.transform,PrimitiveType.Cylinder,Vector3.zero,new Vector3(1.05f,.32f,1.05f),false);
            for(int i=0;i<4;i++){
                var fin=Accent(model.transform,PrimitiveType.Cube,Vector3.zero,new Vector3(.72f,.28f,.13f),false);
                fin.localRotation=Quaternion.Euler(0,90*i,0);
                fin.localPosition=fin.localRotation*new Vector3(.62f,-.64f,0);
            }
            Accent(model.transform,PrimitiveType.Sphere,Vector3.down*.99f,new Vector3(.63f,.85f,.63f),true);
        }
        var trail = model.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = plasma ? 0.22f : 0.15f;
        trail.startWidth = plasma ? 0.23f : 0.09f;
        trail.startWidth*=size;
        trail.endWidth = 0.02f*size;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        var projectile = model.AddComponent<GiantProjectile>();
        projectile.owner = owner;
        projectile.direction = direction;
        projectile.plasma = plasma;
    }

    static Material graphite,white;
    static Transform Accent(Transform parent,PrimitiveType shape,Vector3 local,Vector3 scale,bool hot)
    {
        var obj=GameObject.CreatePrimitive(shape);
        obj.GetComponent<Collider>().enabled=false;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=local;
        obj.transform.localScale=scale;
        if(!graphite){
            graphite=new Material(GetMaterial(false)){color=new Color(.12f,.09f,.16f)};
            white=new Material(graphite){color=new Color(1.5f,1.5f,.95f)};
        }
        var render=obj.GetComponent<Renderer>();
        render.sharedMaterial=hot?white:graphite;
        render.shadowCastingMode=ShadowCastingMode.Off;
        return obj.transform;
    }

    private static Material GetMaterial(bool plasma)
    {
        Material material = plasma ? plasmaMaterial : explosiveMaterial;
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor", plasma ? new Color(0.17f, 1.8f, 0.25f) : new Color(1.7f, 0.55f, 0.12f));
        if (plasma) plasmaMaterial = material;
        else explosiveMaterial = material;
        return material;
    }

    private void Update()
    {
        float step = Time.deltaTime;
        lifetime -= step;
        if (lifetime <= 0f || !owner) { Destroy(gameObject); return; }
        float length = (plasma ? 22f : 27f) * step;
        RaycastHit closest = default;
        foreach (var hit in Physics.SphereCastAll(transform.position, plasma ? 0.12f : 0.06f, direction, length, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(owner)) continue;
            if (!closest.collider || hit.distance < closest.distance) closest = hit;
        }
        if (!closest.collider)
        {
            transform.position += direction * length;
            return;
        }
        ResolveImpact(closest);
    }

    private void ResolveImpact(RaycastHit hit)
    {
        StreetSignals.Emit(this, plasma ? StreetSignals.Kind.Shot : StreetSignals.Kind.Blast, hit.point);
        if (plasma)
        {
            hit.collider.GetComponentInParent<IEyeBeamDamageReceiver>()?.TakeBeamDamage(80f, hit.point, direction);
        }
        else
        {
            var damaged = new HashSet<IEyeBeamDamageReceiver>();
            var bodies = new HashSet<Rigidbody>();
            foreach (var target in Physics.OverlapSphere(hit.point, 2.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (target.transform.IsChildOf(owner)) continue;
                var receiver = target.GetComponentInParent<IEyeBeamDamageReceiver>();
                if (receiver != null && damaged.Add(receiver)) receiver.TakeBeamDamage(85f, hit.point, direction);
                var body = target.attachedRigidbody;
                if (body && !body.isKinematic && bodies.Add(body))
                    body.AddExplosionForce(6f, hit.point, 2.2f, 0.35f, ForceMode.Impulse);
            }
        }
        gameObject.SetActive(false);
        var burst = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        burst.name = plasma ? "Impacto de plasma" : "Fogonazo explosivo";
        burst.GetComponent<Collider>().enabled = false;
        burst.transform.position = hit.point;
        burst.transform.localScale = Vector3.one * (plasma ? 0.55f : 0.8f);
        burst.GetComponent<Renderer>().sharedMaterial = GetMaterial(plasma);
        Destroy(burst, 0.1f);
        Destroy(gameObject);
    }
}
