using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(180)]
public sealed class GroundTracks : MonoBehaviour
{
    [Range(8,160)] public int capacity=84;
    public float lifetime=24,clearDistance=100;
    static GroundTracks field;
    RockwellPlayerRig rig;
    Vector3 origin;
    float halfRoad;
    Mesh boot,tread;
    Material trackMaterial;
    AudioClip impact;
    int cursor;
    [System.Serializable]
    sealed class Mark
    {
        public Transform root;
        public MeshFilter mesh;
        public AudioSource audio;
        public float end;
    }
    Mark[] marks;
    sealed class Gait
    {
        public Transform left,right;
        public Vector3 last;
        public int side;
    }
    readonly Dictionary<Transform,Gait> walkers=new();
    void OnEnable()
    {
        if(!boot)return;
        field=this;
        block=new MaterialPropertyBlock();
        if(marks==null){marks=new Mark[capacity];cursor=0;}
    }
    public void Bind(Vector3 center,float road,RockwellPlayerRig actors)
    {
        block=new MaterialPropertyBlock();
        field=this;origin=center;halfRoad=road*.5f;rig=actors;
        marks=new Mark[capacity];
        boot=Sole(false);tread=Sole(true);
        trackMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        impact=AudioClip.Create("Ground contact",4800,1,24000,false);
        var samples=new float[4800];
        var random=new System.Random(35);
        for(int i=0;i<samples.Length;i++)
            samples[i]=Mathf.Exp(-i/830f)*(.58f*Mathf.Sin(i*.026f)+(float)(random.NextDouble()-.5)*.51f);
        impact.SetData(samples,0);
    }

    internal static Mesh Sole(bool giant)
    {
        var v=new List<Vector3>();var indices=new List<int>();
        void Pad(float x,float z,float w,float h,int sides)
        {
            int start=v.Count;
            for(int j=0;j<sides;j++)
            {
                float a=(j+.5f)*2*Mathf.PI/sides;
                v.Add(new Vector3(x+w*Mathf.Sin(a),0,z+h*Mathf.Cos(a)));
                if(j>=2){indices.Add(start);indices.Add(start+j-1);indices.Add(start+j);}
            }
        }
        if(giant)
        {
            Pad(0,-.32f,.39f,.17f,8);
            for(int i=0;i<4;i++)foreach(float side in new[]{-1f,1f})
                Pad(side*.24f,-.08f+i*.155f,.29f,.09f,4);
        }
        else {Pad(0,-.33f,.34f,.16f,10);Pad(0,.17f,.46f,.31f,12);}
        var mesh=new Mesh{name=giant?"Split mechanical tread":"Boot sole",vertices=v.ToArray(),triangles=indices.ToArray()};
        mesh.RecalculateNormals();
        return mesh;
    }

