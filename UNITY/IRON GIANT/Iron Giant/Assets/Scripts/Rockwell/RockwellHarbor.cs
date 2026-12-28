using UnityEngine;

public sealed partial class RockwellCoastalScenery
{
    // Keep the encounter on the water even if the lantern changes elevation.
    public Vector3 OpenWater => origin+new Vector3(158,SeaLevel,28);
    TerrainData authored, bay;
    TerrainCollider ground;
    static float BayEdge(float z)
    {
        float a=Mathf.Abs(z);
        float arc=84+32*Mathf.Pow(Mathf.Clamp01(a/64),2);
        return Mathf.Lerp(arc,49,Mathf.SmoothStep(0,1,Mathf.InverseLerp(64,112,a)));
    }

    void ShapeBay()
    {
        // The saved bay is already sculpted. Respect further edits in Terrain tools.
        if(nativeTerrain.terrainData.name=="RockwellBay")return;
        authored=nativeTerrain.terrainData;
        bay=Instantiate(authored);
        bay.name="Rockwell bay (runtime)";
        var step=bay.heightmapScale;
        var local=origin-nativeTerrain.transform.position;
        int x0=Mathf.FloorToInt((local.x+50)/step.x);
        int z0=Mathf.FloorToInt((local.z-114)/step.z);
        int w=Mathf.CeilToInt(79/step.x), h=Mathf.CeilToInt(228/step.z);
        var heights=bay.GetHeights(x0,z0,w,h);
        for(int j=0;j<h;j++)
        for(int i=0;i<w;i++){
            float x=(x0+i)*step.x-local.x,z=(z0+j)*step.z-local.z;
            float old=OriginalShore(z), edge=Shore(z);
            if(edge<=old || x<old-6)continue;
            float cliff=Mathf.SmoothStep(0,1,Mathf.InverseLerp(23,61,Mathf.Abs(z)));
            float shelf=1.05f+cliff*(z>0?14:8);
            float noise=Mathf.PerlinNoise(x*.11f,z*.11f);
            float y=SeaLevel-.1f+Mathf.Min(0,edge-x)*.55f+
                (shelf+cliff*noise*2)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,Mathf.Lerp(9,4,cliff),edge-x));
            float pad=Vector2.Distance(new Vector2(x,z),new Vector2(102,61));
            y=Mathf.Lerp(14.4f,y,Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,8,pad)));
            float fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(old-6,old+2,x))*
                       Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,5,edge-old))*
                       Mathf.SmoothStep(0,1,Mathf.InverseLerp(-10,-4,edge-x));
            float before=heights[j,i];
            heights[j,i]=Mathf.Lerp(before,Mathf.Max(before,(local.y+y)/step.y),fade);
        }
        bay.SetHeights(x0,z0,heights);
        nativeTerrain.terrainData=bay;
        ground=nativeTerrain.GetComponent<TerrainCollider>();
        if(ground)ground.terrainData=bay;
        nativeTerrain.Flush();
    }

    void RestoreBay()
    {
        if(!bay)return;
        if(nativeTerrain && nativeTerrain.terrainData==bay)nativeTerrain.terrainData=authored;
        if(ground && ground.terrainData==bay)ground.terrainData=authored;
        Destroy(bay);
    }

    void WorkingHarbor()
    {
        var timber=new Color(.32f,.17f,.095f);
        var oak=new Color(.56f,.35f,.2f);
        var lineMat=MakeMaterial(new Color(.74f,.58f,.33f));
        void Rope(Vector3 a,Vector3 b,float sag,float thickness=.032f)
        {
            var line=new GameObject("Hemp line").AddComponent<LineRenderer>();
            line.transform.SetParent(transform,false);
            line.sharedMaterial=lineMat;line.useWorldSpace=true;
            line.positionCount=9;line.widthMultiplier=thickness;
            for(int i=0;i<=8;i++){
                float u=i/8f;
                line.SetPosition(i,origin+Vector3.Lerp(a,b,u)-Vector3.up*(4*u*(1-u)*sag));
            }
        }
        var trawler=Resources.Load<GameObject>("PeriodCast/Fisher_Boat");
        foreach(float z in new[]{-9f,12f,22f}){
            float x=Shore(z)-6;
            float deck=SeaLevel+1.12f;
            Vector3 start=new Vector3(x,deck,z);
            Box("Pier stringers",start+new Vector3(10,-.18f,0),new Vector3(20,.27f,3.2f),timber,true);
            for(int i=0;i<40;i++)
                Box("Pier plank",start+new Vector3(.25f+i*.5f,0,0),new Vector3(.487f,.1f,3.36f),i%3==0?timber:oak);
            foreach(int side in new[]{-1,1}){
                Vector3 prev=default;
                for(int i=0;i<=5;i++){
                    var post=start+new Vector3(i*3.94f,0,side*1.52f);
                    float bottom=FloorHeight(post.x,post.z)-.4f;
                    float length=Mathf.Max(1.3f,post.y+1.1f-bottom);
                    Primitive("Mooring pile",PrimitiveType.Cylinder,post+Vector3.up*(1.1f-length*.5f),new Vector3(.29f,length*.5f,.29f),timber,false);
                    var top=post+Vector3.up*.83f;
                    Primitive("Rope collar",PrimitiveType.Cylinder,top,new Vector3(.345f,.081f,.345f),new Color(.72f,.55f,.34f),false);
                    if(i>0 && (side<0||i!=4))Rope(prev,top,.49f,.062f);
                    if(side<0 && i==4){
                        for(int k=0;k<=10;k++){
                            var knot=Vector3.Lerp(prev,top,k/10f);
                            Rope(knot,knot-Vector3.up*1.46f,0,.022f);
                        }
                        for(int k=0;k<=6;k++)Rope(prev-Vector3.up*k*.235f,top-Vector3.up*k*.235f,.09f,.022f);
                    }
                    prev=top;
                }
                if(!trawler)continue;
                var launch=Instantiate(trawler,transform,false);
                var moored=start+new Vector3(side>0?14:9,-1.2f,side*3.28f);
                launch.transform.SetPositionAndRotation(origin+moored,Quaternion.Euler(0,side>0?0:180,0));
                Rope(start+new Vector3(side>0?15.76f:7.88f,.83f,1.52f*side),moored+Vector3.up*.74f,.28f);
            }
            for(int i=0;i<3;i++){
                var crate=start+new Vector3(6+i*.83f,.41f,-.89f);
                Box("Lobster pot",crate,new Vector3(.74f,.72f,.65f),oak);
                for(int j=-1;j<=1;j++)Box("Pot band",crate+Vector3.right*j*.26f,new Vector3(.046f,.75f,.68f),timber);
            }
        }
    }
}