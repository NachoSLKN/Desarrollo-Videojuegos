using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

/// <summary>
/// Cámara orbital de tercera persona para CharacterTest.
/// Es independiente de la rotación del jugador: WASD lo mueve respecto a la cámara.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float lookHeight = 2.2f;

    [Header("Órbita")]
    [SerializeField, Min(1f)] private float distance = 7f;
    [SerializeField] private float initialPitch = 15f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 65f;
    [SerializeField, Min(0.01f)] private float mouseSensitivity = 0.12f;
    [SerializeField, Min(0f)] private float gamepadLookSpeed = 145f;

    [Header("Suavizado")]
    [SerializeField, Min(0.01f)] private float followSmoothTime = 0.10f;

    [Header("Zoom")]
    [SerializeField, Min(1f)] private float minDistance = 3f;
    [SerializeField, Min(1f)] private float maxDistance = 12f;
    [SerializeField, Min(0f)] private float zoomSensitivity = 0.01f;

    [Header("Cursor (escena de pruebas)")]
    [SerializeField] private bool lockCursor = true;

    [SerializeField] private LayerMask collisionLayers;
    [SerializeField, Min(.05f)] private float collisionRadius = .22f;


    private float shoulderView;
    private float yaw;
    public Vector2 DoorAngles
    {
        get => new Vector2(yaw, pitch);
        set
        {
            yaw = value.x;
            pitch = value.y;
            followVelocity = Vector3.zero;
            if (target && !AnnieDiner.Inside)
            {
                var orbit = Quaternion.Euler(pitch,yaw,0);
                transform.SetPositionAndRotation(ResolveOrbit(GetPivot(), orbit), orbit);
            }
        }
    }
    private float pitch;
    private Vector3 followVelocity;
    private bool initialized;

    RockwellPlayerRig bodyRig;
    CharacterOutfits explorer;
    float explorerShoulder, explorerZoom;
    Transform actor, head, leftEye, rightEye;
    Camera lens;
    float originalNear, originalFov;
    bool inside;
    CombatVisor visor;
    SiegeArmor siege;

    public void BindBody(RockwellPlayerRig rig,GameObject body)
    {
        bodyRig=rig;
        actor=body.transform;
        head=leftEye=rightEye=null;
        if(!visor)visor=gameObject.AddComponent<CombatVisor>();
        if(body.GetComponent<HogarthMovement>())explorer=body.GetComponent<CharacterOutfits>();
        lens=GetComponent<Camera>();
        foreach(var bone in body.GetComponentsInChildren<Transform>(true))
        {
            if(bone.name=="CC_Base_Head" || bone.name=="mixamorig:Head")head=bone;
            if(bone.name=="CC_Base_L_Eye" || !leftEye && bone.name=="LeftEyeBeamOrigin")leftEye=bone;
            if(bone.name=="CC_Base_R_Eye" || !rightEye && bone.name=="RightEyeBeamOrigin")rightEye=bone;
        }
    }

    void LeaveBody()
    {
        if(visor)visor.intensity=0;
        if(!inside)return;
        inside=false;
        lens.nearClipPlane=originalNear;
        lens.fieldOfView=originalFov;
        followVelocity=Vector3.zero;
        initialized=false;
    }

    bool BodyView()
    {
        if(!bodyRig || !bodyRig.BodyViewActive || !head || !actor.gameObject.activeInHierarchy)
        {
            LeaveBody();
            return false;
        }
        bool giant=actor.gameObject==bodyRig.Giant;
        if(giant && !siege)siege=actor.GetComponent<SiegeArmor>();
        float combat=giant && siege?siege.Visor:0;
        visor.intensity=combat;
        if(!inside)
        {
            inside=true;
            originalNear=lens.nearClipPlane;
            originalFov=lens.fieldOfView;
            lens.nearClipPlane=giant?.16f:.035f;
            lens.fieldOfView=81;
            yaw=actor.eulerAngles.y;
            pitch=0;
        }
        pitch=Mathf.Clamp(pitch,-65f,52f);
        float facing=actor.eulerAngles.y;
        yaw=facing+Mathf.Clamp(Mathf.DeltaAngle(facing,yaw),-85f,85f);
        Quaternion heading=Quaternion.Euler(0,yaw,0);
        Vector3 eyes=giant && leftEye && rightEye?(leftEye.position+rightEye.position)*.5f:head.position+Vector3.up*.123f;
        if(giant && actor.TryGetComponent<BookGiantSkin>(out var book) && book.Wearing)eyes=book.Eyes;
        else if(combat>0)eyes=Vector3.Lerp(eyes,siege.EyeCenter,combat);
        lens.fieldOfView=Mathf.MoveTowards(lens.fieldOfView,GameControls.SteadyAim?54:81,Time.deltaTime*130);
        Vector3 front=heading*Vector3.forward;
        float lean=Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,82,pitch));
        Vector3 pos=eyes+actor.forward*(giant?.85f+.55f*combat:.14f)+front*(giant?.45f+1.45f*lean:.06f+.025f*lean);
        transform.SetPositionAndRotation(pos,Quaternion.Euler(pitch,yaw,0));
        return true;
    }

    private void Start()
    {
        if (target != null)
        {
            InitializeOrbit();
        }

        if (lockCursor) CaptureCursor();
        else ReleaseCursor();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !lockCursor || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame && !FindFirstObjectByType<ChapterPresentation>())
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!GameControls.PartnerPointer && Mouse.current != null &&
                 Mouse.current.leftButton.wasPressedThisFrame &&
                 Cursor.lockState != CursorLockMode.Locked)
        {
            CaptureCursor();
        }
    }

    public void FaceDirection(Vector3 direction)
    {
        float heading = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        yaw = Mathf.MoveTowardsAngle(yaw, heading, 300f * Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f || target == null)
        {
            return;
        }

        if (!initialized)
        {
            InitializeOrbit();
        }

        // El movimiento del ratón se mide en píxeles por frame: no multiplicar por deltaTime.
        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool canReadMouse = lockCursor
            ? Cursor.lockState == CursorLockMode.Locked
            : !pointerOverUI;
        if (Mouse.current != null && canReadMouse)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            yaw += mouseDelta.x * mouseSensitivity;
            pitch -= mouseDelta.y * mouseSensitivity;

            float scroll = Mouse.current.scroll.ReadValue().y;
            distance -= scroll * zoomSensitivity;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.rightStick.ReadValue();
            if (stick.sqrMagnitude > 0.01f)
            {
                yaw += stick.x * gamepadLookSpeed * Time.deltaTime;
                pitch -= stick.y * gamepadLookSpeed * Time.deltaTime;
            }
        }

        if(BodyView())return;
        bool aimExplorer=GameControls.SteadyAim && bodyRig && bodyRig.IsHogarth;
        explorerZoom=Mathf.MoveTowards(explorerZoom,aimExplorer?1:0,Time.deltaTime*6);
        explorerShoulder=Mathf.MoveTowards(explorerShoulder,aimExplorer?(explorer && explorer.AimLeft?-1:1):0,Time.deltaTime*8);
        if (AnnieDiner.Inside && actor && bodyRig && bodyRig.IsHogarth)
        {
            pitch = Mathf.Clamp(pitch, -22f, 38f);
            var view = Quaternion.Euler(pitch, yaw, 0);
            var focus = actor.position + Vector3.up * .39f + view*Vector3.right*(.42f*explorerShoulder);
            var back = view * Vector3.back;
            float range = Mathf.Lerp(2.45f,1.56f,explorerZoom);
            if (Physics.SphereCast(focus,.22f,back,out var wall,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                range = Mathf.Max(.06f, wall.distance - .03f);
            var position = focus + back * range;
            if (AnnieDiner.Inside)
            {
                var center = AnnieDiner.RoomCenter;
                float width=AnnieDiner.AtHome?4.15f:3.66f;
                position.x = Mathf.Clamp(position.x,center.x-width,center.x+width);
                float roof=AnnieDiner.AtHome?6.08f:3.22f;
                position.y = Mathf.Clamp(position.y,center.y+.32f,center.y+roof);
                position.z = Mathf.Clamp(position.z,center.z-5.64f,center.z+5.64f);
            }
            transform.SetPositionAndRotation(position, view);
            return;
        }
        pitch = Mathf.Clamp(pitch, Mathf.Min(minPitch, maxPitch), Mathf.Max(minPitch, maxPitch));
        distance = Mathf.Clamp(distance, Mathf.Min(minDistance, maxDistance), Mathf.Max(minDistance, maxDistance));

        Vector3 pivot = GetPivot();
        Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
        // The entire forearm projects behind the shoulder in the centred rear view.
        // Shift the orbit pivot while keeping mouse rotation and collision testing.
        bool aiming=GameControls.SteadyAim && bodyRig && !bodyRig.IsHogarth;
        shoulderView=Mathf.MoveTowards(shoulderView,aiming?1f:0f,Time.deltaTime*5.5f);
        if(shoulderView>0)
        {
            float height=GiantAppearance.Shared.height;
            float blend=Mathf.SmoothStep(0,1,shoulderView);
            var offset=orbitRotation*new Vector3(.42f,.19f,0)*Mathf.Min(height,distance*.53f);
            if(collisionLayers.value!=0 && Physics.SphereCast(pivot,collisionRadius,offset.normalized,
                out var obstruction,offset.magnitude,collisionLayers,QueryTriggerInteraction.Ignore))
                offset=offset.normalized*Mathf.Max(0,obstruction.distance-.15f);
            pivot+=offset*blend;
        }
        if(explorerZoom>0 && actor)
        {
            var focus=actor.position+Vector3.up*.43f;
            var shift=orbitRotation*Vector3.right*(.48f*explorerShoulder);
            if(Physics.SphereCast(focus,.16f,shift.normalized,out var edge,shift.magnitude,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                shift=shift.normalized*Mathf.Max(0,edge.distance-.02f);
            pivot=Vector3.Lerp(pivot,focus,explorerZoom)+shift;
        }
        Vector3 desiredPosition = ResolveOrbit(pivot, orbitRotation);
        if(explorerZoom>0)
            desiredPosition=pivot+Vector3.ClampMagnitude(desiredPosition-pivot,Mathf.Lerp(distance,1.85f,explorerZoom));

        var smoothed=Vector3.SmoothDamp(transform.position,desiredPosition,ref followVelocity,followSmoothTime);
        var safe=ClampView(pivot,smoothed);
        if((safe-smoothed).sqrMagnitude>.000001f)followVelocity=Vector3.zero;
        transform.position=safe;

        Vector3 lookDirection = pivot - transform.position;
        if (lookDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        }
    }

    private Vector3 ResolveOrbit(Vector3 pivot, Quaternion rotation)
    {
        Vector3 direction = rotation * Vector3.back;
        return ClampView(pivot,pivot+direction*distance);
    }

    Vector3 ClampView(Vector3 pivot,Vector3 desired)
    {
        Vector3 delta=desired-pivot;
        float range=delta.magnitude;
        if(range<.001f || collisionLayers.value==0)return desired;
        Vector3 dir=delta/range;
        float radius=collisionRadius;
        if(lens){
            float half=lens.nearClipPlane*Mathf.Tan(lens.fieldOfView*Mathf.Deg2Rad*.5f);
            radius=Mathf.Max(radius,half*Mathf.Sqrt(1+lens.aspect*lens.aspect)+.025f);
        }
        // A ray also catches walls already touching the sphere at its starting point.
        float limit=range;
        if(Physics.SphereCast(pivot,radius,dir,out var hit,range,collisionLayers,QueryTriggerInteraction.Ignore))
            limit=Mathf.Min(limit,hit.distance-.06f);
        if(Physics.Raycast(pivot,dir,out var wall,range+radius,collisionLayers,QueryTriggerInteraction.Ignore))
            limit=Mathf.Min(limit,wall.distance-radius-.025f);
        return pivot+dir*Mathf.Clamp(limit,.015f,range);
    }

    private Vector3 GetPivot()
    {
        return target.position + Vector3.up * lookHeight;
    }

    private void InitializeOrbit()
    {
        yaw = target.eulerAngles.y;
        pitch = initialPitch;
        distance = Mathf.Clamp(distance, Mathf.Min(minDistance, maxDistance), Mathf.Max(minDistance, maxDistance));

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = GetPivot();
        transform.position = ResolveOrbit(pivot, rotation);
        transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
        followVelocity = Vector3.zero;
        initialized = true;
    }

    public void SetGiantHeight(float meters)
    {
        float factor=meters/3.2f;
        minDistance*=factor;
        maxDistance*=factor;
        distance*=factor*.74f;
        zoomSensitivity*=factor;
        initialized=false;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;

        shoulderView=0;
        followVelocity = Vector3.zero;

        if (target == null)
        {
            return;
        }

        if (!initialized)
        {
            InitializeOrbit();
            return;
        }

        // Conservar el ángulo al cambiar de personaje, pero saltar a su nueva posición.
        Vector3 pivot = GetPivot();
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = ResolveOrbit(pivot, rotation);
        transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
    }

    private void CaptureCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDisable()
    {
        LeaveBody();
        ReleaseCursor();
    }
}
