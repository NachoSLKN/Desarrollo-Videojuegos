using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;
using PixeLadder.EasyTransition.Effects;

[DefaultExecutionOrder(-100)]
public class PuertaTransicionVR : MonoBehaviour
{
    [SerializeField] AudioClip instrucciones;
    [SerializeField] string clave="4726";
    [SerializeField] Animator puerta;
    [SerializeField] GameObject fondo;
    Camera cam;
    AudioSource door,motor,room;
    Transform rig;
    CharacterController pc;
    bool entering,started,desktop,paused;
    float pitch;
    CapsuleCollider access;

    void Start()
    {
        if(name!="Circle"){enabled=false;return;}
        access=GetComponent<CapsuleCollider>();
        access.isTrigger=true;
        access.radius=.5f;
        access.height=2;
        access.center=Vector3.back*.9f;
        motor=MetroSound.Ambience(gameObject,out room);door=MetroSound.Door(gameObject);
        var origins=FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        var selected=System.Array.Find(origins,o=>o.gameObject.activeInHierarchy);
        if(!selected) selected=System.Array.Find(origins,o=>o.name.Contains("Editado por Nacho"));
        if(!selected)return;
        rig=selected.transform;
        if(!rig){enabled=false;return;}
        if(!puerta)puerta=GameObject.Find("Pivote_Puerta_Conductor")?.GetComponent<Animator>();
        if(puerta)puerta.ResetTrigger("Abrir");
        if(!fondo)fondo=System.Array.Find(FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None),t=>t.name.StartsWith("Panel_01_"))?.gameObject;
        if(!instrucciones)instrucciones=Resources.Load<AudioClip>("Audio/Voces/Instrucciones");
        cam=rig.GetComponentInChildren<Camera>(true);
        menu=FindFirstObjectByType<MenuInicialVR>();
        feedback=rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Feedback.SimpleHapticFeedback>(true);
        var sim=FindFirstObjectByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>(FindObjectsInactive.Include);
        simulator=sim ? sim.gameObject : simulatorPrefab ? Instantiate(simulatorPrefab) : null;
        bool native=UnityEngine.XR.XRSettings.isDeviceActive;
        if(simulator)simulator.SetActive(!native);
        if(native||simulator){
            Debug.Log(native ? "Metro input: headset" : "Metro input: XR Interaction Simulator");
            foreach(var other in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if(other!=cam&&other.CompareTag("MainCamera"))other.gameObject.SetActive(false);
            rig.gameObject.SetActive(true);
            SetInput(native);
        }else DesktopStart();
        StartCoroutine(RevealStation());
    }
    void DesktopStart(){
        desktop=true;
        var origins=FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        simulatedBody=null;
        foreach(var origin in origins)origin.gameObject.SetActive(false);
        foreach(var sim in FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>(FindObjectsSortMode.None))
            sim.gameObject.SetActive(false);
        var body=new GameObject("PC Player");
        body.transform.position=new Vector3(-3.1f,.15f,31);
        pc=body.AddComponent<CharacterController>();
        pc.skinWidth=.025f;pc.radius=.24f;pc.height=1.75f;pc.center=Vector3.up*.89f;
        cam=Camera.main?Camera.main:Instantiate(cam,body.transform);
        cam.transform.SetParent(body.transform,false);
        foreach(var b in cam.GetComponents<MonoBehaviour>())
            if(b.GetType().Name.Contains("TrackedPose"))b.enabled=false;
        cam.transform.localPosition=Vector3.up*1.6f;
        cam.transform.localRotation=Quaternion.identity;
        cam.gameObject.SetActive(true);
        cam.enabled=true;
        var listener=cam.GetComponent<AudioListener>();
        if(!listener)listener=cam.gameObject.AddComponent<AudioListener>();
        listener.enabled=true;
    }
    [SerializeField] GameObject simulatorPrefab;
    GameObject simulator, modePanel;
    bool headset, changing, previousY;
    float noticeEnd;
    string notice="";
    UnityEngine.XR.Interaction.Toolkit.Feedback.SimpleHapticFeedback[] feedback;

    void SetInput(bool native){
        headset=native;
        simulatedBody=!native && simulator ? rig.GetComponent<CharacterController>() : null;
        foreach(var h in feedback)if(h)h.enabled=native;
        if(modePanel)modePanel.SetActive(false);
    }

    public void CambiarControl(bool useHeadset){
        if(changing || desktop || opening || !simulator || headset==useHeadset)return;
        if(entering&&!GetComponent<MetroCab>())return;
        changing=true;
        if(modePanel)modePanel.SetActive(false);
        StartCoroutine(GestorXRModosEditor.Cambiar(useHeadset,simulator,(native,status)=>{
            SetInput(native);
            notice=status;
            noticeEnd=Time.unscaledTime+6;
            changing=false;
        }));
    }

