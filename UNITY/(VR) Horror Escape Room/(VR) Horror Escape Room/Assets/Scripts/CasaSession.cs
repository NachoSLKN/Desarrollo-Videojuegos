using System;
using System.Collections;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
public sealed class CasaSession : MonoBehaviour
{
    [Serializable]
    public sealed class Options
    {
        public float master = 1, music = .8f, effects = 1, desktopSpeed = 14, vrSpeed = 8.5f;
        public float sensitivity = .13f, sprintMultiplier = 1.5f, sprintSeconds = 4, recovery = 4;
        public float brightness = 1, sprintEffect = .65f, vrScale = 1, turnSpeed = 60;
        public bool compass = true, vrCompass, smoothTurn, vrWalk = true, teleport = true;
        public bool comfort, handModels = true, fullscreen = true, shadows = true;
        public int width, height, quality = -1, aa = -1;
        public bool vr = true, modeSelected;
    }

    [Serializable]
    private sealed class Checkpoint
    {
        public int version;
        public bool inside, chestRoom;
        public int objectives, windows;
    }

    public const string OptionsKey = "CasaVR.Options.v1";
    public const string CheckpointKey = "CasaVR.Checkpoint.v1";
    [SerializeField] private XROrigin rig;
    [SerializeField, Range(1.65f, 2.1f)] private float desktopEyeHeight = 1.75f;
    [SerializeField] private CasaEscapeFlow flow;
    [SerializeField] private CasaDesktopController desktop;
    [SerializeField] private ListaObjetivosCasa objectives;
    [SerializeField] private CasaMenu menu;
    [SerializeField] private Transform puzzleControls;
    [SerializeField] private Baul chest;
    [SerializeField] private PuertaDeslizanteZona chestRoomDoor;
    [SerializeField] private BotonPuertaDB interiorDoor;
    [SerializeField] private Ventana[] windows;
    [SerializeField] private GameObject[] xrControllers, handVisuals, controllerVisuals;
    [SerializeField] private Transform musicRoot;
    [SerializeField] private InputSystemUIInputModule desktopUi;
    [SerializeField] private XRUIInputModule xrUi;
    private TrackedPoseDriver tracking;
    private InputActionManager xrActions;
    private LocomotionMediator xrMediator;
    private XRBodyTransformer xrBodyTransformer;
    private CharacterController body;
    private float xrCapsuleHeight;
    private Vector3 xrCapsuleCenter, xrCameraPosition;
    private Quaternion xrCameraRotation;
    private StereoTargetEyeMask xrStereoTarget;
    private ContinuousMoveProvider xrMove;
    private ContinuousTurnProvider xrTurn;
    private AudioSource[] sources;
    private float[] sourceVolumes;
    private Color ambient;
    private float cameraHeight, fieldOfView;
    private XRInteractionSimulator simulator;
    private bool simulatorWalking;

    private sealed class SimulatorInput<T> : IXRInputValueReader<T> where T : struct
    {
        private readonly Func<T> read;
        public SimulatorInput(Func<T> read) => this.read = read;
        public T ReadValue() => read();
        public bool TryReadValue(out T value)
        {
            value = read();
            return !System.Collections.Generic.EqualityComparer<T>.Default.Equals(value, default);
        }
    }

    private static T ReadOriginal<T>(XRInputValueReader<T> reader) where T : struct
    {
        var bypass = reader.bypass;
        reader.bypass = null;
        try { return reader.ReadValue(); }
        finally { reader.bypass = bypass; }
    }
    private InputAction pauseAction;
    private CasaEscapeFlow.Phase previousPhase;
    private bool restoring, switching, loadRequested;
    private static bool freshLoad;

