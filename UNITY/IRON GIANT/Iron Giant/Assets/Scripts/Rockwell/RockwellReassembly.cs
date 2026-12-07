using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Owns the prototype's Giant health and the lifetime of his persistent recovery pieces.</summary>
public sealed class RockwellReassembly : MonoBehaviour
{
    public enum Phase { Alive, Exploding, Scattered, Reassembling, Restored }
    [SerializeField] private RockwellPlayerRig player;
    [SerializeField] private GameObject partsPrefab;
    [SerializeField] private ComicImpactBurst burst;
    [SerializeField] private CanvasGroup blackout;
    [SerializeField] private TMP_Text status;
    [SerializeField] private Image lifeFill;
    [SerializeField] private Button testButton;
    [SerializeField] private bool testControls = true;
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(1f)] private float restoredHealth = 70f;
    [SerializeField, Min(.05f)] private float explosionTime = .85f;
    [SerializeField, Min(.05f)] private float fadeTime = .27f;
    [SerializeField, Min(.05f)] private float dockTime = .36f;
    [SerializeField, Min(0f)] private float explosionForce = 7f;
    [SerializeField, Min(.1f)] private float explosionRadius = 6f;
    [SerializeField, Min(0f)] private float scatter = 1.35f;
    [SerializeField, Min(0f)] private float gravityScale = 1f;
    [SerializeField, Min(.5f)] private float dockRadius = 4f;
    [SerializeField] private Vector3 assemblySite = new Vector3(32f, 2f, 31f);
    [SerializeField, Min(5f)] private float recoveryRadius = 26f;
    [SerializeField] private float waterRecoveryHeight = -1f;

    public Phase State { get; private set; }
    public float Health { get; private set; }
    public int Recovered => parts == null ? 0 : parts.Count(p => p.Recoverable && p.Collected);
    public int Required => parts == null ? 0 : parts.Count(p => p.Recoverable);
    public bool BlocksWorldReset => State == Phase.Exploding || State == Phase.Scattered || State == Phase.Reassembling;
    public RockwellPart Controlled => index >= 0 && parts != null ? parts[index] : null;

    private RockwellPart[] parts;
    private Transform batch;
    private InputAction move, cycle, dock;
    private int index = -1;
    private Vector3 dockingOrigin;
    private float invulnerableUntil;

    private void Awake()
    {
        Health = maxHealth;
        move = new InputAction("Recovery Move");
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddBinding("<Gamepad>/leftStick");
        cycle = new InputAction("Next part", InputActionType.Button, "<Keyboard>/tab");
        cycle.AddBinding("<Gamepad>/rightShoulder");
        dock = new InputAction("Assemble part", InputActionType.Button, "<Keyboard>/e");
        dock.AddBinding("<Gamepad>/buttonSouth");
        if (testButton)
            testButton.gameObject.SetActive(testControls);
    }

    private void OnDestroy()
    {
        move?.Dispose(); cycle?.Dispose(); dock?.Dispose();
    }

    private void Update()
    {
        if (testControls && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
            AutoDestruction();

        if (State == Phase.Scattered)
        {
            if (cycle.WasPressedThisFrame()) SelectNext();
            if (dock.WasPressedThisFrame()) TryDock();
        }
        if (lifeFill) { lifeFill.enabled = !player.IsHogarth && !BlocksWorldReset; lifeFill.fillAmount = Health / maxHealth; }
        if (status)
            status.text = BlocksWorldReset
                ? $"PIEZAS  {Recovered}/{Required}    {Controlled?.Identifier}\nWASD  MOVER    TAB  PIEZA    E  ENSAMBLAR"
                : (player.IsHogarth ? "HOGARTH    ESPACIO  SALTO    TAB  GIGANTE" : $"GIGANTE    VIDA {Mathf.CeilToInt(Health)}/{maxHealth}    TAB  HOGARTH");
    }

    private void FixedUpdate()
    {
        if (parts == null) return;
        foreach (RockwellPart part in parts)
        {
            if (!part.Recoverable || part.Collected) continue;
            var position = part.transform.position;
            if (position.y < waterRecoveryHeight || Vector3.ProjectOnPlane(position - dockingOrigin, Vector3.up).sqrMagnitude > recoveryRadius * recoveryRadius)
            {
                part.Body.position = dockingOrigin + Vector3.up * 2.5f + Vector3.right * (1.5f + .45f * (System.Array.IndexOf(parts, part) % 5));
                part.Body.linearVelocity = Vector3.zero;
                part.Body.angularVelocity = Vector3.zero;
            }
        }
        if (State != Phase.Scattered || !Controlled) return;
        Vector2 axes = move.ReadValue<Vector2>();
        float yaw = Camera.main ? Camera.main.transform.eulerAngles.y : 0f;
        Controlled.Drive(Quaternion.Euler(0f, yaw, 0f) * new Vector3(axes.x, 0f, axes.y));
    }

    public void AutoDestruction()
    {
        if (!testControls || State != Phase.Alive || !player || !player.Giant || player.IsCinematic) return;
        if (player.IsHogarth) player.SetCharacter(false);
        TakeDamage(maxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (!player.Giant || player.IsCinematic || BlocksWorldReset || Time.time < invulnerableUntil || amount <= 0f) return;
        Health = Mathf.Max(0f, Health - amount);
        if (Health > 0f) return;
        State = Phase.Exploding;
        StartCoroutine(Explode());
    }

    private IEnumerator Explode()
    {
        Vector3 origin = player.Giant.transform.position;
        player.SuspendForRecovery();
        batch = Instantiate(partsPrefab, origin, Quaternion.identity, transform).transform;
        parts = batch.GetComponentsInChildren<RockwellPart>();
        dockingOrigin = assemblySite;
        foreach (var part in parts)
        {
            part.SetVariant(player.IsWar);
            if (!part.Recoverable)
            {
                part.transform.position = dockingOrigin + part.AssemblyOffset;
                part.Body.isKinematic = true;
                continue;
            }
            part.Body.useGravity = gravityScale > 0f;
            if (part.Body.useGravity && !Mathf.Approximately(gravityScale, 1f))
                part.gameObject.AddComponent<FractureTool.FragmentGravity>().gravityScale = gravityScale;
            part.Body.AddExplosionForce(explosionForce, origin + Vector3.down, explosionRadius, .6f, ForceMode.Impulse);
            Vector3 direction = Random.insideUnitSphere;
            direction.y = Mathf.Abs(direction.y);
            part.Body.AddForce(direction * scatter, ForceMode.Impulse);
        }
        if (burst)
        {
            var effect = Instantiate(burst, origin + Vector3.up * 1.1f, Quaternion.identity);
            effect.SetScaleMultiplier(2.1f);
        }
        yield return new WaitForSeconds(explosionTime);
        yield return Fade(1f);
        player.HideGiant();
        index = System.Array.FindIndex(parts, p => p.Recoverable && p.Movement == RockwellPart.Motion.Roll);
        if (index < 0) SelectNext();
        if (Controlled) player.FollowPart(Controlled.transform);
        move.Enable(); cycle.Enable(); dock.Enable();
        State = Phase.Scattered;
        yield return Fade(0f);
    }

    public void SelectNext()
    {
        if (parts == null) return;
        for (int n = 0; n < parts.Length; n++)
        {
            index = (index + 1) % parts.Length;
            if (!parts[index].Recoverable || parts[index].Collected) continue;
            player.FollowPart(parts[index].transform);
            return;
        }
        index = -1;
    }

    public bool TryDock()
    {
        RockwellPart part = Controlled;
        if (State != Phase.Scattered || !part || part.Collected ||
            Vector3.Distance(part.transform.position, dockingOrigin + Vector3.up) > dockRadius)
            return false;
        State = Phase.Reassembling;
        StartCoroutine(Dock(part));
        return true;
    }

    private IEnumerator Dock(RockwellPart part)
    {
        Vector3 start = part.transform.position;
        Quaternion spin = part.transform.rotation;
        part.BeginDock();
        Vector3 end = dockingOrigin + part.AssemblyOffset;
        for (float t = 0; t < dockTime; t += Time.deltaTime)
        {
            float blend = Mathf.SmoothStep(0,1,t / dockTime);
            part.transform.SetPositionAndRotation(Vector3.Lerp(start,end,blend), Quaternion.Slerp(spin,Quaternion.identity,blend));
            yield return null;
        }
        part.transform.SetPositionAndRotation(end, Quaternion.identity);
        if (Recovered < Required)
        {
            SelectNext();
            State = Phase.Scattered;
            yield break;
        }
        yield return Fade(1f);
        move.Disable(); cycle.Disable(); dock.Disable();
        Destroy(batch.gameObject);
        parts = null;
        index = -1;
        Health = Mathf.Clamp(restoredHealth, 1f, maxHealth);
        invulnerableUntil = Time.time + 2f;
        player.RestoreGiant(dockingOrigin);
        State = Phase.Restored;
        yield return Fade(0f);
    }

    private IEnumerator Fade(float goal)
    {
        if (!blackout) yield break;
        while (!Mathf.Approximately(blackout.alpha, goal))
        {
            blackout.alpha = Mathf.MoveTowards(blackout.alpha, goal, Time.unscaledDeltaTime / fadeTime);
            yield return null;
        }
    }
}
