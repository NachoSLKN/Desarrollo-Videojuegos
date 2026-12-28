using System.Collections.Generic;
using UnityEngine;

// A deterministic set of habitats covers the mountains. Only nearby groups are animated.
public sealed class MountainWildlife : MonoBehaviour
{
    class Habitat
    {
        public Vector3 home;
        public GameObject root;
        public Animator deer;
        public ForestBirds birds;
        public float next,pace;
        public Vector3 destination;
    }
    readonly List<Habitat> sites=new();
    Terrain ground;
    RockwellPlayerRig rig;
    GameObject prefab;
    Vector3 town,yard,previous;
    float refresh;

    public void Build(Terrain terrain,Vector3 city,JunkyardEntrance entrance,RockwellPlayerRig player)
    {
        ground=terrain;
        rig=player;
        town=city;
        yard=entrance?entrance.transform.position:city+new Vector3(-273,0,-156);
        prefab=Resources.Load<ForestChapter>("ForestRoad").DeerPrefab;
        var rng=new System.Random(1957);
        Vector3 size=terrain.terrainData.size;
        for(float x=27;x<size.x-22;x+=49)
        for(float z=27;z<size.z-22;z+=49)
        {
            for(int attempt=0;attempt<6;attempt++)
            {
                Vector3 p=terrain.transform.position+new Vector3(x+rng.Next(-15,16),0,z+rng.Next(-15,16));
                if(!Allowed(ref p,22))continue;
                sites.Add(new Habitat{home=p});
                break;
            }
        }
    }

    bool Allowed(ref Vector3 p,float margin)
    {
        Vector3 q=p-town;
        if(q.x>53-margin || (q.x> -118-margin && Mathf.Abs(q.z)<100+margin))return false;
        if(Mathf.Abs(p.x-yard.x)<76+margin && Mathf.Abs(p.z-yard.z)<67+margin)return false;
        if(Mathf.Abs(q.x+22)<28+margin && Mathf.Abs(q.z-184)<35+margin)return false;
        var relative=p-ground.transform.position;
        var size=ground.terrainData.size;
        if(relative.x<5 || relative.z<5 || relative.x>size.x-5 || relative.z>size.z-5)return false;
        p.y=ground.SampleHeight(p)+ground.transform.position.y;
        return p.y>town.y+2.6f && ground.terrainData.GetSteepness(relative.x/size.x,relative.z/size.z)<32;
    }

    void Populate(Habitat h)
    {
        h.root=new GameObject("Mountain clearing");
        h.root.transform.SetParent(transform,false);
        h.root.SetActive(false);
        var animal=Instantiate(prefab,h.home,Quaternion.identity,h.root.transform);
        foreach(var script in animal.GetComponentsInChildren<MonoBehaviour>(true))script.enabled=false;
        foreach(var collider in animal.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        h.deer=animal.GetComponent<Animator>();
        h.deer.applyRootMotion=false;
        h.destination=h.home;
        h.birds=h.root.AddComponent<ForestBirds>();
        h.birds.PlantClearing(h.home,ground);
        SquirrelRun.Spawn(h.root.transform,h.home+Vector3.up*.025f,ground);
        BuildingToon.Dress(h.root.transform);
        h.root.SetActive(true);
    }

    void Update()
    {
        if(!rig || !rig.Giant || rig.IsCinematic || Time.timeScale<=0)return;
        Vector3 observer=(rig.IsHogarth?rig.Hogarth:rig.Giant).transform.position;
        float dt=Time.deltaTime;
        float speed=Vector3.Distance(observer,previous)/Mathf.Max(.001f,dt);
        previous=observer;
        bool scan=Time.time>=refresh;
        if(scan)refresh=Time.time+.45f;
        foreach(var h in sites)
        {
            if(scan)
            {
                float sq=(observer-h.home).sqrMagnitude;
                if(sq<95*95 && !h.root) Populate(h);
                // Keep the number of loaded rigs bounded even on long flights.
                else if(h.root && sq>125*125){Destroy(h.root);h.root=null;}
            }
            if(!h.root)continue;
            h.birds.Observe(observer,speed,rig.IsHogarth?null:rig.Giant.transform);
            var animal=h.deer.transform;
            var away=Vector3.ProjectOnPlane(animal.position-observer,Vector3.up);
            bool danger=speed>.3f && away.magnitude<(rig.IsHogarth?9:24) && Mathf.Abs(observer.y-animal.position.y)<20;
            if(Time.time>=h.next || danger && h.pace<2)
            {
                h.next=Time.time+(danger?2.3f:Random.Range(2f,5f));
                h.pace=0;
                if(danger || Random.value>.36f)
                for(int attempt=0;attempt<8;attempt++)
                {
                    Vector3 direction=danger?Quaternion.AngleAxis(Random.Range(-72,72),Vector3.up)*away.normalized:
                        Quaternion.AngleAxis(Random.value*360,Vector3.up)*Vector3.forward;
                    var goal=danger?animal.position+direction*15:h.home+direction*Random.Range(2f,8f);
                    if(!Allowed(ref goal,4) || Vector3.Distance(goal,h.home)>25)continue;
                    h.destination=goal;
                    h.pace=danger?8.3f:1.05f;
                    break;
                }
            }
            Vector3 step=Vector3.MoveTowards(animal.position,h.destination,h.pace*dt);
            if(!Allowed(ref step,3) || Vector3.Distance(step,h.destination)<.15f)h.pace=0;
            if(h.pace>0)
            {
                Vector3 dir=Vector3.ProjectOnPlane(h.destination-animal.position,Vector3.up);
                if(dir.sqrMagnitude>.0001f)animal.rotation=Quaternion.RotateTowards(animal.rotation,Quaternion.LookRotation(dir),dt*470);
                animal.position=step;
                SnowTracks.Walk(animal,.21f);
            }
            h.deer.SetFloat("Vert",Mathf.Clamp01(h.pace),.15f,dt);
            h.deer.SetFloat("State",h.pace>2?1:0,.12f,dt);
        }
    }
}
