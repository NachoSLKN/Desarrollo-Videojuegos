using UnityEngine;
public static class MetroSound {
    static AudioClip air, train, slide;
    static AudioClip Make(int kind){
        const int rate=22050;
        int n=kind==2?31972:rate*12;
        float[] data=new float[n];
        System.Random random=new System.Random(812+kind);
        float slow=0,fast=0;
        for(int i=0;i<n;i++){
            float t=(float)i/rate,p=(float)i/n;
            float noise=(float)random.NextDouble()*2-1;
            slow+=.018f*(noise-slow);fast+=.21f*(noise-fast);
            float wave=2*Mathf.PI*t;
            float value=kind==0?slow*1.6f+fast*.12f+.034f*Mathf.Sin(100*wave):
                kind==1?.17f*Mathf.Sin(55*wave)+.045f*Mathf.Sin(110*wave)+slow*.9f:
                (.3f*fast+.08f*Mathf.Sin(163*wave))*Mathf.Sin(p*Mathf.PI)+.3f*noise*Mathf.Exp(-90*Mathf.Abs(p-.94f));
            data[i]=value*Mathf.Clamp01(100*Mathf.Min(p,1-p));
        }
        var clip=AudioClip.Create("Metro "+kind,n,1,rate,false);clip.SetData(data,0);return clip;
    }
    static AudioSource Source(GameObject go,AudioClip clip,float volume,float spatial){
        var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.clip=clip;s.volume=volume;s.spatialBlend=spatial;s.minDistance=2;s.maxDistance=22;s.dopplerLevel=0;return s;
    }
    public static AudioSource Ambience(GameObject host,out AudioSource room){
        if(!air)air=Make(0);if(!train)train=Make(1);
        room=Source(host,air,.52f,0);
        room.loop=true;
        room.Play();
        // Spatial ventilation along the platform, offset to avoid doubling the same samples.
        for(int i=0;i<3;i++){
            var vent=new GameObject("Ventilación "+(i+1));
            vent.transform.SetParent(host.transform,false);
            vent.transform.position=new Vector3(-5.4f,3.3f,15+11*i);
            var fan=Source(vent,air,.24f,1);
            fan.pitch=.84f+.09f*i;
            fan.time=1+3*i;
            fan.loop=true;
            fan.Play();
        }
        var motor=Source(host,train,.32f,1);motor.loop=true;motor.Play();return motor;
    }
    public static AudioSource Door(GameObject host){
        if(!slide)slide=Make(2);return Source(host,slide,.65f,1);
    }
}

