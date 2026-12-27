using UnityEngine;
using System.Collections;

public sealed class MetroBoarding : MonoBehaviour
{
    [SerializeField] public Renderer left, right;
    [SerializeField] public Transform rider;
    [SerializeField] public float stagger;
    [SerializeField, Min(0.5f)] float speed = 1.16f;
    [SerializeField, Min(1)] float dwell = 6;
    Transform observer;
    AudioSource sound;
    public void Park(){
        StopAllCoroutines();
        left.transform.position=closedL;
        right.transform.position=closedR;
        rider.gameObject.SetActive(false);
        enabled=false;
    }
    Vector3 closedL, closedR, threshold;
    float phase, stride, seated;
    [SerializeField] float seatHeight=.48f;
    [SerializeField] float seatOffset=1.48f;
    IEnumerator Sit(Vector3 standing,bool down)
    {
        for(float t=0;t<1;)
        {
            t=Mathf.Min(1,t+Time.deltaTime/.95f);
            seated=Mathf.SmoothStep(0,1,down?t:1-t);
            rider.position=standing+Vector3.right*(.38f*seated)+Vector3.down*((.94f-seatHeight)*seated);
            yield return null;
        }
    }
    Transform[] joints = new Transform[6];
    Quaternion[] rest = new Quaternion[6];
    public int trips {get; private set;}

    public Vector3 PlatformStart()
    {
        var point=(left.bounds.center+right.bounds.center)*.5f;
        point.y=rider.position.y;
        if(left.name.StartsWith("PUERTA_3_"))return new Vector3(-4.45f,point.y,24f);
        return point+Vector3.left*1.1f+Vector3.back*1.45f;
    }

    IEnumerator Start()
    {
        if (!left || !right || !rider) yield break;
        sound=MetroSound.Door(gameObject);
        
        observer = Camera.main ? Camera.main.transform : null;
        closedL = left.transform.position;
        closedR = right.transform.position;
        threshold = (left.bounds.center + right.bounds.center)*.5f;
        threshold.y = rider.position.y;
        string[] names = {"LeftArm","RightArm","LeftUpLeg","RightUpLeg","LeftLeg","RightLeg"};
        foreach(var b in rider.GetComponentsInChildren<Transform>())
            for(int i=0;i<names.Length;i++)
                if(b.name=="genSuit_"+names[i]) { joints[i]=b; rest[i]=b.localRotation; }
        phase = stagger*2;
        bool nearMenu=left.name.StartsWith("PUERTA_2_");
        Vector3 lane = threshold + Vector3.left*(nearMenu ? .68f : 1.1f);
        if(nearMenu) rider.position=PlatformStart();
        if(left.name.StartsWith("PUERTA_3_")){
            rider.position=PlatformStart();
            var entrance=GameObject.Find("Circle")?.GetComponent<PuertaTransicionVR>();
            while(entrance && entrance.enabled && !entrance.Started)yield return null;
        }
        Vector3 end = lane + Vector3.back*1.95f;
        Vector3 inside = threshold + Vector3.right*1.16f + Vector3.down*.075f;
        yield return new WaitForSeconds(stagger);
        while(true)
        {
            yield return Walk(end);
            yield return new WaitForSeconds(1+stagger);
            yield return Walk(lane);
            yield return Slide(true);
            yield return Walk(threshold);
            yield return Walk(inside);
            var aisle=inside+Vector3.forward*(threshold.z>34?-seatOffset:seatOffset);
            yield return Walk(aisle);
            Vector3 standing=aisle+Vector3.right*.52f;
            yield return Walk(standing);
            while(Quaternion.Angle(rider.rotation,Quaternion.LookRotation(Vector3.left))>.1f)
            {
                rider.rotation=Quaternion.RotateTowards(rider.rotation,Quaternion.LookRotation(Vector3.left),240*Time.deltaTime);
                yield return null;
            }
            yield return Sit(standing,true);
            trips++;
            yield return Slide(false);
            yield return new WaitForSeconds(dwell+stagger);
            yield return Sit(standing,false);
            yield return Walk(aisle);
            yield return Walk(inside);
            yield return Slide(true);
            yield return Walk(threshold);
            yield return Walk(lane);
            yield return Slide(false);
            yield return Walk(nearMenu ? PlatformStart() : lane+Vector3.forward*1.75f);
            yield return new WaitForSeconds(2);
        }
    }

    bool Blocked(Vector3 point)
    {
        if (!observer) return false;
        Vector3 d=observer.position-point;
        return Mathf.Abs(d.y)<2.5f && d.x*d.x+d.z*d.z<.48f;
    }

    IEnumerator Walk(Vector3 dest)
    {
        while((dest-rider.position).sqrMagnitude>.0001f)
        {
            Vector3 direction=dest-rider.position;
            direction.y=0;
            Quaternion facing=Quaternion.LookRotation(direction);
            rider.rotation=Quaternion.RotateTowards(rider.rotation,facing,300*Time.deltaTime);
            var next=Vector3.MoveTowards(rider.position,dest,speed*Time.deltaTime);
            if(!Blocked(next) && Quaternion.Angle(rider.rotation,facing)<35)
            {
                phase+=Vector3.Distance(next,rider.position)*5.5f;
                rider.position=next;
                stride=Mathf.MoveTowards(stride,1,6*Time.deltaTime);
            }
            else stride=Mathf.MoveTowards(stride,0,6*Time.deltaTime);
            yield return null;
        }
        stride=0;
    }

    IEnumerator Slide(bool open)
    {
        sound.Play();
        for(float t=0;t<1;)
        {
            if(open || !Blocked(threshold)) t=Mathf.Min(1,t+Time.deltaTime/1.45f);
            float amount=Mathf.SmoothStep(0,1,open?t:1-t);
            left.transform.position=closedL+Vector3.forward*(amount*left.bounds.size.z);
            right.transform.position=closedR-Vector3.forward*(amount*right.bounds.size.z);
            yield return null;
        }
    }

    void LateUpdate()
    {
        for(int i=0;i<6;i++)
        {
            var b=joints[i];
            if(!b) continue;
            float side=i%2==0?1:-1;
            float swing=side*Mathf.Sin(phase)*stride;
            b.localRotation=rest[i];
            if(i<2) b.Rotate(rider.forward,side*(79+2*Mathf.Sin(Time.time+stagger)),Space.World);
            float angle=i<2?-16*swing:i<4?24*swing:Mathf.Max(0,-side*Mathf.Cos(phase))*31*stride;
            angle=Mathf.Lerp(angle,i<2?-28:i<4?-88:88,seated);
            b.Rotate(rider.right,angle,Space.World);
        }
    }
}




