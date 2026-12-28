using UnityEngine;
using System.Collections.Generic;

public sealed class OffshorePatrol : MonoBehaviour
{
    // Unity skips readonly fields when it reloads scripts during a patrol.
    [SerializeField, HideInInspector] Transform[] ships=new Transform[3];
    [SerializeField, HideInInspector] Vector3[] stations=new Vector3[3];
    Material[] paints;
    Mesh hull;
    float elapsed;
    public void Deploy(Vector3 origin){
        paints=new Material[4];
        var colors=new[]{new Color(.26f,.34f,.39f),new Color(.49f,.55f,.56f),new Color(.09f,.14f,.17f),new Color(.72f,.13f,.08f)};
        for(int i=0;i<4;i++){
            paints[i]=new Material(GiantAppearance.Shared.metal){color=colors[i]};
            paints[i].SetFloat("_StrokeWidth",0);
        }
        hull=new Mesh{name="Patrol hull"};
        var verts=new List<Vector3>();var tris=new List<int>();
        Vector2[] rim={new(-3,-20),new(-4,-13),new(-4,10),new(-2.8f,16),new(0,23),new(2.8f,16),new(4,10),new(4,-13),new(3,-20)};
        void Tri(Vector3 a,Vector3 b,Vector3 c){
            int k=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);tris.Add(k);tris.Add(k+1);tris.Add(k+2);
        }
        for(int i=0;i<rim.Length;i++){
            var p=rim[i];var q=rim[(i+1)%rim.Length];
            Vector3 a=new(p.x,2.7f,p.y),b=new(q.x,2.7f,q.y);
            Vector3 c=new(p.x*.62f,-2,p.y*.91f),d=new(q.x*.62f,-2,q.y*.91f);
            Tri(Vector3.up*2.7f,a,b);Tri(a,c,d);Tri(a,d,b);Tri(Vector3.down*2,d,c);
        }
        hull.SetVertices(verts);hull.SetTriangles(tris,0);hull.RecalculateNormals();
        for(int i=0;i<3;i++){
            float z=(i-1)*65;
            stations[i]=origin+new Vector3(RockwellCoastalScenery.Shore(z)+(i==1?43:79),RockwellCoastalScenery.SeaLevel,z);
            var t=ships[i]=new GameObject("Coastal escort "+(i+1)).transform;
            t.SetParent(transform,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=hull;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paints[0];
            var body=t.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            var hit=t.gameObject.AddComponent<BoxCollider>();hit.size=new Vector3(7,4.6f,37);hit.center=Vector3.up*.4f;
            void Part(string label,float x,float y,float z0,float w,float h,float l,int color,float tilt=0){
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name=label;part.transform.SetParent(t,false);
                part.transform.localPosition=new Vector3(x,y,z0);
                part.transform.localScale=new Vector3(w,h,l);
                part.transform.localRotation=Quaternion.Euler(tilt,0,0);
                var col=part.GetComponent<Collider>();col.enabled=false;Destroy(col);
                part.GetComponent<Renderer>().sharedMaterial=paints[color];
            }
            Part("Shelter deck",0,3.55f,-1,6,1.8f,19,1);
            Part("Bridge",0,5.6f,4,4.7f,3,5,1);
            Part("Windows",0,6.6f,4,5,.65f,5.2f,2);
            Part("Roof",0,7.2f,4,5.5f,.5f,5.6f,0);
            Part("Mast",0,10,1,.28f,11,.28f,2);
            Part("Radar",0,14,1,4,.8f,.55f,1);
            Part("Yard",0,11,1,6,.22f,.22f,2);
            Part("Ensign",0,12.6f,-.2f,.08f,1.3f,2.4f,3);
            foreach(int s in new[]{-1,1}){
                Part("Funnel",0,6,-5+s*2.4f,2,4,2,0,-8);
                Part("Cap",0,8,-5.27f+s*2.4f,2.1f,.7f,2.1f,2,-8);
                Part("Turret",0,3.6f,s*13,3.6f,2,3.6f,1);
                for(int k=-1;k<=1;k+=2)Part("Barrel",k*.47f,4.4f,s*16,.35f,.35f,5,2,-s*12);
                for(int j=0;j<7;j++)Part("Porthole",s*3.04f,3.65f,j*2.3f-8,.12f,.45f,.68f,2);
            }
        }
        PositionShips();
    }
    void FixedUpdate(){elapsed+=Time.fixedDeltaTime;PositionShips();}
    void PositionShips(){
        for(int i=0;i<ships.Length && i<stations.Length;i++){
            if(!ships[i])continue;
            float wave=elapsed*.87f+i;
            ships[i].SetPositionAndRotation(stations[i]+Vector3.right*(18*(1-Mathf.SmoothStep(0,1,elapsed/9)))+Vector3.up*(.16f*Mathf.Sin(wave)),
                Quaternion.Euler(.6f*Mathf.Cos(wave),-12+i*7,1.2f*Mathf.Sin(wave)));
        }
    }
    void OnDestroy(){if(hull)Destroy(hull);if(paints!=null)foreach(var m in paints)Destroy(m);}
}