    public static void Walk(Transform actor,Transform a,Transform b,bool giant)
    {
        if(!field||!actor||!actor.gameObject.activeInHierarchy)return;
        if(actor.TryGetComponent<SwimMotion>(out var swim)&&swim.Swimming)return;
        if(!field.walkers.TryGetValue(actor,out var gait))
        {
            if(!a||!b)
            {
                var anim=actor.GetComponentInChildren<Animator>();
                if(!anim||!anim.isHuman||!anim.isInitialized)return;
                a=anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                b=anim.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            if(!a||!b)return;
            field.walkers[actor]=gait=new Gait{left=a,right=b,last=actor.position};
        }
        if(!gait.left||!gait.right){field.walkers.Remove(actor);return;}
        float diff=gait.left.position.y-gait.right.position.y;
        if(Mathf.Abs(diff)<(giant?.075f:.018f))return;
        int side=diff<0?-1:1;
        if(side==gait.side)return;
        gait.side=side;
        if((actor.position-gait.last).sqrMagnitude<(giant?.75f:.016f))return;
        gait.last=actor.position;
        Plant(side<0?gait.left:gait.right,actor.forward,giant);
    }

    readonly RaycastHit[] hits=new RaycastHit[16];
    MaterialPropertyBlock block;
    public static void Snap(Vector3 point)
    {
        if(field)AudioSource.PlayClipAtPoint(field.impact,point,.84f);
    }

    public static void Plant(Transform foot,Vector3 forward,bool giant)
    {
        if(field&&foot)field.Stamp(foot.position,forward,giant);
    }
    void Stamp(Vector3 foot,Vector3 direction,bool giant)
    {
        float height=giant?GiantAppearance.Shared.height:1.35f;
        int n=Physics.RaycastNonAlloc(foot+Vector3.up*(height*.04f),Vector3.down,hits,height*.155f,~0,QueryTriggerInteraction.Ignore);
        RaycastHit hit=default;
        for(int i=0;i<n;i++)
        {
            var h=hits[i];
            if(!(h.collider is TerrainCollider)&&h.collider.name!="Rocky headland and beach")continue;
            if(!hit.collider||h.distance<hit.distance)hit=h;
        }
        if(!hit.collider||hit.normal.y<.72f)return;
        var p=hit.point-origin;
        float x=p.x,z=p.z;
        if(Mathf.Abs(z)<halfRoad && Mathf.Abs(x)<=21.5f && Mathf.Abs(x-18*Mathf.Round(x/18))<3.4f)return;
        if(x>=-21&&x<=30&&Mathf.Abs(z-20)<2.1f)return;
        float shore=RockwellCoastalScenery.Shore(z)-x;
        bool beach=shore<8&&Mathf.Abs(z)<54;
        if(shore< -1.35f || (!beach&&shore<8)||RockwellCoastalScenery.LakeRadius(x,z)<1)return;
        bool snow=RockwellCoastalScenery.SnowDepth(x,z)>0;
        if(snow)SnowTracks.Step(hit.point,direction,giant?height*.078f:.25f);
        bool dirt=ForestChapter.Active||Mathf.PerlinNoise(x*.16f,z*.16f)<.42f;
        if(!snow&&!beach&&Mathf.Abs(x)<35&&Mathf.Abs(z)<56)return;
        var m=marks[cursor];
        if(m==null||!m.root)m=marks[cursor]=NewMark();
        cursor=(cursor+1)%marks.Length;
        m.root.gameObject.SetActive(true);
        m.mesh.sharedMesh=giant?tread:boot;
        m.root.SetPositionAndRotation(hit.point+hit.normal*((snow?RockwellCoastalScenery.SnowLift(x,z)+.115f:.014f)+(giant?.043f:0)),
            Quaternion.LookRotation(Vector3.ProjectOnPlane(direction,hit.normal),hit.normal));
        m.root.localScale=giant?new Vector3(.1f,1,.195f)*height:new Vector3(.119f,1,.24f);
        block.SetColor("_BaseColor",snow?new Color(.43f,.52f,.61f):beach?new Color(.49f,.36f,.25f):
            dirt?new Color(.20f,.15f,.12f):new Color(.23f,.29f,.19f));
        m.mesh.GetComponent<Renderer>().SetPropertyBlock(block);
        m.audio.pitch=(giant?.55f:1.46f)*(snow?.8f:beach?1.12f:dirt?.94f:1);
        m.audio.PlayOneShot(impact,giant?.54f:.14f);
        m.end=Time.time+lifetime*(beach&&shore<2?.21f:snow?1.35f:1);
    }
    Mark NewMark()
    {
        var o=new GameObject("Temporary track",typeof(MeshFilter),typeof(MeshRenderer),typeof(AudioSource));
        o.transform.SetParent(transform,false);
        var mr=o.GetComponent<MeshRenderer>();mr.sharedMaterial=trackMaterial;
        mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var audio=o.GetComponent<AudioSource>();audio.spatialBlend=1;audio.minDistance=5;
        return new Mark{root=o.transform,mesh=o.GetComponent<MeshFilter>(),audio=audio};
    }
    void LateUpdate()
    {
        if(rig&&!rig.IsCinematic&&!ForestChapter.Active)
        {
            if(rig.Giant)Walk(rig.Giant.transform,null,null,true);
            if(rig.Hogarth)Walk(rig.Hogarth.transform,null,null,false);
        }
        var cam=Camera.main;
        foreach(var m in marks)
            if(m!=null&&m.root&&m.root.gameObject.activeSelf&&(Time.time>=m.end||
                (cam&&(cam.transform.position-m.root.position).sqrMagnitude>clearDistance*clearDistance)))
                m.root.gameObject.SetActive(false);
    }
    void OnDestroy()
    {
        if(field==this)field=null;
        Destroy(boot);Destroy(tread);Destroy(trackMaterial);Destroy(impact);
    }
}
