using UnityEngine;
using System.Collections.Generic;

public sealed class ForestBirds : MonoBehaviour
{
    [System.Serializable]
    sealed class Bird
    {
        public Transform body,left,right;
        public Vector3 perch,flight;
        public float age=-1,phase,alert,climb,flap,speed,veer,delay,alarm=-1;
        public Quaternion rest;
    }
    List<Bird> flock=new();
    readonly List<Material> paint=new();
    Material coal,rust,wood,heart;
    Mesh shape;

    Material Ink(Color tint)
    {
        var m=new Material(GiantAppearance.Shared.metal.shader);
        RockwellRoadside.Style(m);
        m.color=tint;
        m.SetFloat("_StrokeWidth",.002f);
        m.SetFloat("_MinimumShade",.63f);
        paint.Add(m);
        return m;
    }

    Transform Piece(Transform parent,string label,Vector3 position,Vector3 scale,Material color)
    {
        var obj=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=position;
        obj.transform.localScale=scale;
        obj.GetComponent<MeshFilter>().sharedMesh=shape;
        obj.GetComponent<MeshRenderer>().sharedMaterial=color;
        return obj.transform;
    }

    void Branch(Vector3 a,Vector3 b,float width,Material color)
    {
        var log=Piece(transform,"Broken pine",(a+b)*.5f,new Vector3(width,Vector3.Distance(a,b),width),color);
        log.up=(b-a).normalized;
    }

    public void PlantClearing(Vector3 center,Terrain ground)
    {
        Prepare();
        PlaceGroup(center,Vector3.forward,ground);
    }

    public void Plant(Vector3[] path,Terrain ground)
    {
        Prepare();
        float remaining=Random.Range(4f,21f);
        for(int i=1;i<path.Length-18;i++)
        {
            remaining-=Vector3.Distance(path[i],path[i-1]);
            if(remaining>0)continue;
            PlaceGroup(path[i],(path[i+1]-path[i]).normalized,ground,true);
            remaining=Random.value<.24f?Random.Range(9f,15f):Random.Range(19f,53f);
        }
    }

