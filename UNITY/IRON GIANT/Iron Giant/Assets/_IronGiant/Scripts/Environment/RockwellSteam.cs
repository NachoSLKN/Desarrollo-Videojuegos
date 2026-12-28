using UnityEngine;

public sealed class RockwellSteam : MonoBehaviour
{
    Material smoke, plumeInk;
    Sprite art;
    SpriteRenderer plume;
    AudioSource whistle;
    AudioClip call;
    ParticleSystem steam;
    float nextCall;
    float pulse;

    public void Build(Texture2D texture)
    {
        if(texture)
        {
            art=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.137f,.083f),texture.width/4f);
            plume=new GameObject("Halftone exhaust").AddComponent<SpriteRenderer>();
            plume.transform.SetParent(transform,false);
            plume.sprite=art;
            plumeInk=new Material(Resources.Load<Shader>("ComicPlume"));
            plume.sharedMaterial=plumeInk;
        }
        steam=new GameObject("Steam puffs").AddComponent<ParticleSystem>();
        steam.transform.SetParent(transform,false);
        steam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=steam.main;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startLifetime=new ParticleSystem.MinMaxCurve(1.7f,2.7f);
        main.startSize=new ParticleSystem.MinMaxCurve(.74f,1.34f);
        main.startSpeed=0;
        main.maxParticles=64;
        main.startRotation=new ParticleSystem.MinMaxCurve(-.4f,.4f);
        var shape=steam.shape;shape.enabled=false;
        var emission=steam.emission;emission.enabled=false;
        var velocity=steam.velocityOverLifetime;velocity.enabled=true;
        velocity.space=ParticleSystemSimulationSpace.World;
        velocity.y=1.65f;
        var size=steam.sizeOverLifetime;size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.35f),new Keyframe(.58f,1.8f),new Keyframe(1,0)));
        smoke=new Material(Resources.Load<Material>("CourseSmoke"));
        smoke.SetColor("_BaseCoior",new Color(.25f,.28f,.33f,1));
        steam.GetComponent<ParticleSystemRenderer>().sharedMaterial=smoke;
        steam.Play();
        whistle=gameObject.AddComponent<AudioSource>();
        whistle.spatialBlend=1;whistle.dopplerLevel=.55f;
        whistle.rolloffMode=AudioRolloffMode.Linear;
        whistle.minDistance=7;whistle.maxDistance=155;whistle.volume=.48f;
        const int rate=24000;
        float[] samples=new float[rate*2];
        var noise=new System.Random(35);
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)rate;
            bool second=t>.73f;
            float age=second?t-.73f:t;
            float envelope=Mathf.Clamp01(age/.07f)*Mathf.Clamp01(((second?1.18f:.52f)-age)/.19f);
            float phase=2*Mathf.PI*(age*(second?383:351)-1.4f*(1-Mathf.Exp(-age*18)))+.1f*Mathf.Sin(31*age);
            samples[i]=envelope*(.39f*Mathf.Sin(phase)+.23f*Mathf.Sin(phase*1.249f)+.14f*Mathf.Sin(phase*1.503f)+.048f*((float)noise.NextDouble()-.5f));
        }
        call=AudioClip.Create("Rockwell double whistle",samples.Length,1,rate,false);
        call.SetData(samples,0);
        nextCall=Time.time+2;
    }

    void LateUpdate()
    {
        var cam=Camera.main;
        if(!cam)return;
        float dist=(cam.transform.position-transform.position).sqrMagnitude;
        if(dist<155*155 && Time.time>=nextCall)
        {
            whistle.PlayOneShot(call);
            nextCall=Time.time+23;
        }
        if(Time.time>=pulse){
            pulse=Time.time+.16f;
            if(dist<190*190)steam.Emit(whistle.isPlaying?4:2);
        }
        if(!plume)return;
        plume.enabled=dist<210*210;
        plume.transform.rotation=cam.transform.rotation;
        float sign=Vector3.Dot(cam.transform.right,transform.forward)>0?-1:1;
        float scale=(whistle.isPlaying?1.25f:1)+.065f*Mathf.Sin(Time.time*11);
        plume.transform.localScale=new Vector3(sign*scale,scale,1);
    }
    void OnDestroy(){Destroy(plumeInk);Destroy(smoke);Destroy(art);Destroy(call);}
}