    public Options Settings { get; private set; }
    public bool IsVr { get; private set; } = true;
    public bool XrReady { get; private set; }
    public bool CanStart => !switching && (!IsVr || XrReady);
    public bool Paused { get; private set; } = true;
    public string ModeMessage { get; private set; }
    public Camera View => rig.Camera;
    public CasaDesktopController Desktop => desktop;
    public CasaEscapeFlow.Phase Phase => flow.CurrentPhase;
    public bool CanContinue => ReadCheckpoint() != null;
    public bool HasHardware => XRSettings.isDeviceActive;
    public bool IsMoving { get; private set; }
    public float VrComfortStrength => IsVr && Settings.comfort && IsMoving && !Paused ? .48f : 0f;
    private Vector3 previousPosition;

    private void Awake()
    {
        tracking = rig.Camera.GetComponent<TrackedPoseDriver>();
        xrActions = rig.GetComponent<InputActionManager>();
        xrMediator = rig.GetComponentInChildren<LocomotionMediator>(true);
        xrBodyTransformer = rig.GetComponentInChildren<XRBodyTransformer>(true);
        body = rig.GetComponent<CharacterController>();
        xrCapsuleHeight = body.height;
        xrCapsuleCenter = body.center;
        xrCameraPosition = View.transform.localPosition;
        xrCameraRotation = View.transform.localRotation;
        xrStereoTarget = View.stereoTargetEye;
        xrMove = rig.GetComponentInChildren<ContinuousMoveProvider>(true);
        xrTurn = rig.GetComponentInChildren<ContinuousTurnProvider>(true);
        sources = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        sourceVolumes = sources.Select(source => source.volume).ToArray();
        ambient = RenderSettings.ambientLight;
        cameraHeight = rig.CameraYOffset;
        fieldOfView = View.fieldOfView;
        Settings = LoadOptions(desktop.DefaultWalkSpeed, xrMove ? xrMove.moveSpeed : 8.5f);
        objectives.ProgressChanged += StoreCheckpoint;
        if (chestRoomDoor) chestRoomDoor.PlayerEntered += StoreCheckpoint;
        foreach (var window in windows) window.Opened += StoreCheckpoint;
    }

    private IEnumerator Start()
    {
        pauseAction = new InputAction("Pausa", InputActionType.Button, "<Keyboard>/escape");
        pauseAction.AddBinding("<XRController>{LeftHand}/menuButton");
        pauseAction.AddBinding("<XRController>{RightHand}/secondaryButton");
        pauseAction.Enable();
        simulator = FindAnyObjectByType<XRInteractionSimulator>();
        yield return SwitchMode(Settings.vr);
        menu.Initialize(this);
        if (freshLoad)
        {
            freshLoad = false;
            Begin(null);
        }
    }

    private void OnDestroy()
    {
        objectives.ProgressChanged -= StoreCheckpoint;
        if (chestRoomDoor) chestRoomDoor.PlayerEntered -= StoreCheckpoint;
        foreach (var window in windows) if (window) window.Opened -= StoreCheckpoint;
        pauseAction?.Dispose();
    }

    private void Update()
    {
        if (pauseAction == null) return;
        if (pauseAction.WasPressedThisFrame() && !desktop.Rebinding &&
            Phase != CasaEscapeFlow.Phase.WaitingToStart)
            SetPaused(!Paused);

        if (Phase != previousPhase)
        {
            previousPhase = Phase;
            SetInputs();
            if (Phase == CasaEscapeFlow.Phase.Finished)
            {
                PlayerPrefs.DeleteKey(CheckpointKey);
                PlayerPrefs.Save();
            }
            else StoreCheckpoint();
        }

        var position = rig.transform.position;
        IsMoving = Vector3.ProjectOnPlane(position - previousPosition, Vector3.up).sqrMagnitude > .0003f;
        previousPosition = position;
        if (!IsVr)
            View.fieldOfView = Mathf.Lerp(View.fieldOfView,
                fieldOfView + (desktop.Sprinting ? Settings.sprintEffect * 8f : 0), 9 * Time.deltaTime);
    }