    void ShowSwitch(){
        if(!modePanel){
            modePanel=new GameObject("Gestor XR",typeof(RectTransform),typeof(Canvas),typeof(Image));
            modePanel.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            modePanel.GetComponent<Image>().color=new Color(.01f,.14f,.22f,.97f);
            var rect=(RectTransform)modePanel.transform;
            rect.sizeDelta=new Vector2(360,64);
            rect.localScale=Vector3.one*.001f;
            var text=new GameObject("Modo",typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(rect,false);
            text.rectTransform.sizeDelta=rect.sizeDelta;
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize=22;text.alignment=TextAnchor.MiddleCenter;
            var box=modePanel.AddComponent<BoxCollider>();
            box.size=new Vector3(360,64,15);
            modePanel.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>()
                .selectEntered.AddListener(_=>CambiarControl(!headset));
            modePanel.SetActive(false);
        }
        modePanel.transform.SetPositionAndRotation(cam.transform.TransformPoint(0,0,.8f),cam.transform.rotation);
        modePanel.GetComponentInChildren<Text>(true).text=headset?"Cambiar a simulador":"Conectar gafas VR";
        modePanel.SetActive(!modePanel.activeSelf);
    }
    void ModeControls(){
        if(!simulator||desktop||changing)return;
        var left=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.LeftHand);
        left.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton,out bool y);
        if(y&&!previousY)ShowSwitch();
        previousY=y;
        if(Keyboard.current!=null&&Keyboard.current.f2Key.wasPressedThisFrame)CambiarControl(!headset);
    }

    void ModeButtons(){
        if(!simulator||desktop||opening)return;
        GUI.enabled=!changing;
        var old=GUI.backgroundColor;
        GUI.backgroundColor=headset?old:Color.cyan;
        if(GUI.Button(new Rect(16,16,130,38),"Simulador"))CambiarControl(false);
        GUI.backgroundColor=headset?Color.cyan:old;
        if(GUI.Button(new Rect(150,16,130,38),"Gafas VR"))CambiarControl(true);
        GUI.backgroundColor=old;
        if(!started&&!headset&&GUI.Button(new Rect(284,16,105,38),"Jugar PC")){
            DesktopStart();
            if(menu)menu.ComenzarExperiencia();
            Begin();
        }
        GUI.enabled=true;
        if(changing||Time.unscaledTime<noticeEnd)
            GUI.Box(new Rect(16,58,450,34),changing?"Cambiando control...":notice);
        else GUI.Label(new Rect(16,57,425,28),"F2  Cambiar control    ·    Y  Menú XR");
    }
    void OnGUI(){
        ModeButtons();
        if(!opening&&enabled&&desktop&&!started && GUI.Button(new Rect(Screen.width/2-110,Screen.height-90,220,48),"JUGAR  -  PC")){
            foreach(var p in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if(fondo && fondo.transform.IsChildOf(p.transform)) p.gameObject.SetActive(false);
            if(fondo)fondo.SetActive(false);
            Begin();
        }
        if(started && desktop && !entering && !paused)GUI.Box(new Rect(Screen.width/2-210,20,420,42),"Acércate a la puerta del conductor");
        if(paused)GUI.Box(new Rect(Screen.width/2-110,40,220,40),"ESC - Continuar");
    }
    void Begin(){
        started=true;
        if(desktop)Cursor.lockState=CursorLockMode.Locked;
    }
    void Update(){
        if(opening)return;
        ModeControls();
        if(changing)return;
        if(!started && !desktop && (menu ? menu.Started : !fondo||!fondo.activeInHierarchy))Begin();
        if(started && !entering && simulatedBody && simulatedBody.enabled && Keyboard.current!=null){
            var keyboard=Keyboard.current;
            var input=new Vector2(keyboard.dKey.ReadValue()-keyboard.aKey.ReadValue(),keyboard.wKey.ReadValue()-keyboard.sKey.ReadValue());
            var forward=Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
            var movement=Vector3.ClampMagnitude(forward*input.y+Vector3.Cross(Vector3.up,forward)*input.x,1);
            if(movement.sqrMagnitude>0){
                var pos=rig.position+movement*(2.2f*Time.deltaTime);
                pos.x=Mathf.Clamp(pos.x,-6,-2.14f);
                pos.z=Mathf.Clamp(pos.z,-10,40);
                simulatedBody.Move(pos-rig.position);
            }
        }
        if(!started)return;
        if(desktop){
            var k=Keyboard.current;
            if(k==null||Mouse.current==null)return;
            if(k.escapeKey.wasPressedThisFrame){
                paused=!paused;
                Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked;
                Time.timeScale=paused?0:1;
            }
            if(paused||entering)return;
            var delta=Mouse.current.delta.ReadValue()*.1f;
            pc.transform.Rotate(0,delta.x,0);
            pitch=Mathf.Clamp(pitch-delta.y,-75,75);
            cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
            var v=new Vector3(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
            var forward=Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized;
            var right=Vector3.Cross(Vector3.up,forward);
            var move=Vector3.ClampMagnitude(forward*v.z+right*v.x,1f);
            var target=pc.transform.position+move*(Time.deltaTime*2.7f);
            target.x=Mathf.Clamp(target.x,-6,-2.14f);
            target.z=Mathf.Clamp(target.z,-10,40);
            pc.Move(target-pc.transform.position);
        }
    }

    void OnTriggerEnter(Collider other) => TryEnter(other);
    void OnTriggerStay(Collider other) => TryEnter(other);

    void TryEnter(Collider other){
        if(changing || !enabled || !started || paused || entering || !puerta || !access)return;
        if(desktop ? other!=pc : !other.transform.IsChildOf(rig))return;
        if(!desktop && !(other is CharacterController))return;
        StartCoroutine(Enter());
    }

    bool opening;
    public bool Started => started;
    CharacterController simulatedBody;
    MenuInicialVR menu;

    (GameObject,FadeEffect,Image,Material) CreateFade(){
        var canvas=new GameObject("Fade",typeof(Canvas));
        var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=cam;c.planeDistance=cam.nearClipPlane+.05f;c.sortingOrder=32000;
        var effect=ScriptableObject.CreateInstance<FadeEffect>();
        effect.Duration=1.25f;
        var im=new GameObject("Black",typeof(Image)).GetComponent<Image>();
        im.transform.SetParent(c.transform,false);im.color=Color.black;im.rectTransform.anchorMin=Vector2.zero;im.rectTransform.anchorMax=Vector2.one;im.rectTransform.sizeDelta=Vector2.zero;
        var mat=new Material(Resources.Load<Shader>("Transitions/MetroFade"));
        im.material=mat;
        im.raycastTarget=false;
        return (canvas,effect,im,mat);
    }
    IEnumerator RevealStation(){
        opening=true;
        var (canvas,effect,im,mat)=CreateFade();
        mat.SetFloat("_Cutoff",1);
        yield return null;
        yield return effect.AnimateIn(im);
        Destroy(canvas);
        Destroy(mat);
        Destroy(effect);
        opening=false;
    }

    IEnumerator Enter(){
        entering=true;
        door.Play();puerta.SetTrigger("Abrir");
        yield return null;
        float deadline=Time.time+2.5f;
        while(Time.time<deadline){
            var state=puerta.GetCurrentAnimatorStateInfo(0);
            if(state.IsName("Conductor_Abrir")&&state.normalizedTime>=1)break;
            yield return null;
        }
        var (canvas,effect,im,mat)=CreateFade();
        yield return effect.AnimateOut(im);
        yield return SceneManager.LoadSceneAsync("Train_2",LoadSceneMode.Additive);
        var scene=SceneManager.GetSceneByName("Train_2");
        SceneManager.SetActiveScene(scene);
        var phone=GameObject.Find("TELEFONO_Pivote");
        var socket=GameObject.Find("Socket_Telefono");
        phone.transform.SetParent(null,true);
        foreach(var root in scene.GetRootGameObjects())if(root!=phone&&root!=socket)root.SetActive(false);
        foreach(var gate in FindObjectsByType<MetroBoarding>(FindObjectsSortMode.None))gate.Park();
        if(desktop)pc.enabled=false;
        var origin=desktop?pc.transform:rig;
        origin.rotation=Quaternion.identity;
        origin.position=new Vector3(-.44f,.07f,37.88f);
        if(desktop)cam.transform.localRotation=Quaternion.Euler(43,0,0);
        puerta.Play("Conductor_Abrir",0,1);puerta.Update(0);
        yield return effect.AnimateIn(im);
        Destroy(canvas);
        Destroy(mat);
        Destroy(effect);
        puerta.ResetTrigger("Abrir");
        door.Play();puerta.SetTrigger("Cerrar");
        yield return new WaitForSeconds(1.55f);
        gameObject.AddComponent<MetroCab>().Setup(cam,phone,socket,instrucciones,clave,desktop,motor,room);
    }
}





