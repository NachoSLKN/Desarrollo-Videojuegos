using UnityEngine;

public sealed class StreetPopulation : MonoBehaviour
{
    [System.Serializable]
    public struct Resident
    {
        public StreetSense prefab;
        public StreetProfile profile;
        public float lane, start;
    }
    Material residentsInk;
    void OnDestroy(){if(residentsInk)Destroy(residentsInk);}

    void Dress(StreetSense actor,string model)
    {
        var prefab=Resources.Load<GameObject>("RockwellResidents/mesh_office_"+model+"01");
        if(!prefab)return;
        if(!residentsInk)
        {
            residentsInk=new Material(GiantAppearance.Shared.metal.shader){color=Color.white};
            residentsInk.mainTexture=Resources.Load<Texture2D>("RockwellResidents/Textures/texture_01");
            RockwellRoadside.Style(residentsInk);
            residentsInk.SetFloat("_StrokeWidth",.003f);
        }
        foreach(var old in actor.GetComponentsInChildren<MeshRenderer>())
            old.enabled=false;
        var body=Instantiate(prefab,actor.transform,false);
        body.transform.localScale*=actor.military?.83f:.78f;
        var animator=body.GetComponentInChildren<Animator>();
        animator.Rebind();
        var skin=body.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.sharedMaterial=residentsInk;
        actor.GetComponent<StreetMotor>().Rig(animator);
        if(actor.military)
        {
            var helmet=actor.transform.Find("Helmet");
            if(helmet)
            {
                helmet.GetComponent<MeshRenderer>().enabled=true;
                helmet.SetParent(animator.GetBoneTransform(HumanBodyBones.Head),true);
                helmet.position=actor.transform.position+Vector3.up*1.72f;
            }
        }
        animator.enabled=false;
    }
    public Resident[] residents;
    public void Build(Vector3 origin, RockwellCoastalScenery coast, RockwellPlayerRig rig, RockwellReassembly health)
    {
        var response=gameObject.AddComponent<TownResponse>();
        response.Bind(rig,health,coast,origin);
        string[] styles={"m_suspenders","f_marketing","m_black"};
        int index=0;
        foreach(var entry in residents)
        {
            var actor=Instantiate(entry.prefab,transform);
            actor.name=entry.profile.name;
            actor.profile=entry.profile;
            actor.Bind(rig,health);
            Dress(actor,actor.military?"m_cleaning":styles[index++%styles.Length]);
            actor.gameObject.AddComponent<ComicThought>().Bind(rig);
            actor.GetComponent<StreetMotor>().Bind(origin,entry.lane,entry.start,coast);
            if(actor.military)response.Register(actor.gameObject);
        }
    }
}