    private static Options LoadOptions(float desktopSpeed, float vrSpeed)
    {
        var result = new Options { desktopSpeed = desktopSpeed, vrSpeed = vrSpeed };
        if (PlayerPrefs.HasKey(OptionsKey))
        {
            try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(OptionsKey), result); }
            catch (ArgumentException) { }
        }

        if (!result.modeSelected) result.vr = true;
        result.desktopSpeed = Mathf.Clamp(result.desktopSpeed, 5, 28);
        result.vrSpeed = Mathf.Clamp(result.vrSpeed, 2, 14);
        result.sprintSeconds = Mathf.Clamp(result.sprintSeconds, 1, 12);
        result.recovery = Mathf.Clamp(result.recovery, 1, 16);
        return result;
    }

    public void SaveOptions(bool display = false)
    {
        PlayerPrefs.SetString(OptionsKey, JsonUtility.ToJson(Settings));
        PlayerPrefs.Save();
        ApplySettings(display);
    }

    private void ApplySettings(bool display)
    {
        AudioListener.volume = Settings.master;
        for (int i = 0; i < sources.Length; i++)
            if (sources[i]) sources[i].volume = sourceVolumes[i] *
                (musicRoot && sources[i].transform.IsChildOf(musicRoot) ? Settings.music : Settings.effects);
        desktop.WalkSpeed = Settings.desktopSpeed;
        desktop.LookSensitivity = Settings.sensitivity;
        desktop.SprintMultiplier = Settings.sprintMultiplier;
        desktop.SprintDuration = Settings.sprintSeconds;
        desktop.RecoverySeconds = Settings.recovery;
        if (xrMove) xrMove.moveSpeed = simulatorWalking ? Mathf.Max(Settings.desktopSpeed, Settings.vrSpeed) : Settings.vrSpeed;
        if (xrTurn) xrTurn.turnSpeed = Settings.turnSpeed;
        if (rig.GetComponentInChildren<SnapTurnProvider>(true) is { } snap)
            snap.turnAmount = Mathf.Clamp(Settings.turnSpeed * .5f, 15, 60);
        RenderSettings.ambientLight = ambient * Settings.brightness;
        if (Settings.quality >= 0 && Settings.quality != QualitySettings.GetQualityLevel())
            QualitySettings.SetQualityLevel(Mathf.Min(Settings.quality, QualitySettings.names.Length - 1), true);
        QualitySettings.shadows = Settings.shadows ? ShadowQuality.All : ShadowQuality.Disable;
        if (Settings.aa >= 0) QualitySettings.antiAliasing = Settings.aa;
        if (HasHardware && IsVr) XRSettings.eyeTextureResolutionScale = Settings.vrScale;
        if (display && !IsVr && Settings.width > 0 && Settings.height > 0)
            Screen.SetResolution(Settings.width, Settings.height,
                Settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        SetVisuals();
        SetInputs();
    }

    private void SetVisuals()
    {
        foreach (var visual in handVisuals) if (visual) visual.SetActive(Settings.handModels);
        foreach (var visual in controllerVisuals) if (visual) visual.SetActive(!Settings.handModels);
    }

    private void SetInputs()
    {
        flow.SetControls(IsVr, Paused || (IsVr && !XrReady), Settings.smoothTurn, Settings.vrWalk, Settings.teleport);
        desktop.CanMove = !IsVr && flow.CanMove;
        bool capture = desktop.CanMove && Phase != CasaEscapeFlow.Phase.Finished;
        Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !capture;
    }

    public void SetPaused(bool paused)
    {
        if (loadRequested) return;
        Paused = paused;
        SetInputs();
        menu.SetOpen(Paused);
    }

    public void RequestMode(bool useVr)
    {
        if (switching) return;
        Settings.modeSelected = true;
        StartCoroutine(SwitchMode(useVr, true));
    }

    private IEnumerator SwitchMode(bool useVr, bool refreshMenu = false)
    {
        switching = true;
        ModeMessage = null;
        XrReady = false;
        ApplyMode(useVr);

        var manager = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
        if (useVr)
        {
            if (manager && manager.activeLoader == null && manager.activeLoaders.Count > 0)
                yield return manager.InitializeLoader();

            if (manager && manager.activeLoader != null)
            {
                if (!HasHardware) manager.StartSubsystems();
                XrReady = true;
            }
            else if (Application.isEditor && simulator)
            {
                ModeMessage = "Simulador XR del Editor";
                XrReady = true;
            }
            else
                ModeMessage = "XR no disponible. Conecta el visor o selecciona otro modo.";
        }

        if (simulator) simulator.gameObject.SetActive(useVr && XrReady && (!manager || manager.activeLoader == null));
        ConfigureSimulatorWalking(useVr && simulator && simulator.isActiveAndEnabled);
        if (simulatorWalking) SetFixedEyeHeight();
        xrUi.enableMouseInput = useVr && !XrReady;
        Settings.vr = useVr;
        switching = false;
        if (refreshMenu)
        {
            SaveOptions(true);
            menu.ShowModes();
        }
        else ApplySettings(true);
    }

    private void ConfigureSimulatorWalking(bool active)
    {
        if (!simulator || !xrMove || simulatorWalking == active) return;
        simulatorWalking = active;
        var x = simulator.translateXInput;
        var y = simulator.translateYInput;
        var z = simulator.translateZInput;
        var move = xrMove.leftHandMoveInput;
        if (!active)
        {
            x.bypass = y.bypass = z.bypass = null;
            move.bypass = null;
            return;
        }

        // Keep individual pose manipulation, but route body movement through XRI collisions.
        x.bypass = new SimulatorInput<float>(() => simulator.manipulatingFPS ? 0f : ReadOriginal(x));
        y.bypass = new SimulatorInput<float>(() => simulator.manipulatingFPS ? 0f : ReadOriginal(y));
        z.bypass = new SimulatorInput<float>(() => simulator.manipulatingFPS ? 0f : ReadOriginal(z));
        move.bypass = new SimulatorInput<Vector2>(() =>
        {
            if (simulator.manipulatingFPS)
            {
                var keyboard = new Vector2(ReadOriginal(x), ReadOriginal(z));
                if (keyboard.sqrMagnitude > .001f) return Vector2.ClampMagnitude(keyboard, 1f);
            }

            return ReadOriginal(move);
        });
    }

    private void ApplyMode(bool useVr)
    {
        IsVr = useVr;
        desktop.SetDesktop(false);
        desktop.enabled = false;
        SetInputs();

        if (useVr)
        {
            desktopUi.enabled = false;
            xrUi.enabled = true;
        }
        else
        {
            xrUi.enabled = false;
            desktopUi.enabled = true;
            var manager = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
            if (manager && manager.activeLoader != null) manager.StopSubsystems();
        }

        if (xrActions) xrActions.enabled = useVr;
        if (xrMediator) xrMediator.enabled = useVr;
        if (xrBodyTransformer) xrBodyTransformer.enabled = useVr;
        foreach (var controller in xrControllers) if (controller) controller.SetActive(useVr);

        View.fieldOfView = fieldOfView;
        View.stereoTargetEye = useVr ? xrStereoTarget : StereoTargetEyeMask.None;
        if (useVr) rig.CameraYOffset = cameraHeight;
        else SetFixedEyeHeight();

        View.transform.localPosition = useVr ? xrCameraPosition : Vector3.zero;
        View.transform.localRotation = useVr ? xrCameraRotation : Quaternion.identity;
        body.height = useVr ? xrCapsuleHeight : desktopEyeHeight;
        body.center = useVr ? xrCapsuleCenter : new Vector3(0, body.height * .5f + body.skinWidth, 0);
        if (tracking) tracking.enabled = useVr;
        flow.ResetHeadTracking();

        if (!useVr)
        {
            desktop.enabled = true;
            desktop.SetDesktop(true);
        }
        SetInputs();
    }

    private void SetFixedEyeHeight()
    {
        rig.CameraYOffset = desktopEyeHeight;
        if (!rig.CameraFloorOffsetObject) return;

        var offset = rig.CameraFloorOffsetObject.transform;
        var position = offset.localPosition;
        position.y = desktopEyeHeight;
        offset.localPosition = position;
    }

    public void StartFresh()
    {
        if (!CanStart || loadRequested) return;
        PlayerPrefs.DeleteKey(CheckpointKey);
        PlayerPrefs.Save();
        if (Phase == CasaEscapeFlow.Phase.WaitingToStart)
            Begin(null);
        else
        {
            freshLoad = true;
            loadRequested = true;
            SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
        }
    }

    public void Continue()
    {
        if (!CanStart || loadRequested) return;
        if (Phase != CasaEscapeFlow.Phase.WaitingToStart && Phase != CasaEscapeFlow.Phase.Finished)
        {
            SetPaused(false);
            return;
        }
        var save = ReadCheckpoint();
        if (save != null && Phase == CasaEscapeFlow.Phase.WaitingToStart)
            Begin(save);
    }

    private void Begin(Checkpoint save)
    {
        restoring = true;
        SetPaused(false);
        flow.StartExperience();
        if (save != null && save.inside)
        {
            var body = rig.GetComponent<CharacterController>();
            body.enabled = false;
            bool restoreRoom = save.chestRoom && (save.objectives & 1) == 0 && chestRoomDoor;
            Vector3 checkpoint = restoreRoom ? chestRoomDoor.RoomCheckpoint : flow.InteriorCheckpoint;
            rig.transform.position += checkpoint - rig.transform.position -
                Vector3.ProjectOnPlane(View.transform.position - rig.transform.position, Vector3.up);
            body.enabled = true;
            flow.ResetHeadTracking();
            flow.RestoreInterior();
            if (restoreRoom) chestRoomDoor.RestoreEntry();
            if ((save.objectives & 1) != 0 && chest) chest.RestoreOpen();
            if ((save.objectives & 4) != 0 && puzzleControls)
            {
                var butterfly = puzzleControls.Find("Liberar la mariposa")?.GetComponent<XRSimpleInteractable>();
                if (butterfly) butterfly.selectEntered.Invoke(new UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs());
            }
            for (int i = 0; i < windows.Length; i++)
                if ((save.windows & (1 << i)) != 0) windows[i].Interact();
            objectives.RestoreMask(save.objectives);
        }
        restoring = false;
        SetInputs();
        StoreCheckpoint();
    }

    private static Checkpoint ReadCheckpoint()
    {
        if (!PlayerPrefs.HasKey(CheckpointKey)) return null;
        try
        {
            var checkpoint = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(CheckpointKey));
            return checkpoint != null && checkpoint.version == 1 && checkpoint.objectives is >= 0 and <= 31 &&
                checkpoint.windows is >= 0 and <= 63 &&
                (checkpoint.inside || checkpoint.objectives == 0 && checkpoint.windows == 0) ? checkpoint : null;
        }
        catch (ArgumentException) { return null; }
    }

    private void StoreCheckpoint()
    {
        if (restoring || loadRequested || Phase is CasaEscapeFlow.Phase.WaitingToStart or CasaEscapeFlow.Phase.Finished)
            return;
        bool inside = Phase != CasaEscapeFlow.Phase.EnteringHouse;
        var save = new Checkpoint { version = 1, inside = inside };
        if (inside)
        {
            save.objectives = objectives.CompletedMask;
            save.chestRoom = chestRoomDoor && chestRoomDoor.PlayerIsLockedInside;
            for (int i = 0; i < windows.Length; i++)
                if (windows[i].IsOpen) save.windows |= 1 << i;
        }
        PlayerPrefs.SetString(CheckpointKey, JsonUtility.ToJson(save));
        PlayerPrefs.Save();
    }
}
