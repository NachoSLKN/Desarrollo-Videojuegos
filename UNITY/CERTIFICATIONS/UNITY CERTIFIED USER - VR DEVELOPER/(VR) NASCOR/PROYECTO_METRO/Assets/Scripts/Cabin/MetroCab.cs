using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using System.Linq;

public class MetroCab : MonoBehaviour {
    Camera eye;
    AudioSource message, motor, room;
    Transform phone, socket, lever, map;
    XRGrabInteractable grab;
    // Measured ends of the painted slot in SampleScene, relative to key 2.
    Vector3 leverBase, travel, handStart;
    Transform hand;
    float throttle;
    const float MaxSpeed=60f;
    Material grip, steel, stripe;
    public float SpeedKmh => speed;
    public float Throttle => throttle;

    Material Finish(Color color,float metallic){
        var finish=new Material(GameObject.Find("PANEL DE CONTROL").GetComponent<Renderer>().sharedMaterial);
        finish.mainTexture=null;
        finish.color=color;
        if(finish.HasProperty("_Metallic"))finish.SetFloat("_Metallic",metallic);
        if(finish.HasProperty("_Smoothness"))finish.SetFloat("_Smoothness",.42f);
        return finish;
    }
    void BuildLever(){
        var reference=GameObject.Find("PANEL DE CONTROL.001").GetComponent<Renderer>().bounds.center;
        leverBase=reference+new Vector3(-.5805f,.0357f,-.0682f);
        travel=new Vector3(0,.05596f,.14483f);
        lever=new GameObject("Palanca de tracción").transform;
        lever.SetPositionAndRotation(leverBase,Quaternion.LookRotation(travel,Vector3.up));
        grip=Finish(new Color(.1f,.13f,.16f),.08f);
        steel=Finish(new Color(.61f,.67f,.72f),.65f);
        stripe=Finish(new Color(1f,.55f,.08f),.1f);
        void Part(string title,Vector3 position,float radius,float length,bool horizontal,Material mat){
            var part=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name=title;
            part.transform.SetParent(lever,false);
            part.transform.localPosition=position;
            part.transform.localRotation=Quaternion.Euler(0,0,horizontal?90:0);
            part.transform.localScale=new Vector3(radius*2,length*.5f,radius*2);
            part.GetComponent<Renderer>().sharedMaterial=mat;
            var collider=part.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
        }
        Part("Base",Vector3.up*.005f,.017f,.011f,false,grip);
        Part("Eje",Vector3.up*.05f,.008f,.094f,false,steel);
        Part("Mando",Vector3.up*.096f,.019f,.098f,true,grip);
        foreach(int side in new[]{-1,1}){
            Part("Aro",new Vector3(.041f*side,.096f,0),.0195f,.005f,true,stripe);
            Part("Tapa",new Vector3(.049f*side,.096f,0),.0165f,.003f,true,steel);
        }
        var box=lever.gameObject.AddComponent<BoxCollider>();
        box.center=Vector3.up*.09f;
        box.size=new Vector3(.109f,.062f,.052f);
        keys[box]="Palanca";
        if(desktop)return;
        var control=lever.gameObject.AddComponent<XRSimpleInteractable>();
        control.selectEntered.AddListener(e=>{
            Press("Palanca");
            if(!pulling)return;
            hand=e.interactorObject.transform;
            handStart=hand.position-travel*throttle;
        });
        control.selectExited.AddListener(_=>{pulling=false;hand=null;});
    }
    void Drive(float dt){
        if(!desktop && pulling){
            if(!hand)pulling=false;
            else throttle=Mathf.Clamp01(Vector3.Dot(hand.position-handStart,travel)/travel.sqrMagnitude);
        }
        if(!pulling||braked)throttle=Mathf.MoveTowards(throttle,0,dt*4);
        lever.position=leverBase+travel*throttle;
        float target=pulling&&!braked?MaxSpeed*throttle:0;
        float rate=braked?24f:target>speed?12f:3f;
        speed=Mathf.MoveTowards(speed,target,dt*rate);
        motor.pitch=.75f+speed/MaxSpeed;
        if(speed>0){moved=true;stage=5;}
    }
    string code, digits="", hint="";
    bool desktop, held, pulling, braked=true, moved;
    float errorUntil, distance, span;
    int stage;
    CabKeypad keypad;
    public Color KeypadColor => keypad.ScreenColor;
    readonly string[] tasks={"Descuelga el teléfono","Introduce la clave","Arranca el motor","Libera el freno","Empuja la palanca para avanzar","Frena y apaga el motor","Servicio terminado"};
    readonly System.Collections.Generic.Dictionary<Collider,string> keys=new();
    public void Setup(Camera camera,GameObject receiver,GameObject dock,AudioClip clip,string password,bool pc,AudioSource engine,AudioSource ambience){
        room=ambience;
        motor=engine;
        motor.Stop();
        eye=camera;desktop=pc;code=password;
        message=gameObject.AddComponent<AudioSource>();message.clip=clip;
        var model=FindObjectsByType<Renderer>(FindObjectsSortMode.None).First(r=>r.name=="TELEFONO"&&r.gameObject.scene.name=="SampleScene");
        phone=receiver.transform;socket=dock.transform;
        phone.localScale=Vector3.one;
        var center=model.bounds.center;
        socket.SetPositionAndRotation(center,Quaternion.identity);
        phone.SetPositionAndRotation(center,Quaternion.identity);
        foreach(var duplicate in receiver.GetComponentsInChildren<Renderer>())duplicate.enabled=false;
        var mesh=model.transform;
        mesh.SetParent(phone,true);
        var rb=receiver.GetComponent<Rigidbody>();
        rb.useGravity=false;rb.isKinematic=true;
        var box=receiver.GetComponent<BoxCollider>();
        box.center=Vector3.zero;box.size=new Vector3(.06f,.14f,.16f);
        grab=receiver.GetComponent<XRGrabInteractable>();
        grab.enabled=!pc;
        grab.throwOnDetach=false;
        if(!pc){
            var zone=dock.GetComponent<SphereCollider>();
            if(!zone)zone=dock.AddComponent<SphereCollider>();
            zone.radius=.11f;
            zone.isTrigger=true;
            var holder=dock.GetComponent<XRSocketInteractor>();
            if(!holder)holder=dock.AddComponent<XRSocketInteractor>();
            holder.attachTransform=socket;
            holder.showInteractableHoverMeshes=true;
            holder.recycleDelayTime=.1f;
            holder.enabled=true;
            grab.selectExited.AddListener(_=>returnAt=Time.time+.45f);
            grab.selectEntered.AddListener(e=>{returnAt=0;if(!ReferenceEquals(e.interactorObject,holder))Listen();});
        }
        tone=dock.AddComponent<AudioSource>();
        tone.spatialBlend=.7f;
        tone.playOnAwake=false;
        var data=new float[4410];
        for(int i=0;i<data.Length;i++)
            data[i]=.18f*Mathf.Sin(2*Mathf.PI*650*i/44100)*Mathf.Sin(Mathf.PI*i/data.Length);
        tone.clip=AudioClip.Create("Aviso de consola",data.Length,1,44100,false);
        tone.clip.SetData(data,0);
        keys[box]="Teléfono";
        keypad=new CabKeypad();
        var labels=new[]{"","2","Arranque","Freno","Apagar","5","7","8","9","4","6","1","3","0"};
        int[] indices={0,1,3,4,5,12,17,15,16,14,13,11,10,18};
        for(int i=1;i<labels.Length;i++)Bind("PANEL DE CONTROL."+indices[i].ToString("000"),labels[i]);
        Bind("BOTON ENTER.019","Aceptar");
        Bind("PANEL DE CONTROL.006","Borrar");
        BuildLever();
        
        
        keypadReady=true;
        map=GameObject.Find("Metro")?.transform;
        if(map){
            var bounds=map.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            span=bounds.size.z;
            var next=Instantiate(map,map.parent);
            next.position+=Vector3.forward*span;
            var group=new GameObject("Recorrido").transform;
            map.SetParent(group,true);next.SetParent(group,true);map=group;
        }
    }
    void Bind(string id,string label){
        var go=GameObject.Find(id);
        if(!go)return;
        var col=go.GetComponent<BoxCollider>();
            if(!col)col=go.AddComponent<BoxCollider>();
        keys[col]=label; keypad.Label(col,label);
        if(!desktop){
            var interact=go.GetComponent<XRSimpleInteractable>();
            if(!interact)interact=go.AddComponent<XRSimpleInteractable>();
            interact.selectEntered.AddListener(_=>Press(label));
        }
    }
    AudioSource tone;
    float returnAt, speed, nextRing, subtitleUntil;
    bool answered, keypadReady;
    void Beep(float pitch){
        tone.pitch=pitch;
        tone.Play();
    }
    void OnDestroy(){
        Destroy(grip);Destroy(steel);Destroy(stripe);
        if(tone && tone.clip)Destroy(tone.clip);
    }
    void Listen(){
        answered=true;
        tone.Stop();
        if(message.clip){message.Stop();message.Play();}
        subtitleUntil=Time.time+(message.clip?message.clip.length:3)+2;
    }
    void Press(string label){
        if(label=="Teléfono"){
            held=!held;
            if(held)Listen();else phone.SetPositionAndRotation(socket.position,socket.rotation);
        }
        if(label=="Teléfono")return;
        if(stage==1){
            Beep(1);
            if(label=="Borrar"&&digits.Length>0)digits=digits.Substring(0,digits.Length-1);
            if(label.Length==1&&digits.Length<code.Length){errorUntil=0;keypad.Press(label);digits+=label;}
            if(label=="Aceptar"){
                if(digits==code){stage=2;errorUntil=0;Beep(1.55f);}
                else {errorUntil=Time.time+1.5f;Beep(.4f);}
                digits="";
            }
        }
                    // The same interlocks apply to controller selects and mouse clicks.
        if(label=="Arranque"&&stage==2){stage=3;motor.Play();Beep(1.3f);return;}
        if(label=="Freno"&&stage>=3&&stage<6){
            if(pulling){Beep(.4f);return;}
            braked=!braked;pulling=false;stage=moved?5:braked?3:4;Beep(.65f);return;
        }
        if(label=="Palanca"&&!braked&&stage>=4&&stage<6){pulling=true;return;}
        if(label=="Apagar"&&stage==5&&braked&&speed==0){
            stage=6;motor.Stop();Beep(1.8f);return;
        }
        if(stage==6&&label=="Aceptar"){ReturnToMenu();return;}
        if(stage!=1)Beep(.4f);
    }
    string Status(){
        if(answered&&Time.time<subtitleUntil&&stage==1)return "Clave recibida  "+code;
        if(stage==6)return "Servicio terminado · OK para volver";
        var task=stage!=5?tasks[stage]:pulling?"Tracción "+Mathf.RoundToInt(throttle*100)+" % · Suelta":!braked?"Aplica el freno":speed>0?"Espera a detenerte":"Apaga el motor";
        return stage<3?task:task+"   "+Mathf.RoundToInt(speed)+" km/h";
    }
    void Update(){
        if(!keypadReady||!eye||Time.timeScale==0)return;
        room.volume=Mathf.MoveTowards(room.volume,message.isPlaying ? .075f : .23f,Time.deltaTime);
        if(!answered&&Time.time>=nextRing){Beep(.8f);nextRing=Time.time+2;}
        if(answered&&stage==0&&!message.isPlaying)stage=1;
        if(returnAt>0&&Time.time>=returnAt&&!grab.isSelected){
            returnAt=0;
            phone.SetPositionAndRotation(socket.position,socket.rotation);
        }
        if(desktop){
            var k=Keyboard.current;var m=Mouse.current;
            if(k==null||m==null)return;
            if(pulling)throttle=Mathf.Clamp01(throttle+m.delta.ReadValue().y/250f);
            var delta=pulling?Vector2.zero:m.delta.ReadValue()*.09f;
            var ang=eye.transform.localEulerAngles;
            eye.transform.localRotation=Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0,ang.x)-delta.y,-70,80),ang.y+delta.x,0);
            if(held)phone.SetPositionAndRotation(eye.transform.TransformPoint(-.18f,-.1f,.32f),eye.transform.rotation);
            hint="";
            var hit=Physics.RaycastAll(eye.transform.position,eye.transform.forward,2f).Where(h=>keys.ContainsKey(h.collider)).OrderBy(h=>h.distance).FirstOrDefault();
            if(hit.collider&&keys.TryGetValue(hit.collider,out var key)){
                hint=key;
                if(m.leftButton.wasPressedThisFrame||k.eKey.wasPressedThisFrame)Press(key);
            }else if(held&&k.eKey.wasPressedThisFrame)Press("Teléfono");
            if(!m.leftButton.isPressed&&!k.eKey.isPressed)pulling=false;
            if(stage==6&&k.enterKey.wasPressedThisFrame){Cursor.lockState=CursorLockMode.None;SceneManager.LoadScene("SampleScene");}
        }
        Drive(Time.deltaTime);
        if(speed>0&&map&&span>0){
            distance=Mathf.Repeat(distance+Time.deltaTime*speed/3.6f,span);
            map.position=Vector3.back*distance;

        }
        keypad.Show(digits,Time.time<errorUntil,stage>=2);
        keypad.Objective.text=Status();
        
    }
    void ReturnToMenu(){
        Cursor.lockState=CursorLockMode.None;
        SceneManager.LoadScene("SampleScene");
    }
    void OnGUI(){
        if(!desktop)return;
        GUI.Box(new Rect(Screen.width/2-210,20,420,54),Status()+"  "+digits+"\n"+(Time.time<errorUntil?"Clave incorrecta":stage==6?"Intro - Menú":hint));
        GUI.Label(new Rect(Screen.width/2-4,Screen.height/2-10,20,20),"+");
    }
}





