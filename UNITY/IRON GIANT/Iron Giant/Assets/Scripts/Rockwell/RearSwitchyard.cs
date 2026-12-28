using UnityEngine;

public sealed partial class RockwellCoastalScenery
{
    // Station coordinates are in world metres. Keep the existing z <= 4.5 switchyard clear.
    public GameObject RearSwitchyard(Transform station, Material live)
    {
        var steel=new StreetMesh(Vector3.zero);
        var glow=new StreetMesh(Vector3.zero);
        var beam=Paint.Chrome;
        var dark=Paint.Navy;
        var porcelain=Paint.Glass;
        void Stack(Vector3 p,int rings,float radius){
            steel.Rod(p,p+Vector3.up*(rings*.18f+.28f),radius*.49f,dark);
            for(int j=0;j<rings;j++){
                var a=p+Vector3.up*(.1f+.18f*j);
                steel.Rod(a,a+Vector3.up*.085f,radius,porcelain,10,radius*.78f);
            }
        }
        // Three open transformer bays and crossed angle-iron columns.
        for(int i=0;i<4;i++){
            float x=-4.5f+3*i;
            foreach(float z in new[]{5.45f,8.35f}){
                foreach(int s in new[]{-1,1})steel.Block(new(x+s*.23f,2,z),.075f,13,.075f,beam);
                for(int j=0;j<12;j++){
                    float y=-4+j;
                    foreach(int s in new[]{-1,1})
                        steel.Rod(new(x+s*.23f,y,z),new(x-s*.23f,y+1,z),.038f,beam,4);
                }
            }
            if(i==3)break;
            float mid=x+1.5f;
            steel.Block(new(mid,-1.85f,6.9f),2.72f,5.25f,2.52f,dark);
            foreach(float y in new[]{.88f,4.44f,8.1f}){
                steel.Block(new(mid,y,6.9f),3.12f,.18f,3.54f,beam);
                glow.Block(new(mid,y-.13f,6.9f),2.93f,.07f,3.45f,Paint.White);
                if(y>7)continue;
                foreach(float dx in new[]{-.57f,.57f}){
                    Stack(new(mid+dx,y+.09f,6.18f),14,.42f);
                    Stack(new(mid+dx,y+.09f,7.56f),14,.42f);
                }
                steel.Rod(new(x+.23f,y+3.01f,6.18f),new(x+2.77f,y+3.01f,6.18f),.055f,beam);
            }
        }
        // Taller relay house on the left, stepped concrete cooling fins on the right.
        steel.Block(new(-6.54f,3.2f,7),3.08f,15.4f,3.6f,beam);
        steel.Block(new(-6.54f,10.96f,7),3.48f,.31f,4,Paint.Slate);
        for(int i=0;i<3;i++){
            float x=-7.42f+i*.88f;
            steel.Block(new(x,8.5f,5.18f),.48f,1.98f,.15f,dark);
            glow.Block(new(x,8.5f,5.095f),.32f,1.8f,.035f,Paint.White);
            Stack(new(x,11.1f,6.6f),8,.19f);
            Vector3 last=new(x,12.76f,6.6f);
            for(int j=1;j<=10;j++){
                float t=j*.1f;
                Vector3 p=new(x+6*t,12.76f-4.55f*t-1.42f*Mathf.Sin(t*Mathf.PI),6.6f+i*.39f*t);
                steel.Rod(last,p,.035f,Paint.Coal,5);last=p;
            }
        }
        steel.Block(new(6.1f,.96f,7),2.84f,11,3.52f,Paint.Slate);
        for(int i=0;i<4;i++){
            steel.Block(new(6.4f,6.45f-i*.78f,7),3.9f,.38f,4,beam);
            glow.Block(new(6.4f,6.22f-i*.78f,7),3.7f,.08f,3.82f,Paint.White);
        }
        GameObject Place(StreetMesh batch,string title,Material mat){
            var obj=batch.Finish(this,title);
            obj.transform.SetPositionAndRotation(station.position,station.rotation);
            obj.transform.SetParent(station,true);
            obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
            return obj;
        }
        Place(steel,"Relay house and transformer banks",streetPaint);
        return Place(glow,"Switchyard blue strips",live);
    }
}