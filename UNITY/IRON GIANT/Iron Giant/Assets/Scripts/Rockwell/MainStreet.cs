using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed partial class RockwellCoastalScenery
{
    // One point-sampled paint strip shared by the shop and curb meshes.
    Texture2D enamel;
    Material streetPaint;
    enum Paint { Coal, Ivory, Cherry, Jade, Brass, Chrome, Wood, Navy, Mint, Glass, Brick, Olive, Gold, Leather, White, Slate }

    // Keep each shop's trim on its own fracture root. Curb furniture stays on the pavement.
    sealed class StreetMesh
    {
        readonly List<Vector3> v=new();
        readonly List<Vector2> uv=new();
        readonly List<int> faces=new();
        readonly Vector3 pivot;
        public StreetMesh(Vector3 at) {pivot=at;}

        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Paint color,bool tri=false)
        {
            int i=v.Count;
            v.Add(a-pivot); v.Add(b-pivot); v.Add(c-pivot);
            if(!tri)v.Add(d-pivot);
            var pixel=new Vector2(((int)color+.5f)/16,.5f);
            while(uv.Count<v.Count)uv.Add(pixel);
            faces.Add(i); faces.Add(i+1); faces.Add(i+2);
            if(tri)return;
            faces.Add(i); faces.Add(i+2); faces.Add(i+3);
        }

        public void Block(Vector3 p,float w,float h,float depth,Paint paint,Quaternion? rotation=null)
        {
            var q=rotation??Quaternion.identity;
            var a=q*Vector3.right*(w*.5f);
            var b=q*Vector3.up*(h*.5f);
            var c=q*Vector3.forward*(depth*.5f);
            void End(Vector3 x,Vector3 y,Vector3 z)
            {
                Face(p+z-x-y,p+z+x-y,p+z+x+y,p+z-x+y,paint);
                Face(p-z+x-y,p-z-x-y,p-z-x+y,p-z+x+y,paint);
            }
            End(a,b,c);End(b,c,a);End(c,a,b);
        }

        public void Rod(Vector3 start,Vector3 end,float r,Paint paint,int sides=8,float top=-1)
        {
            var axis=(end-start).normalized;
            var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.96f?Vector3.right:Vector3.up).normalized;
            var y=Vector3.Cross(axis,x);
            if(top<0)top=r;
            Vector3 last=x;
            for(int j=1;j<=sides;j++)
            {
                float t=2*Mathf.PI*j/sides;
                var next=x*Mathf.Cos(t)+y*Mathf.Sin(t);
                var a=start+last*r;var b=start+next*r;
                var c=end+next*top;var d=end+last*top;
                Face(a,b,c,d,paint);
                Face(start,b,a,a,paint,true);
                Face(end,d,c,c,paint,true);
                last=next;
            }
        }

        public GameObject Finish(RockwellCoastalScenery street,string name)
        {
            var m=street.NewMesh(name,v.ToArray(),new[]{faces});
            m.SetUVs(0,uv);
            return street.MeshObject(name,m,pivot,Vector3.one,street.streetPaint);
        }
    }

    void PaintStreet()
    {
        enamel=new Texture2D(16,1,TextureFormat.RGBA32,false){name="Rockwell enamel",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        string[] chips={"202633","FFE4AE","CF3723","21645D","AC7840","B5C9CB","754731","274766",
            "87C3B1","38586B","9B432F","465830","F5AA36","482829","FFF6D8","59616C"};
        for(int i=0;i<chips.Length;i++)
        {
            ColorUtility.TryParseHtmlString("#"+chips[i],out var c);
            enamel.SetPixel(i,0,c);
        }
        enamel.Apply(false,true);
        streetPaint=MakeMaterial(Color.white);
        streetPaint.mainTexture=enamel;
        streetPaint.SetFloat("_StrokeWidth",.004f);
        streetPaint.SetFloat("_MinimumShade",.46f);
    }

    void PaintedType(string copy,Vector3 at,Vector3 face,float width,float height,Color tint)
    {
        if(!lettering)return;
        var text=new GameObject("Enamel lettering").AddComponent<TextMeshPro>();
        text.transform.SetParent(transform,false);
        text.transform.SetPositionAndRotation(origin+at,Quaternion.LookRotation(-face));
        ComicType.Apply(text);
        text.text=copy;
        text.alignment=TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta=new Vector2(width,height);
        text.enableAutoSizing=true;
        text.fontSizeMin=.65f;
        text.fontSizeMax=height*9;
        text.color=tint;
        text.GetComponent<MeshRenderer>().enabled=false;
        signs.Add(text);
    }

    void ShopDetails(int side,int index,float z)
    {
        var face=Vector3.left*side;
        Vector3 P(float outwards,float y,float along=0)=>new(side*(5.57f-outwards),y,z+along);
        var b=new StreetMesh(P(0,1));
        void Panel(float x,float y,float at,float thick,float h,float w,Paint tint)=>b.Block(P(x,y,at),thick,h,w,tint);
        bool diner=side<0 && index==1;
        bool pharmacy=side<0 && index==0;
        if(!diner)
        {
            // Recessed glass entry and brass plate between the two display windows.
            Panel(.21f,1.21f,0,.11f,2.24f,1.38f,Paint.Coal);
            Panel(.28f,1.19f,0,.065f,2.16f,1.21f,index%2==0?Paint.Jade:Paint.Brick);
            Panel(.325f,1.53f,0,.04f,1.28f,1.02f,Paint.Glass);
            Panel(.33f,.25f,0,.035f,.25f,1.13f,Paint.Brass);
            Panel(.36f,1,-.46f,.07f,.38f,.06f,Paint.Ivory);
            Panel(.26f,.13f,0,.52f,.094f,1.52f,Paint.Slate);
            for(int j=-1;j<=1;j+=2)
            {
                Panel(.2f,.37f,2.35f*j,.23f,.23f,2.16f,Paint.Leather);
                Panel(.235f,.51f,2.35f*j,.27f,.07f,2.21f,Paint.Ivory);
                Panel(.2f,1.92f,2.35f*j,.052f,.085f,1.96f,Paint.Jade);
                Panel(.16f,1.22f,4.07f*j,.18f,2.27f,.25f,Paint.Ivory);
            }
        }
        if(pharmacy || diner)
        {
            float at=diner?3.73f:-3.7f;
            float mid=diner?4.58f:4.34f;
            for(int j=-1;j<=1;j+=2)Panel(.69f,mid+j*.94f,at,1.48f,.093f,.1f,Paint.Coal);
            Panel(1.23f,mid,at,.98f,2.86f,.24f,Paint.Coal);
            Panel(1.23f,mid,at,.88f,2.76f,.27f,diner?Paint.Cherry:Paint.Jade);
            string word=diner?"EAT":"SODA";
            for(int j=-1;j<=1;j+=2)
            {
                for(int n=0;n<word.Length;n++)
                    PaintedType(word[n].ToString(),P(1.23f,mid+(word.Length-1-2*n)*(diner?.345f:.29f),at+j*.15f),
                        Vector3.forward*j,.73f,diner?.74f:.6f,Color.white);
                Panel(1.23f+j*.381f,mid,at,.038f,2.65f,.29f,Paint.Ivory);
            }
            if(diner)
            {
                // A clock caps the projecting lunch sign.
                var clock=P(1.23f,mid+1.69f,at);
                b.Rod(clock-Vector3.forward*.14f,clock+Vector3.forward*.14f,.45f,Paint.Coal,16);
                b.Rod(clock-Vector3.forward*.16f,clock+Vector3.forward*.16f,.376f,Paint.Ivory,16);
                b.Block(clock+Vector3.up*.14f,.04f,.29f,.34f,Paint.Coal);
                b.Block(clock+Vector3.right*.095f,.2f,.04f,.34f,Paint.Coal);
                for(int j=-1;j<=1;j+=2)
                {
                    Panel(.62f,.34f,2.6f*j,.39f,.46f,3.54f,Paint.Brick);
                    Panel(.72f,.59f,2.6f*j,.28f,.09f,3.58f,Paint.Ivory);
                    for(int n=0;n<2;n++)
                    {
                        var pot=P(.91f,.1f,(1.83f+1.64f*n)*j);
                        b.Rod(pot,pot+Vector3.up*.37f,.21f,Paint.Leather,8,.29f);
                        b.Rod(pot+Vector3.up*.34f,pot+Vector3.up*.91f,.35f,Paint.Olive,10,.3f);
                    }
                }
            }
            else
            {
                // Pharmacy wraparound corner with a cream band and painted window lettering.
                Panel(.16f,2.86f,0,.13f,.64f,8.74f,Paint.Ivory);
                b.Block(P(-2.87f,2.86f,-4.42f),6,.64f,.14f,Paint.Ivory);
                PaintedType("PHARMACY",P(-2.87f,2.86f,-4.51f),Vector3.back,5,.44f,Ink);
                for(int j=0;j<3;j++)
                {
                    float d=-.96f-1.89f*j;
                    b.Block(P(d,1.34f,-4.42f),1.75f,1.72f,.13f,Paint.Jade);
                    b.Block(P(d,1.34f,-4.51f),1.58f,1.57f,.06f,Paint.Glass);
                    b.Block(P(d,2.28f,-4.74f),1.89f,.09f,.95f,Paint.Jade,Quaternion.Euler(-18,0,0));
                }
                PaintedType("ICE CREAM",P(.235f,1.61f,-2.35f),face,1.77f,.28f,Cream);
                PaintedType("CANDIES",P(.235f,1.61f,2.35f),face,1.75f,.28f,Cream);
            }
        }
        else if(side>0 && index==2)
        {
            var foot=P(.58f,1.31f,-3.72f);
            for(int j=0;j<12;j++)
            {
                var a=foot+Vector3.up*(j*.09f);
                b.Rod(a,a+Vector3.up*.09f,.142f,j%2==0?Paint.White:j%4==1?Paint.Cherry:Paint.Navy,12);
            }
            for(int j=0;j<2;j++)
            {
                float y=1.27f+j*1.17f;
                Panel(.32f,y,-3.72f,.6f,.06f,.09f,Paint.Coal);
                b.Rod(P(.58f,y-.06f,-3.72f),P(.58f,y+.06f,-3.72f),.19f,Paint.Brass);
            }
        }
        else if(side<0 && index==3)
        {
            foreach(int j in new[]{-1,1})
                for(int k=0;k<6;k++)
                    PaintedType("MOVIES"[k].ToString(),P(.75f,6.83f-k*.622f,-3.48f+j*.175f),
                        Vector3.forward*j,1.15f,.63f,Cream);
        }
        b.Finish(this,"Shop fittings");
    }

    // The crane and high tension yard extend away from the playable approaches.
    void OuterWorks(Transform gate,Transform station)
    {
        if(!streetPaint)return;
        Vector3 u=Vector3.up,x=Vector3.right,z=Vector3.forward;
        if(gate)
        {
            var yard=gate.position-origin;
            var b=new StreetMesh(yard);
            Vector3 Ground(float dx,float dz)
            {
                var point=yard+new Vector3(dx,0,dz);
                point.y=FloorHeight(point.x,point.z);
                return point;
            }
            var p=Ground(-14,-32);
            b.Rod(p-u*2,p+u*5,3,Paint.Leather,12,2.4f);
            b.Block(p+u*6,7,2.6f,4.4f,Paint.Brass);
            b.Block(p+u*8+x*1.6f,2.7f,2.4f,3.8f,Paint.Brick);
            b.Block(p+u*8.4f+x*1.64f,2.8f,1.12f,3.87f,Paint.Glass);
            b.Block(p+u*9.3f+x*1.6f,3.1f,.2f,4.2f,Paint.Leather);
            var boom=p+u*7+x*3;
            var tip=boom+x*15+u*17;
            for(int j=-1;j<=1;j+=2)
            {
                var a=boom+z*j;
                var h=tip+z*j;
                var edge=Vector3.Cross((tip-boom).normalized,z)*1.5f;
                b.Rod(a,h,.2f,Paint.Brass);
                b.Rod(a+edge,h+edge,.2f,Paint.Brass);
                for(int k=0;k<12;k++)
                    b.Rod(Vector3.Lerp(a,h,k/12f)+edge*(k%2),Vector3.Lerp(a,h,(k+1)/12f)+edge*((k+1)%2),.118f,Paint.Brick);
                b.Rod(p+u*7-x*3+z*j,h,.06f,Paint.Coal);
                b.Rod(h,h-u*11,.065f,Paint.Coal);
            }
            b.Rod(tip-z*1.3f,tip+z*1.3f,.6f,Paint.Slate);
            b.Rod(tip-u*12,tip-u*11,2.08f,Paint.Coal,14,1.75f);
            b.Rod(tip-u*11.7f,tip-u*11.5f,2.06f,Paint.Gold,14);
            for(int k=0;k<9;k++)
                b.Block(tip-u*12.44f,.56f,1.27f,3.8f, k%2==0?Paint.Brick:Paint.Slate,Quaternion.Euler(k*7,k*33,16));
            for(int i=0;i<17;i++)
            {
                var pile=Ground(-17+i*3.1f,-42+2*Mathf.Sin(i));
                for(int j=0;j<4+i%4;j++)
                    b.Block(pile+u*(j*1.17f),4.6f,1.5f,3.5f,(Paint)(6+(i+j*3)%6),Quaternion.Euler(3*i%9,23*j+i,6));
            }
            // Tangled hoops welded to the side of the salvage piles.
            for(int j=0;j<3;j++)
            {
                var a=Ground(31,-4-10*j);
                b.Rod(a-u,a+u*7,.38f,Paint.Brick);
                for(int k=0;k<3;k++)
                {
                    Vector3 Ring(float t)=>a+u*7+Quaternion.Euler(35*k,41*j+30*k,0)*new Vector3(Mathf.Cos(t)*5,Mathf.Sin(t)*6,0);
                    for(int i=0;i<14;i++)b.Rod(Ring(i*Mathf.PI/7),Ring((i+1)*Mathf.PI/7),.165f,k==0?Paint.Brass:Paint.Brick,5);
                }
            }
            b.Finish(this,"Dean's magnet crane and salvage yard");
        }
        if(!station)return;
        var yardBase=station.position-origin;
        var line=new StreetMesh(yardBase);
        for(int j=-1;j<=1;j+=2)
        {
            var p=yardBase+x*(j*19)+z*15;
            p.y=FloorHeight(p.x,p.z);
            for(int axis=0;axis<4;axis++)
            {
                Vector3 Leg(int n,float level)
                {
                    float angle=n*Mathf.PI*.5f+.7854f;
                    return p+u*level*3.7f+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*Mathf.Lerp(4,.92f,level/6);
                }
                line.Rod(Leg(axis,-1),Leg(axis,0),.35f,Paint.Slate);
                for(int level=0;level<6;level++)
                {
                    var a=Leg(axis,level);
                    var other=Leg(axis+1,level);
                    line.Rod(a,Leg(axis,level+1),.16f,Paint.Slate,6);
                    line.Rod(a,other,.13f,Paint.Slate,6);
                    line.Rod(a,Leg(axis+1,level+1),.085f,Paint.Chrome,5);
                    line.Rod(other,Leg(axis,level+1),.085f,Paint.Slate,5);
                }
            }
            for(int level=0;level<3;level++)
            {
                var beam=p+u*(15+level*3.55f);
                line.Block(beam,12,.37f,.55f,Paint.Slate);
                for(int k=-1;k<=1;k+=2)
                {
                    var end=beam+x*k*5.5f;
                    line.Rod(end,beam-u*2,.115f,Paint.Slate);
                    for(int n=1;n<6;n++)line.Rod(end-u*(n*.25f),end-u*(n*.25f-.15f),.31f,Paint.Mint);
                    var to=yardBase+x*(9*j+k*2.1f)+z*6+u*11;
                    Vector3 Cable(float t)=>Vector3.Lerp(end-u*1.25f,to,t)-u*(Mathf.Sin(t*Mathf.PI)*1.8f);
                    for(int n=0;n<8;n++)line.Rod(Cable(n/8f),Cable((n+1)/8f),.053f,Paint.Coal,5);
                }
            }
        }
        line.Finish(this,"Rockwell high voltage yard");
    }

    void Curbside(int side,float z,int index)
    {
        Vector3 curb=new(side*3.86f,.102f,z);
        var b=new StreetMesh(curb);
        Vector3 up=Vector3.up;
        var post=curb-Vector3.forward*3;
        b.Rod(post,post+up*.48f,.155f,Paint.Coal,10,.093f);
        b.Rod(post+up*.45f,post+up*2.85f,.075f,Paint.Coal,10,.045f);
        b.Rod(post+up*2.82f,post+up*2.96f,.09f,Paint.Coal,8,.198f);
        b.Rod(post+up*2.96f,post+up*3.37f,.16f,Paint.Ivory,6,.24f);
        for(int j=0;j<6;j++)
        {
            float angle=j*Mathf.PI/3;
            var ray=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            b.Rod(post+up*2.93f+ray*.166f,post+up*3.39f+ray*.242f,.018f,Paint.Coal,5);
        }
        b.Rod(post+up*3.37f,post+up*3.6f,.32f,Paint.Coal,8,.04f);
        b.Rod(post+up*3.58f,post+up*3.72f,.039f,Paint.Brass);
        Glaze("Lantern",post+up*3.17f,new Vector3(.3f,.33f,.3f));
        var foot=curb+Vector3.forward*2.55f;
        Transform hinge=null;
        Vector3 solid;

        if(side>0 && index==0)
        {
            solid=new Vector3(.65f,1.35f,.80f);
            // Post office collection box, rounded top and pull slot.
            for(int j=-1;j<=1;j+=2)
                b.Block(foot+new Vector3(0,.19f,j*.31f),.49f,.38f,.072f,Paint.Navy);
            b.Block(foot+up*.68f,.57f,.81f,.79f,Paint.Navy);
            b.Rod(foot+up*1.08f-Vector3.forward*.395f,foot+up*1.08f+Vector3.forward*.395f,.286f,Paint.Navy,14);
            b.Block(foot+new Vector3(-.3f,1.04f,0),.064f,.11f,.62f,Paint.Coal);
            b.Block(foot+new Vector3(-.35f,.97f,0),.074f,.047f,.43f,Paint.Chrome);
            PaintedType("US MAIL",foot+new Vector3(-.3f,.7f,0),Vector3.left,.64f,.2f,Cream);
        }
        else if(side<0 && index==3)
        {
            solid=new Vector3(.86f,2.47f,.99f);
            b.Block(foot+up*1.19f-Vector3.right*.39f,.05f,2.38f,.91f,Paint.Jade);
            b.Block(foot+up*.04f,.8f,.08f,.91f,Paint.Coal);
            var pivot=foot+new Vector3(.42f,0,.45f);
            var door=new StreetMesh(pivot);
            foreach(float edge in new[]{-.43f,.43f})
                door.Block(foot+new Vector3(.42f,1.1f,edge),.05f,2.2f,.055f,Paint.Jade);
            door.Block(foot+new Vector3(.42f,.29f,0),.052f,.58f,.91f,Paint.Jade);
            b.Block(foot+up*2.41f,.93f,.13f,1.04f,Paint.Coal);
            b.Block(foot+up*2.22f,.84f,.22f,.96f,Paint.Ivory);
            for(int j=-1;j<=1;j+=2)
            {
                b.Block(foot+new Vector3(0,.29f,j*.45f),.8f,.58f,.04f,Paint.Jade);
                b.Block(foot+new Vector3(0,1.24f,j*.46f),.68f,1.58f,.024f,Paint.Glass);
                b.Block(foot+new Vector3(0,1.24f,j*.48f),.052f,1.58f,.031f,Paint.Jade);
                PaintedType("PHONE",foot+new Vector3(0,2.22f,j*.49f),j*Vector3.forward,.75f,.2f,Ink);
            }
            for(int j=0;j<3;j++)door.Block(foot+new Vector3(.42f,.84f+j*.4f,0),.05f,.043f,.91f,Paint.Jade);
            door.Block(foot+new Vector3(.46f,1.22f,-.27f),.06f,.27f,.044f,Paint.Brass);
            hinge=door.Finish(this,"Phone booth door").transform;
        }
        else if(index==0 || index==3)
        {
            solid=new Vector3(.42f,.84f,.52f);
            b.Rod(foot,foot+up*.69f,.164f,Paint.Cherry,12);
            for(int i=0;i<2;i++)b.Rod(foot+up*(.04f+i*.54f),foot+up*(.12f+i*.54f),.21f,Paint.Brick);
            b.Rod(foot+up*.68f,foot+up*.84f,.18f,Paint.Gold,10,.066f);
            b.Rod(foot+up*.42f-Vector3.forward*.26f,foot+up*.42f+Vector3.forward*.26f,.09f,Paint.Chrome);
        }
        else
        {
            solid=new Vector3(.15f,1.12f,.15f);
            b.Rod(foot,foot+up*1.12f,.044f,Paint.Slate);
            b.Rod(foot+up*1.18f-Vector3.right*.09f,foot+up*1.18f+Vector3.right*.09f,.16f,Paint.Chrome,12);
            b.Block(foot+up*1.2f,.19f,.119f,.22f,Paint.Coal);
            b.Block(foot+up*1.22f,.195f,.037f,.145f,Paint.Ivory);
        }
        var group=b.Finish(this,"Main Street sidewalk");
        group.layer=groundLayer;
        var lamp=group.AddComponent<CapsuleCollider>();
        lamp.radius=.13f;lamp.height=3.45f;lamp.center=post-curb+up*1.725f;
        var box=group.AddComponent<BoxCollider>();box.size=solid;
        box.center=foot-curb+up*solid.y*.5f;
        if(solid.x<.2f){
            var head=group.AddComponent<SphereCollider>();
            head.center=foot-curb+up*1.18f;head.radius=.17f;
        }
        if(hinge){
            hinge.SetParent(group.transform,true);
            var use=TownSpeaker.Bind(group.transform,"Phone");
            use.door=hinge;use.booth=box;
        }
    }
}
