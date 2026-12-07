using System.Linq;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

[DisallowMultipleComponent]
public sealed class CasaEscapeFlow : MonoBehaviour
{
    public enum Phase
    {
        WaitingToStart,
        EnteringHouse,
        ObjectivesInProgress,
        ObjectivesCompleted,
        ExitUnlocked,
        Finished
    }

    [SerializeField] private XROrigin player;
    [SerializeField] private ListaObjetivosCasa objectives;
    [SerializeField] private BoxCollider doorway;
    [SerializeField] private Transform structuralColliders;
    [SerializeField] private Collider closedDoorBlocker;
    [SerializeField] private GameObject startMenu;
    [SerializeField] private GameObject objectiveDisplay;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private Transform[] doorLeaves;
    [SerializeField] private Vector3[] openOffsets;
    [SerializeField, Min(0.1f)] private float animationSeconds = 1.2f;
    [SerializeField] private PuertaDeslizanteZona[] interiorDoors;

    public Phase CurrentPhase { get; private set; }

    private CharacterController body;
    private Vector3 previousHeadOffset;
    private readonly RaycastHit[] headHits = new RaycastHit[16];
    private LocomotionProvider[] initialProviders;
    private Vector3[] closedPositions;
    private bool ready;
    private bool vr = true, paused, continuousTurn, walk = true, teleport = true;
    public bool CanMove => ready && !paused && CurrentPhase is not (Phase.WaitingToStart or Phase.Finished);
    public Vector3 InteriorCheckpoint => doorway.transform.position + doorway.transform.forward * 4f + Vector3.up * .4f;
    private bool observedApproach;
    private float openness;

    private void Awake()
    {
        if (!player || !player.Camera || !objectives || !doorway || !closedDoorBlocker ||
            !startMenu || !completionPanel || doorLeaves == null || openOffsets == null ||
            doorLeaves.Length == 0 || doorLeaves.Length != openOffsets.Length ||
            doorLeaves.Any(leaf => !leaf))
        {
            Debug.LogError("CasaEscapeFlow: missing scene references.", this);
            enabled = false;
            return;
        }

        body = player.GetComponent<CharacterController>();
        foreach (var door in interiorDoors)
            if (door) door.Initialize(body, player.Camera.transform, objectives);
        initialProviders = player.GetComponentsInChildren<LocomotionProvider>(true)
            .Where(provider => provider.enabled).ToArray();
        foreach (var provider in initialProviders)
            provider.enabled = false;

        closedPositions = doorLeaves.Select(leaf => leaf.localPosition).ToArray();
        closedDoorBlocker.enabled = true;
        startMenu.SetActive(true);
        if (objectiveDisplay) objectiveDisplay.SetActive(false);
        completionPanel.SetActive(false);
        previousHeadOffset = player.CameraInOriginSpacePos;
        ready = true;
    }

    private void OnEnable()
    {
        if (ready)
            objectives.AllObjectivesCompleted += OnObjectivesCompleted;
    }

    private void OnDisable()
    {
        if (ready)
            objectives.AllObjectivesCompleted -= OnObjectivesCompleted;
    }

    public void StartExperience()
    {
        if (!ready || CurrentPhase != Phase.WaitingToStart)
            return;

        CurrentPhase = Phase.EnteringHouse;
        startMenu.SetActive(false);
        ApplyLocomotion();
    }

    public void SetControls(bool useVr, bool pause, bool smoothTurn, bool walking, bool allowTeleport)
    {
        vr = useVr;
        paused = pause;
        continuousTurn = smoothTurn;
        walk = walking;
        teleport = allowTeleport;
        if (ready) ApplyLocomotion();
    }

    private void ApplyLocomotion()
    {
        foreach (var provider in initialProviders)
        {
            bool allowed = provider switch
            {
                ContinuousTurnProvider => continuousTurn,
                SnapTurnProvider => !continuousTurn,
                ContinuousMoveProvider => walk,
                TeleportationProvider => teleport,
                _ => true
            };
            provider.enabled = vr && CanMove && allowed;
        }
    }

    public void RestoreInterior()
    {
        if (CurrentPhase != Phase.EnteringHouse) return;
        CurrentPhase = Phase.ObjectivesInProgress;
        closedDoorBlocker.enabled = true;
        if (objectiveDisplay) objectiveDisplay.SetActive(true);
        if (objectives.AllCompleted) OnObjectivesCompleted();
    }

    public void ResetHeadTracking() => previousHeadOffset = player.CameraInOriginSpacePos;

