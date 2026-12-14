using UnityEngine;

// One real-time envelope per scene. All physics and animations share the same clock.
[DefaultExecutionOrder(900)]
public sealed class ExplosionSlowMotion : MonoBehaviour
{
    const float Slow=.055f, Hold=.44f, Release=.56f, MaxHold=1.05f;
    static ExplosionSlowMotion current;
    float original,step,applied,age,until;
    bool running;

    public static void Trigger()
    {
        if(!Application.isPlaying||Time.timeScale<=0)return;
        if(!current)current=new GameObject("Explosion slow motion").AddComponent<ExplosionSlowMotion>();
        current.Pulse();
    }

    void Pulse()
    {
        if(!running)
        {
            original=Time.timeScale;
            step=Time.fixedDeltaTime;
            age=0;
            running=true;
        }
        // A chain reaction cannot continually reset the clock.
        if(age>=MaxHold)return;
        until=Mathf.Min(MaxHold,age+Hold);
        SetRate(Slow);
    }

    void SetRate(float ratio)
    {
        applied=original*ratio;
        Time.fixedDeltaTime=step*ratio;
        Time.timeScale=applied;
    }

    void LateUpdate()
    {
        if(!running||Time.timeScale<=0)return;
        if(!Mathf.Approximately(Time.timeScale,applied))
        {
            Time.fixedDeltaTime=step;
            running=false;
            return;
        }
        age+=Time.unscaledDeltaTime;
        if(age>=until+Release){Restore();return;}
        SetRate(Mathf.SmoothStep(Slow,1,Mathf.InverseLerp(until,until+Release,age)));
    }

    void Restore()
    {
        if(!running)return;
        if(Mathf.Approximately(Time.timeScale,applied))Time.timeScale=original;
        Time.fixedDeltaTime=step;
        running=false;
    }

    void OnEnable(){current=this;}
    void OnDisable()
    {
        Restore();
        if(current==this)current=null;
    }
}
