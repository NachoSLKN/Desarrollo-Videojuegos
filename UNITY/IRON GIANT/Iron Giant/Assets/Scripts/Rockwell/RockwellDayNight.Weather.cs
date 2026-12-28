using UnityEngine;

public sealed partial class RockwellDayNight
{
    enum Snowfall { Light, Moderate, Blizzard, Variable }
    [Header("North ridge")]
    [SerializeField] Snowfall weather = Snowfall.Variable;
    [SerializeField, Range(0,1)] float frostStrength = .72f;
    [SerializeField, Min(.1f)] float frostSeconds = 3;
    [SerializeField, Min(.1f)] float stormSeconds = 8;
    [Header("Shooting stars (seconds)")]
    [SerializeField] Vector2 shootingInterval = new(12,38);

    RockwellCoastalScenery ridge;
    [SerializeField] Texture2D snowflakeArt;
    public Texture2D SnowflakeArt => snowflakeArt;
    ParticleSystem snow;
    Material flakes;
    Texture2D frost;
    float chill, storm, frostAlpha, nextMeteor, duration, remaining, angle, elevation, speed, tail;
    readonly System.Random random = new();
    float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());

    public void BindRidge(RockwellCoastalScenery coast) => ridge = coast;

    void LateUpdate()
    {
        if (!preview || !sky || Time.deltaTime <= 0) return;
        UpdateMeteor(Time.deltaTime);
        float depth = 0;
        if (ridge && player && !player.IsCinematic && !ForestChapter.Active && !SeaPrologue.Active)
        {
            var actor = player.IsHogarth ? player.Hogarth : player.Giant;
            if (actor && actor.activeInHierarchy)
            {
                var p = actor.transform.position - ridge.TownCenter;
                depth = Mathf.Clamp01(RockwellCoastalScenery.SnowDepth(p.x,p.z)/6f)
                    * (1-Mathf.InverseLerp(12,35,p.y-ridge.FloorHeight(p.x,p.z)));
                if(p.y<ridge.FloorHeight(p.x,p.z)-2)depth=0;
                if (depth > 0 && !snow) CreateSnow();
                if (snow) snow.transform.position = actor.transform.position + Vector3.up*31;
            }
        }
        float target = weather switch {
            Snowfall.Light => .16f, Snowfall.Moderate => .5f, Snowfall.Blizzard => 1,
            _ => .56f+.42f*Mathf.Sin(Time.time*.071f)
        };
        if (depth>0 && weather==Snowfall.Variable) target=Mathf.Max(target,.2f);
        storm = Mathf.MoveTowards(storm,target,Time.deltaTime/Mathf.Max(.1f,stormSeconds));
        frostAlpha = Mathf.MoveTowards(frostAlpha,depth,Time.deltaTime/Mathf.Max(.1f,frostSeconds));
        if (chill == 0 && depth == 0) return;
        chill = Mathf.MoveTowards(chill,depth,Time.deltaTime*.8f);
        ApplyFog(NightBlend);
        sky.SetFloat("_Storm",chill*storm);
        if (!snow) return;
        if (chill <= 0) { snow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear); return; }
        if (!snow.isPlaying) {
            var start=snow.emission;
            start.rateOverTime=330;
            snow.Simulate(8f,true,true,false);
            snow.Play();
        }
        var emission = snow.emission;
        emission.rateOverTime = chill*(60+350*storm);
        var wind = snow.velocityOverLifetime;
        float gust = storm*1.35f*Mathf.Sin(Time.time*.35f);
        wind.x = new ParticleSystem.MinMaxCurve(gust-.6f,gust+.6f);
        float drift = storm*.68f*Mathf.Cos(Time.time*.49f);
        wind.z = new ParticleSystem.MinMaxCurve(drift-.4f,drift+.4f);
        flakes.SetColor("_BaseColor",Color.Lerp(Color.white,new Color(.61f,.69f,.92f),NightBlend));
    }

    void ApplyFog(float t)
    {
        float haze = chill*storm;
        RenderSettings.fog = preset.atmosphere || haze>0;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(Color.Lerp(preset.day.fog,preset.night.fog,t),
            Color.Lerp(new Color(.78f,.84f,.87f),new Color(.25f,.31f,.46f),t),haze);
        float normal = Mathf.Lerp(preset.day.fogDensity,preset.night.fogDensity,t);
        RenderSettings.fogDensity = haze==0 ? normal : Mathf.Lerp(preset.atmosphere?normal:0,.063f,haze);
    }

    void CreateSnow()
    {
        var shader = Resources.Load<Shader>("ComicSnowfall");
        if (!shader) return;
        var go = new GameObject("North ridge flakes");
        go.transform.SetParent(transform,false);
        snow = go.AddComponent<ParticleSystem>();
        snow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = snow.main;
        main.maxParticles = 4300;
        main.duration=10;
        main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
        main.startSize = new ParticleSystem.MinMaxCurve(.012f,.044f);
        main.startSpeed = 0;
        main.startLifetime = new ParticleSystem.MinMaxCurve(9f,11.5f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var shape = snow.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(28,3,28);
        var wind = snow.velocityOverLifetime;
        wind.enabled = true;
        wind.space = ParticleSystemSimulationSpace.World;
        wind.y = new ParticleSystem.MinMaxCurve(-4.6f,-3.65f);
        wind.x = wind.z = new ParticleSystem.MinMaxCurve(0,0);
        var size = snow.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
            new Keyframe(0,0),new Keyframe(.15f,1),new Keyframe(.9f,1),new Keyframe(1,0)));
        flakes = new Material(shader);
        flakes.mainTexture=snowflakeArt;
        var renderer=go.GetComponent<ParticleSystemRenderer>();
        renderer.minParticleSize=.0008f;
        renderer.maxParticleSize=.015f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = flakes;
    }

    public void UpdateMeteor(float delta)
    {
        if (NightBlend < .1f)
        {
            remaining = 0;
            nextMeteor = 1.5f;
            sky.SetVector("_MeteorHead",Vector4.zero);
            return;
        }
        if (remaining <= 0)
        {
            if (nextMeteor <= 0) nextMeteor = Range(Mathf.Max(1,shootingInterval.x),
                Mathf.Max(1,shootingInterval.x,shootingInterval.y));
            nextMeteor -= delta;
            if (nextMeteor > 0) return;
            angle = Range(0,6.283f);
            if (Camera.main && Application.isPlaying) {
                var view = Camera.main.transform.forward;
                angle = Mathf.Atan2(view.z,view.x)+Range(-.35f,.35f);
            }
            elevation = Range(.45f,1.15f);
            duration = remaining = Range(.55f,1.35f);
            speed = Range(.28f,.65f)*(random.Next(2)==0?1:-1);
            tail = Range(.055f,.16f);
        }
        remaining = Mathf.Max(0,remaining-delta);
        float t = 1-remaining/duration;
        float a = angle+speed*t, e = elevation-.27f*t;
        var radial = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        var head = radial*Mathf.Cos(e)+Vector3.up*Mathf.Sin(e);
        var axis = (Vector3.Cross(Vector3.up,radial)*speed*Mathf.Cos(e)
            +.27f*(Vector3.up*Mathf.Cos(e)-radial*Mathf.Sin(e))).normalized;
        sky.SetVector("_MeteorAxis",new Vector4(axis.x,axis.y,axis.z,tail));
        sky.SetVector("_MeteorHead",new Vector4(head.x,head.y,head.z,Mathf.Max(0,Mathf.Sin(t*Mathf.PI))));
    }

    void OnGUI()
    {
        if (!preview || frostAlpha<=0 || Time.timeScale<=0 || Event.current.type!=EventType.Repaint) return;
        if (!frost) frost = FrostMask();
        var old = GUI.color;
        GUI.color = new Color(.8f,.93f,1,frostAlpha*frostStrength);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),frost);
        DrawFreeze(frostAlpha);
        GUI.color = old;
    }

    GUIStyle freezeStyle;
    void DrawFreeze(float alpha)
    {
        var before=GUI.matrix;
        float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
        GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.78f,Screen.height*.16f,0),
            Quaternion.Euler(0,0,-9),Vector3.one*scale);
        var ink=new Color(.025f,.075f,.18f,alpha);
        var ice=new Color(.48f,.94f,1,alpha);
        void Stroke(Vector2 a,Vector2 b,float width,Color color)
        {
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(Vector2.SignedAngle(Vector2.right,b-a),a);
            GUI.color=color;
            GUI.DrawTexture(new Rect(a.x,a.y-width*.5f,(b-a).magnitude,width),Texture2D.whiteTexture);
            GUI.matrix=matrix;
        }
        Vector2 center=new(-151,0);
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<6;i++)
        {
            float angle=i*Mathf.PI/3;
            Vector2 ray=new(Mathf.Sin(angle),Mathf.Cos(angle));
            var color=pass==0?ink:ice;
            float w=pass==0?10:5;
            Stroke(center,center+ray*46,w,color);
            for(int side=-1;side<=1;side+=2)
                Stroke(center+ray*24,center+ray*36+Vector2.Perpendicular(ray)*side*13,w,color);
        }
        freezeStyle??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.BoldAndItalic,fontSize=54,alignment=TextAnchor.MiddleCenter};
        GUI.color=Color.white;
        freezeStyle.normal.textColor=ink;
        for(int i=0;i<8;i++)GUI.Label(new Rect(-116+4*Mathf.Cos(i*.785f),-45+4*Mathf.Sin(i*.785f),260,90),"FREEZE!",freezeStyle);
        freezeStyle.normal.textColor=ice;
        GUI.Label(new Rect(-116,-45,260,90),"FREEZE!",freezeStyle);
        GUI.matrix=before;
    }

    static Texture2D FrostMask()
    {
        const int n=256;
        var mask=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int y=0;y<n;y++)
        for(int x=0;x<n;x++)
        {
            float edge=Mathf.Min(Mathf.Min(x,n-1-x),Mathf.Min(y,n-1-y));
            float ice=Mathf.PerlinNoise(x*.065f,y*.065f);
            float veins=Mathf.Abs(Mathf.Sin(x*.43f+y*.29f+ice*7));
            float alpha=1-Mathf.SmoothStep(0,1,edge/(12+34*ice));
            mask.SetPixel(x,y,new Color(1,1,1,alpha*(.42f+.32f*ice+.26f*(1-veins))));
        }
        mask.Apply(false,true);
        return mask;
    }

    void ReleaseWeather()
    {
        if (snow) Destroy(snow.gameObject);
        if (flakes) Destroy(flakes);
        if (frost) Destroy(frost);
        chill = storm = frostAlpha = 0;
    }
}