    internal bool CanTeleport(Vector3 destination)
    {
        if (!vr || !CanMove || !teleport)
            return false;

        var feet = player.Camera.transform.position;
        feet.y = player.Origin.transform.position.y;
        if (interiorDoors.Any(door => door && door.RequiresWalking(feet, destination)))
            return false;

        Transform frame = doorway.transform;
        var current = frame.InverseTransformPoint(feet) - doorway.center;
        var target = frame.InverseTransformPoint(destination) - doorway.center;
        // Walk through the threshold so the entire capsule passes the door.
        if (Mathf.Sign(current.z) != Mathf.Sign(target.z))
            return false;

        if (CurrentPhase == Phase.EnteringHouse && target.z > 0f ||
            CurrentPhase == Phase.ObjectivesInProgress && target.z < 0f ||
            CurrentPhase == Phase.ObjectivesCompleted && target.z < 0f)
            return false;

        float radius = body ? body.radius : 0.25f;
        Vector3 start = feet + Vector3.up * 0.75f;
        Vector3 end = destination + Vector3.up * 0.75f;
        Vector3 direction = end - start;
        if (direction.sqrMagnitude > 0.0001f &&
            Physics.SphereCastAll(start, radius, direction.normalized, direction.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Any(hit => !hit.collider.transform.IsChildOf(player.transform)))
            return false;

        return !Physics.OverlapCapsule(destination + Vector3.up * (radius + 0.06f),
                destination + Vector3.up * Mathf.Max(radius + 0.06f, (body ? body.height : 1.65f) - radius),
                radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Any(collider => !collider.transform.IsChildOf(player.transform));
    }

    private void LimitTrackedMovement()
    {
        Transform origin = player.Origin.transform;
        var current = player.CameraInOriginSpacePos;
        var previous = previousHeadOffset;
        previous.y = current.y;
        Vector3 delta = origin.TransformVector(current - previous);
        if (delta.sqrMagnitude > 0.000001f)
        {
            Vector3 start = origin.TransformPoint(previous);
            float distance = delta.magnitude;
            const float headRadius = 0.15f;
            int hits = Physics.SphereCastNonAlloc(start, headRadius, delta / distance, headHits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float allowed = distance;
            for (int i = 0; i < hits; i++)
            {
                var hit = headHits[i];
                if ((hit.collider.transform.IsChildOf(structuralColliders) ||
                    interiorDoors.Any(door => door && door.Blocks(hit.collider))) && Mathf.Abs(hit.normal.y) < 0.65f)
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, hit.distance - 0.01f));
            }

            origin.position -= delta * (1f - allowed / distance);
        }

        previousHeadOffset = current;
    }

    private void LateUpdate()
    {
        if (vr) LimitTrackedMovement();
        if (paused) return;
        bool open = CurrentPhase == Phase.EnteringHouse || CurrentPhase == Phase.ExitUnlocked ||
            CurrentPhase == Phase.Finished;
        openness = Mathf.MoveTowards(openness, open ? 1f : 0f, Time.deltaTime / animationSeconds);
        for (int i = 0; i < doorLeaves.Length; i++)
            doorLeaves[i].localPosition = closedPositions[i] + openOffsets[i] * Mathf.SmoothStep(0f, 1f, openness);

        if (open && openness >= 1f)
            closedDoorBlocker.enabled = false;

        if (CurrentPhase == Phase.EnteringHouse && openness >= 1f && CrossedDoorway(true))
        {
            closedDoorBlocker.enabled = true;
            CurrentPhase = Phase.ObjectivesInProgress;
            if (objectiveDisplay) objectiveDisplay.SetActive(true);
            if (objectives.AllCompleted)
                OnObjectivesCompleted();
        }
        else if (CurrentPhase == Phase.ObjectivesCompleted && openness <= 0f)
        {
            CurrentPhase = Phase.ExitUnlocked;
        }
        else if (CurrentPhase == Phase.ExitUnlocked && openness >= 1f && CrossedDoorway(false))
        {
            CurrentPhase = Phase.Finished;
            if (objectiveDisplay) objectiveDisplay.SetActive(false);
            completionPanel.SetActive(true);
        }
    }

    private void OnObjectivesCompleted()
    {
        if (CurrentPhase != Phase.ObjectivesInProgress)
            return;

        CurrentPhase = Phase.ObjectivesCompleted;
        observedApproach = false;
    }

    private bool CrossedDoorway(bool entering)
    {
        var frame = doorway.transform;
        var point = frame.InverseTransformPoint(player.Camera.transform.position) - doorway.center;
        float radius = body ? body.radius : 0.25f;
        Vector3 scale = frame.lossyScale;
        float sideMargin = radius / Mathf.Abs(scale.x);
        float depth = doorway.size.z * 0.5f + radius / Mathf.Abs(scale.z);
        float signedDepth = entering ? point.z : -point.z;
        if (Mathf.Abs(point.x) > doorway.size.x * 0.5f - sideMargin ||
            Mathf.Abs(point.y) > doorway.size.y * 0.5f)
        {
            observedApproach = false;
            return false;
        }

        if (signedDepth <= 0f && signedDepth > -4f)
            observedApproach = true;

        if (!observedApproach || signedDepth < depth)
            return false;

        observedApproach = false;
        return true;
    }
}
