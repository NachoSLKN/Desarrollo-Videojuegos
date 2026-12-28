// BlinkRoutine adapted from VRM Consortium UniVRM v0.99.4
// Assets/VRM/Runtime/BlendShape/Blinker.cs. See UniVRM-LICENSE.txt.
using UnityEngine;
using System.Collections;

[DefaultExecutionOrder(460)]
public sealed class PaintedEyes : MonoBehaviour
{
    const float CloseSeconds=.085f, ClosingTime=.055f, OpeningSeconds=.12f;
    float blink,next;
    Vector2 gaze,goal;
    Transform head;
    Renderer skin;
    Matrix4x4 rest;
    Vector4 shape;
    Color lid;
    MaterialPropertyBlock block;
    public static void Bind(Transform root,string id)
    {
        // Model-space height, half spacing, horizontal and vertical radii in metres.
        Vector4 v;
        Color tint;
        switch(id){
            case "Suspenders":v=new(1.675f,.038f,.021f,.008f);tint=new Color32(201,147,118,255);break;
            case "Mustache":v=new(1.595f,.035f,.013f,.016f);tint=new Color32(155,102,79,255);break;
            case "Veteran":v=new(1.585f,.049f,.018f,.011f);tint=new Color32(213,140,126,255);break;
            case "Schoolboy":v=new(1.209f,.039f,.013f,.016f);tint=new Color32(248,192,168,255);break;
            case "Blonde":v=new(1.188f,.044f,.024f,.014f);tint=new Color32(230,177,142,255);break;
            case "Officer":v=new(1.569f,.038f,.013f,.009f);tint=new Color32(194,141,111,255);break;
            case "Mechanic":v=new(1.582f,.046f,.022f,.019f);tint=new Color32(233,155,132,255);break;
            default:return;
        }
        var h=System.Array.Find(root.GetComponentsInChildren<Transform>(),t=>t.name=="Head");
        var r=root.GetComponentInChildren<SkinnedMeshRenderer>();
        if(!h || !r || root.GetComponent<PaintedEyes>())return;
        var eyes=root.gameObject.AddComponent<PaintedEyes>();
        eyes.skin=r;eyes.head=h;eyes.shape=v;eyes.lid=tint.linear;
        eyes.rest=root.worldToLocalMatrix*h.localToWorldMatrix;
    }
    void OnEnable()
    {
        block ??= new MaterialPropertyBlock();
        StartCoroutine(BlinkRoutine());
    }
    void OnDisable(){
        StopAllCoroutines();blink=0;
        if(skin && block!=null){skin.GetPropertyBlock(block);block.SetVector("_CastEyes",Vector4.zero);skin.SetPropertyBlock(block);}
    }
    void LateUpdate(){
        if(!skin || !head || !skin.isVisible)return;
        if(Time.time>=next){
            next=Time.time+Random.Range(.9f,3.8f);
            goal=new Vector2(Random.Range(-.33f,.33f),Random.Range(-.15f,.15f));
        }
        gaze=Vector2.MoveTowards(gaze,goal,Time.deltaTime*4);
        skin.GetPropertyBlock(block);
        block.SetMatrix("_CastFace",rest*head.worldToLocalMatrix);
        block.SetVector("_CastEyes",shape);
        block.SetVector("_CastLook",new Vector4(gaze.x,gaze.y,blink,0));
        block.SetVector("_CastLid",lid);
        skin.SetPropertyBlock(block);
    }
        IEnumerator BlinkRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(2.2f,5.6f));
                // close
                var value = 0.0f;
                var closeSpeed = 1.0f / CloseSeconds;
                while (true)
                {
                    value += Time.deltaTime * closeSpeed;
                    if (value >= 1.0f)
                    {
                        break;
                    }

                    blink = value;
                    yield return null;
                }
                blink = 1.0f;

                // wait...
                yield return new WaitForSeconds(ClosingTime);

                // open
                value = 1.0f;
                var openSpeed = 1.0f / OpeningSeconds;
                while (true)
                {
                    value -= Time.deltaTime * openSpeed;
                    if (value < 0)
                    {
                        break;
                    }

                    blink = value;
                    yield return null;
                }
                blink = 0;
            }
        }

}
