using UnityEngine;

public sealed class DinerGuests : MonoBehaviour
{
    readonly System.Collections.Generic.List<Transform> heads = new();
    readonly System.Collections.Generic.List<Quaternion> poses = new();

    public void Populate()
    {
        SquirrelRun.Spawn(transform,transform.TransformPoint(.46f,.024f,0));
        Seat("Teacher",2.48f,-5.11f,0);
        Seat("Mustache",2.48f,-3.29f,180);
        Seat("Veteran",2.55f,.49f,0);
        Seat("RedHat",2.55f,5.11f,180);
        Seat("Mechanic",-.99f,-2.88f,-90);
        Seat("Clerk",-.99f,2.88f,-90);
    }

    void Seat(string id,float x,float z,float yaw)
    {
        var source=Resources.Load<GameObject>("DinerCast/"+id);
        if(!source){Debug.LogError("Missing diner prefab "+id,this);return;}
        var guest=Instantiate(source,transform,false).transform;
        guest.localPosition=new Vector3(x,0,z);
        guest.localRotation=Quaternion.Euler(0,yaw,0);
        PaintedEyes.Bind(guest,id);
        TownSpeaker.Bind(guest,id);
        var head=System.Array.Find(guest.GetComponentsInChildren<Transform>(),t=>t.name=="Head");
        if(!head)return;
        heads.Add(head);
        poses.Add(head.localRotation);
    }

    void LateUpdate()
    {
        for(int i=0;i<heads.Count;i++)
        {
            float t=Time.time+i*3.4f;
            heads[i].localRotation=poses[i]*Quaternion.Euler(4*Mathf.Sin(2*t),11*Mathf.Sin(.73f*t),0);
        }
    }

}