    void Prepare()
    {
        coal=Ink(new Color32(45,40,44,255));rust=Ink(new Color32(221,76,37,255));
        wood=Ink(new Color32(101,65,46,255));heart=Ink(new Color32(222,157,86,255));
        shape=new Mesh{name="Faceted forest detail"};
        var points=new List<Vector3>();
        var triangles=new List<int>();
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;
            Vector3 ring=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.5f;
            points.Add(ring*.77f-Vector3.up*.5f);
            points.Add(ring);
            points.Add(ring*.72f+Vector3.up*.5f);
            int a=i*3,b=(i+1)%8*3;
            for(int j=0;j<2;j++)triangles.AddRange(new[]{a+j,a+j+1,b+j,b+j,a+j+1,b+j+1});
            triangles.AddRange(new[]{24,a,b,25,b+2,a+2});
        }
        points.Add(Vector3.down*.5f);points.Add(Vector3.up*.5f);
        shape.SetVertices(points);shape.SetTriangles(triangles,0);shape.RecalculateNormals();
    }

    void PlaceGroup(Vector3 point,Vector3 axis,Terrain ground,bool trail=false)
    {
            var side=Quaternion.AngleAxis(-90,Vector3.up)*axis;
            axis=Quaternion.AngleAxis(Random.Range(-17f,17f),Vector3.up)*axis;
            if(Random.value<.5f)axis=-axis;
            var root=point+side*Random.Range(2.1f,4.85f);
            root.y=ground.SampleHeight(root)+ground.transform.position.y;
            var top=root+Vector3.up*Random.Range(.92f,1.85f);
            Branch(root-Vector3.up*.24f,top,.54f,wood);
            for(int j=0;j<5;j++)
            {
                Vector3 stub=top+axis*(j-2)*.07f;
                Branch(stub-Vector3.up*.22f,stub+Vector3.up*Random.Range(.07f,.38f),.085f,heart);
            }
            var end=root+axis*Random.Range(2.6f,5.3f)+side*Random.Range(-.15f,.74f);
            end.y=ground.SampleHeight(end)+ground.transform.position.y+.18f;
            var basePoint=root+axis*.56f+Vector3.up*.28f;
            Branch(basePoint,end,.46f,Mathf.PerlinNoise(basePoint.x*.17f,basePoint.z*.17f)>.42f?Resources.Load<Material>("RockwellMoss"):wood);
            Branch(basePoint-axis*.02f,basePoint+axis*.03f,.32f,heart);
            Branch(Vector3.Lerp(basePoint,end,.56f),Vector3.Lerp(basePoint,end,.56f)+axis*.44f+Vector3.up*.62f,.12f,wood);
            int count=trail&&Random.value<.16f?0:Random.Range(1,5);
            bool onStump=Random.value<.58f;
            for(int j=0;j<count;j++)
            {
                float along=(j+Random.Range(.28f,.72f))/count;
                var perch=j==0&&onStump?top+Vector3.up*.43f:Vector3.Lerp(basePoint,end,along)+Vector3.up*.31f;
                var body=new GameObject("Cardinal").transform;
                body.SetParent(transform,false);
                body.SetPositionAndRotation(perch,Quaternion.Euler(0,Random.Range(0f,360f),0));
                body.localScale*=Random.Range(.88f,1.16f);
                Piece(body,"Breast",Vector3.zero,new Vector3(.18f,.18f,.29f),rust);
                Piece(body,"Head",new Vector3(0,.1f,.095f),Vector3.one*.15f,rust);
                Piece(body,"Mask",new Vector3(0,.095f,.145f),new Vector3(.145f,.086f,.08f),coal);
                Piece(body,"Bill",new Vector3(0,.09f,.19f),new Vector3(.077f,.055f,.104f),heart);
                Piece(body,"Tail",new Vector3(0,0,-.17f),new Vector3(.105f,.04f,.22f),coal);
                Transform Wing(int sign)
                {
                    var joint=new GameObject("Wing").transform;
                    joint.SetParent(body,false);
                    Piece(joint,"Feathers",new Vector3(sign*.16f,.028f,-.05f),new Vector3(.32f,.048f,.17f),coal);
                    return joint;
                }
                flock.Add(new Bird{body=body,left=Wing(-1),right=Wing(1),perch=perch,phase=Random.value*6,rest=body.rotation,
                    alert=Random.Range(5.5f,8.7f),climb=Random.Range(3.4f,6.1f),flap=Random.Range(24f,39f),
                    speed=Random.Range(3.2f,7.2f),veer=Random.Range(-32f,32f),delay=Random.Range(.02f,.42f)});
            }
    }

    public void Observe(Vector3 player,float speed,Transform giant)
    {
        foreach(var bird in flock)
        {
            float range=Vector3.Distance(player,bird.perch);
            bool startled=giant&&Vector3.Distance(giant.position,bird.perch)<13;
            if(bird.age<0 && bird.alarm<0 && (startled||speed>.2f&&range<bird.alert))
                bird.alarm=Time.time+(startled?.03f:bird.delay);
            if(bird.age<0&&bird.alarm>=0&&Time.time>=bird.alarm)
            {
                bird.age=0;
                var threat=startled?giant.position:player;
                var away=Vector3.ProjectOnPlane(bird.perch-threat,Vector3.up).normalized;
                bird.flight=Quaternion.AngleAxis(Random.Range(-47f,47f),Vector3.up)*away;
            }
            float wing=0;
            if(bird.age>=0)
            {
                bird.age+=Time.deltaTime;
                float t=bird.age;
                if(t>3.5f)
                {
                    bird.body.gameObject.SetActive(false);
                    if(range>36 && (!giant || Vector3.Distance(giant.position,bird.perch)>36))
                    {
                        bird.age=bird.alarm=-1;
                        bird.body.position=bird.perch;
                        bird.body.gameObject.SetActive(true);
                    }
                    continue;
                }
                var heading=Quaternion.AngleAxis(bird.veer*Mathf.SmoothStep(0,1,t/3.5f),Vector3.up)*bird.flight;
                bird.body.position=bird.perch+heading*(t*bird.speed)+Vector3.up*(t*bird.climb+Mathf.Sin(t*4)*.22f);
                bird.body.rotation=Quaternion.LookRotation(heading+Vector3.up*.42f);
                wing=Mathf.Sin(t*bird.flap+bird.phase)*54;
            }
            else
            {
                float rhythm=Time.time*bird.flap*.1f+bird.phase;
                float peck=Mathf.Pow(Mathf.Max(0,Mathf.Sin(rhythm*.61f)),14);
                SnowTracks.Walk(bird.body,.115f);
                bird.body.position=bird.perch+Vector3.up*(.012f*Mathf.Sin(rhythm)-peck*.029f);
                bird.body.rotation=bird.rest*Quaternion.Euler(29*peck,21*Mathf.Sin(rhythm*.47f),0);
            }
            float fold=bird.age<0?72:0;
            bird.left.localRotation=Quaternion.Euler(0,-fold,-wing);
            bird.right.localRotation=Quaternion.Euler(0,fold,wing);
        }
    }

    void OnDestroy(){foreach(var m in paint)Destroy(m);if(shape)Destroy(shape);}
}
