using UnityEngine;

public sealed class SquirrelRun : MonoBehaviour
{
    Terrain terrain;
    Animator motion;
    bool running;
    static readonly int Run=Animator.StringToHash("Base Layer.04_Run_Squirrel_Copy");
    static readonly int Rest=Animator.StringToHash("Base Layer.02_Idle_Squirrel_Copy");
    Vector3 home, goal;
    float wait, speed;

    public static void Spawn(Transform parent,Vector3 site,Terrain ground=null)
    {
        var prefab=Resources.Load<GameObject>("PeriodCast/LittleSquirrel_Idle");
        if (!prefab) return;
        var runner=Instantiate(prefab,site,Quaternion.identity,parent).AddComponent<SquirrelRun>();
        runner.home=runner.goal=site;
        runner.terrain=ground;
        runner.motion=runner.GetComponent<Animator>();
        runner.motion.applyRootMotion=false;
    }

    void Start()
    {
        if(motion && motion.isActiveAndEnabled)motion.Play(Rest,0,Random.value);
    }

    void Update()
    {
        if(Time.timeScale<=0)return;
        float dt=Time.deltaTime;
        var p=transform.position;
        bool moving=(p-goal).sqrMagnitude>.005f;
        if(running!=moving)
        {
            running=moving;
            motion.CrossFadeInFixedTime(running?Run:Rest,.09f);
            motion.speed=running?Mathf.Clamp(speed/3,.85f,1.35f):1;
        }
        if(!moving)
        {
            if((wait-=dt)>0)return;
            wait=Random.Range(.4f,2f);
            speed=Random.Range(2.1f,4.2f);
            // Keep the indoor route in the clear aisle between booths and stools.
            goal=home+(terrain?new Vector3(Random.Range(-4f,4f),0,Random.Range(-4f,4f)):
                new Vector3(Random.Range(-.57f,.57f),0,Random.Range(-4.45f,4.45f)));
            if(terrain)goal.y=terrain.SampleHeight(goal)+terrain.transform.position.y+.025f;
            return;
        }
        var dir=Vector3.ProjectOnPlane(goal-p,Vector3.up);
        if(dir.sqrMagnitude<.001f || Physics.Raycast(p+Vector3.up*.14f,dir,.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        { goal=p;return; }
        var next=Vector3.MoveTowards(p,goal,speed*dt);
        if(terrain)next.y=terrain.SampleHeight(next)+terrain.transform.position.y+.025f;
        transform.SetPositionAndRotation(next,Quaternion.LookRotation(dir));

    }
}