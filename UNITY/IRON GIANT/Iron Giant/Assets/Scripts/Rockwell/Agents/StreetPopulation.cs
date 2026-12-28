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

    public static Animator ResidentBody(Transform parent,string model,bool military,ref Material residentsInk)
    {
        var prefab=Resources.Load<GameObject>("RockwellResidents/mesh_office_"+model+"01");
        if(!prefab)return null;
        if(!residentsInk)
        {
            residentsInk=new Material(GiantAppearance.Shared.metal.shader){color=Color.white};
            residentsInk.mainTexture=Resources.Load<Texture2D>("RockwellResidents/Textures/texture_01");
            RockwellRoadside.Style(residentsInk);
            residentsInk.SetFloat("_StrokeWidth",.003f);
        }
        var body=Instantiate(prefab,parent,false);
        body.transform.localScale*=military?.83f:.78f;
        var animator=body.GetComponentInChildren<Animator>();
        animator.Rebind();
        var skin=body.GetComponentInChildren<SkinnedMeshRenderer>();
        skin.sharedMaterial=residentsInk;
        return animator;
    }

    void Dress(StreetSense actor,string model)
    {
        var animator=ResidentBody(actor.transform,model,actor.military,ref residentsInk);
        if(!animator)return;
        foreach(var old in actor.GetComponentsInChildren<MeshRenderer>())
            if(!old.transform.IsChildOf(animator.transform))old.enabled=false;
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
        if(!rig.GetComponent<TownInteraction>())rig.gameObject.AddComponent<TownInteraction>();
        var response=gameObject.AddComponent<TownResponse>();
        response.Bind(rig,health,coast,origin);
        string[] styles={"m_suspenders","f_marketing","m_black"};
        int index=0;
        string[] names={"Suspenders","Mustache","Veteran","Glasses","Schoolboy","RedHat","Teen","Blonde","Detective","Burgundy","Clerk","Officer","Waitress","Raincoat","Mechanic","Lumberjack","Teacher","Reporter"};
        int citizen=0;
        bool soldier=false;
        var entries=new System.Collections.Generic.List<Resident>(residents);
        var civilians=entries.FindAll(e=>!e.prefab.military);
        if(civilians.Count>0 && Resources.Load<GameObject>("RockwellCast/Reporter"))
        for(int i=0;i<12-civilians.Count;i++){
            var entry=civilians[i%civilians.Count];
            entry.lane=i%2==0?-4.65f:4.65f;
            entry.start=-24f+(i/2)*5.7f+(i%2)*2;
            entries.Add(entry);
        }
        int streetCount=entries.Count;
        string[] walkers={"Raincoat","Mechanic","Reporter","Veteran","RedHat","Teacher","Glasses","Blonde","Lumberjack","Burgundy","Clerk","Mustache"};
        Vector2[] districts={new(76,11),new(73,17),new(49,16),new(33,39),new(-24,42),new(24,-46),
            new(-38,-13),new(-18,-45),new(28,66),new(14,44),new(-33,18),new(48,-23),
            new(-15,12),new(17,8),new(-18,-16),new(19,-26),new(9,31),new(-9,33),
            new(42,7),new(58,-5),new(61,24),new(65,-18),new(72,-30),new(53,38),
            new(76,-7),new(36,-12),new(-46,33),new(-50,4),new(-61,-21),new(-30,-32),
            new(-7,-41),new(-21,62),new(3,53),new(37,54),new(31,-35),new(-37,54),
            new(14,-60),new(-8,-63),new(52,-49),new(69,42),new(-55,-43),new(-62,20)};
        var routes=new System.Collections.Generic.List<Vector2>();
        if(civilians.Count>0)
            for(int i=0;i<districts.Length;i++)entries.Add(civilians[i%civilians.Count]);
        Physics.SyncTransforms();
        for(int e=0;e<entries.Count;e++)
        {
            var entry=entries[e];
            int extra=e-streetCount;
            float center=0;
            bool across=extra>=0 && extra%3==2;
            if(extra>=0)
            {
                var district=districts[extra];
                bool found=false;
                for(int trial=0;trial<18 && !found;trial++){
                    float offset=(trial%2==0?1:-1)*(trial/2)*1.6f;
                    float lane=(across?district.y:district.x)+offset;
                    center=across?district.x:district.y;
                    Vector2 mid=across?new Vector2(center,lane):new Vector2(lane,center);
                    if(routes.Exists(v=>(v-mid).sqrMagnitude<121) || (Mathf.Abs(mid.x)<11 && Mathf.Abs(mid.y)<29))continue;
                    found=true;
                    float last=coast.FloorHeight(mid.x,mid.y);
                    for(int step=-5;step<=5;step++){
                        float x=across?center+step:lane;
                        float z=across?lane:center+step;
                        float y=coast.FloorHeight(x,z);
                        var foot=origin+new Vector3(x,y,z);
                        if(y<RockwellCoastalScenery.SeaLevel+.28f || x>RockwellCoastalScenery.Shore(z)-3 || (step>-5 && Mathf.Abs(y-last)>.62f) ||
                            Physics.CheckCapsule(foot+Vector3.up*.48f,foot+Vector3.up*1.52f,.28f,
                                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                            found=false;break;
                        }
                        last=y;
                    }
                    entry.lane=lane;
                    if(found)routes.Add(mid);
                }
                if(!found)continue;
                entry.start=extra%2==0?-3:3;
            }
            var actor=Instantiate(entry.prefab,transform);
            if(!actor.military){
                var route=Instantiate(entry.profile);
                route.name=entry.profile.name;
                entry.profile=route;
                float direction=(citizen/2)%2==0?1:-1;
                float radius=extra>=0?4.6f:2.9f;
                if(extra<0){
                    int rank=citizen/2;
                    entry.lane=citizen%2==0?-4.64f:4.64f;
                    center=-22.1f+(rank+.5f)*40/Mathf.Ceil(Mathf.Max(12,civilians.Count)/2f);
                }
                entry.start=-direction*radius*(.18f+.13f*(citizen%5));
                route.speed*=.78f+(citizen*7%11)*.043f;
                route.stops=new[]{direction*radius,-direction*radius*.37f,-direction*radius,direction*radius*.51f};
                route.shelters=new[]{-radius,radius};
                actor.GetComponent<StreetMotor>().SetRoute(center,radius,across);
                if(actor.TryGetComponent<CivilianRoutine>(out var routine))routine.Own(route);
            }
            actor.name=entry.profile.name;
            actor.profile=entry.profile;
            actor.Bind(rig,health);
            string id=actor.military?(soldier?null:"Soldier"):names[citizen++%names.Length];
            if(extra>=0)id=walkers[extra%walkers.Length];
            if(actor.military)soldier=true;
            var source=id==null?null:Resources.Load<GameObject>("RockwellCast/"+id);
            var body=source?Instantiate(source,actor.transform,false):null;
            if(body && actor.GetComponent<StreetMotor>().FitCast(body.transform)){
                PaintedEyes.Bind(body.transform,id);
                if(!actor.military)TownSpeaker.Bind(actor.transform,id);
                foreach(var old in actor.GetComponentsInChildren<MeshRenderer>())
                    if(!old.transform.IsChildOf(body.transform))old.enabled=false;
                if(extra>=0){
                    var wardrobe=Resources.Load<Material>("CoastalWardrobe/"+id);
                    if(wardrobe)foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())skin.sharedMaterial=wardrobe;

                }
                actor.name=extra>=0?"Outskirts / "+id:id;
            }else{
                if(body)Destroy(body);
                Dress(actor,actor.military?"m_cleaning":styles[index++%styles.Length]);
            }
            actor.gameObject.AddComponent<ComicThought>().Bind(rig);
            actor.GetComponent<StreetMotor>().Bind(origin,entry.lane,entry.start,coast);
            if(actor.military)response.Register(actor.gameObject);
        }
    }
}
