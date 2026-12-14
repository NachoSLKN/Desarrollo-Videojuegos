using UnityEngine;
using System.Collections;

[DefaultExecutionOrder(800)]
public sealed class RecoveryEffects : MonoBehaviour
{
    RockwellReassembly owner;
    RockwellPart[] pieces;
    PartBadge[] badges;
    Renderer[][] surfaces;
    Transform[] flames,smoke;
    Material fire,vapor;
    Sprite boom;
    float start;
    public void Bind(RockwellReassembly assembly,RockwellPart[] parts,ComicImpactBurst burst,Vector3 origin)
    {
        owner=assembly;pieces=parts;start=Time.time;
        var ui=new GameObject("Part markers",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
        ui.transform.SetParent(transform,false);
        ui.renderMode=RenderMode.ScreenSpaceOverlay;
        ui.sortingOrder=3;
        badges=new PartBadge[parts.Length];surfaces=new Renderer[parts.Length][];
        flames=new Transform[parts.Length];smoke=new Transform[parts.Length];
        fire=new Material(Resources.Load<Material>("CourseFire"));
        vapor=new Material(Resources.Load<Material>("CourseSmoke"));
        vapor.SetColor("_BaseCoior",new Color(.15f,.16f,.19f,1));
        for(int i=0;i<parts.Length;i++)
        {
            var part=parts[i];
            surfaces[i]=part.GetComponentsInChildren<Renderer>();
            var badge=badges[i]=new GameObject(part.Identifier,typeof(RectTransform),typeof(CanvasRenderer),typeof(PartBadge)).GetComponent<PartBadge>();
            badge.transform.SetParent(ui.transform,false);
            badge.raycastTarget=false;
            if(!part.Recoverable)continue;
            flames[i]=Billboard(fire);smoke[i]=Billboard(vapor);
        }
        var art=Resources.Load<BreakupArt>("BreakupArt");
        if(art&&art.boom)boom=Sprite.Create(art.boom,new Rect(0,0,art.boom.width,art.boom.height),Vector2.one*.5f,art.boom.width);
        if(burst)StartCoroutine(Captions(burst,origin));
    }
    IEnumerator Captions(ComicImpactBurst burst,Vector3 center)
    {
        for(int i=0;i<2;i++)
        {
            var cam=Camera.main;
            var right=cam?cam.transform.right:Vector3.right;
            var towards=cam?(cam.transform.position-center).normalized:Vector3.forward;
            var effect=Instantiate(burst,center+Vector3.up*(i==0?1.45f:3.3f)+right*(i==0?-1.65f:1.55f)+towards*2,Quaternion.identity);
            if(boom)effect.SetCaption(boom);
            effect.SetScaleMultiplier(i==0?2.1f:1.7f);
            yield return new WaitForSeconds(.23f);
        }
    }
    Transform Billboard(Material surface)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Quad);
        var c=o.GetComponent<Collider>();c.enabled=false;Destroy(c);
        o.name=surface.name;
        o.transform.SetParent(transform,false);
        var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=surface;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return o.transform;
    }
    void LateUpdate()
    {
        var cam=Camera.main;if(!cam||!owner)return;
        float age=Time.time-start;
        for(int i=0;i<pieces.Length;i++)
        {
            var part=pieces[i];
            var badge=badges[i];
            if(!part||part.Collected)
            {
                badge.gameObject.SetActive(false);
                Clear(i);continue;
            }
            var p=part.transform.position;
            foreach(var surface in surfaces[i])
                if(surface&&surface.enabled)p.y=Mathf.Max(p.y,surface.bounds.max.y);
            if(flames[i])
            {
                float heat=Mathf.Clamp01((4.8f+i*.21f-age)*.8f);
                float haze=Mathf.Clamp01((8+i*.18f-age)*.48f);
                if(haze<=0)Clear(i);
                else
                {
                    float scale=1.6f+.2f*Mathf.Sin(i+age*7);
                    flames[i].SetPositionAndRotation(p+Vector3.up*.44f,cam.transform.rotation);
                    flames[i].localScale=new Vector3(scale,scale*1.35f,1)*heat;
                    smoke[i].SetPositionAndRotation(p+Vector3.up*1.65f,cam.transform.rotation);
                    smoke[i].localScale=new Vector3(1.7f,3.8f,1)*haze*Mathf.Clamp01(age*3);
                }
            }
            Vector3 screen=cam.WorldToScreenPoint(p);
            bool show=owner.State!=RockwellReassembly.Phase.Exploding;
            badge.gameObject.SetActive(show);
            if(!show)continue;
            bool selected=part==owner.Controlled;
            float size=Mathf.Clamp(Screen.height*.046f,28,58)*(selected?1.3f:1);
            badge.Show(selected,!part.Recoverable);
            badge.rectTransform.sizeDelta=Vector2.one*size;
            // Keep a separate edge cue for every part behind the camera.
            if(screen.z<=0)
            {
                screen.x=Screen.width*(i+1f)/(pieces.Length+1f);
                screen.y=0;
            }
            screen.x=Mathf.Clamp(screen.x,size*.5f,Screen.width-size*.5f);
            screen.y=Mathf.Clamp(screen.y+size*(.83f+.065f*Mathf.Sin(age*3+i)),size,Screen.height-size*.5f);
            screen.z=0;
            badge.rectTransform.position=screen;
        }
    }
    void Clear(int i)
    {
        if(!flames[i])return;
        Destroy(flames[i].gameObject);Destroy(smoke[i].gameObject);
    }
    void OnDestroy(){Destroy(fire);Destroy(vapor);Destroy(boom);}
}
