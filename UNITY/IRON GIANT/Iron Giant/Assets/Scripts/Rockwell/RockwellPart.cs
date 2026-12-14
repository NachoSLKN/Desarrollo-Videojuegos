using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class RockwellPart : MonoBehaviour
{
    public enum Motion { Fixed, Roll, Hop, Drag }
    [SerializeField] private string identifier;
    [SerializeField] private Motion motion;
    [SerializeField] private Vector3 assemblyOffset;
    [SerializeField, Min(.1f)] private float speed = 4.5f;
    [SerializeField, Min(.1f)] private float jumpSpeed = 4f;
    [SerializeField] private GameObject normalVisual;
    [SerializeField] private GameObject warVisual;
    private float nextJump;
    public string Identifier => identifier;
    public Motion Movement => motion;
    public Vector3 AssemblyOffset => assemblyOffset;
    public bool Collected { get; private set; }
    public bool Recoverable => motion != Motion.Fixed;
    public Rigidbody Body { get; private set; }
    private void Awake() => Body = GetComponent<Rigidbody>();

    public void SetVariant(UpgradeManager.GiantVariant armor)
    {
        var relevantPart = identifier switch
        {
            "BRAZO IZQUIERDO" or "MANO IZQUIERDA" => UpgradeManager.GiantVariant.LeftArmWar,
            "BRAZO DERECHO" or "MANO DERECHA" => UpgradeManager.GiantVariant.RightArm,
            "PIERNA IZQUIERDA" or "PIERNA DERECHA" => UpgradeManager.GiantVariant.Legs,
            _ => UpgradeManager.GiantVariant.Normal
        };
        bool war = relevantPart != UpgradeManager.GiantVariant.Normal && (armor & relevantPart) != 0;
        if (!warVisual) return;
        warVisual.SetActive(war);
        normalVisual.SetActive(!war);
    }

    public void Drive(Vector3 input)
    {
        if (Collected || !Recoverable) return;
        // Recovery pieces can sleep after settling. Player input must wake them
        // before velocity changes or an impulse is applied.
        Body.WakeUp();
        if (motion == Motion.Hop)
        {
            if (input.sqrMagnitude < .1f || Time.time < nextJump || Body.linearVelocity.y > .4f) return;
            var support = GetComponent<Collider>();
            if (!HasStableGround(support)) return;
            nextJump = Time.time + .38f;
            Body.AddForce(input * speed + Vector3.up * jumpSpeed, ForceMode.VelocityChange);
            return;
        }
        Vector3 vertical = Vector3.Project(Body.linearVelocity, Vector3.up);
        Vector3 current = Body.linearVelocity - vertical;
        Vector3 desired = input * speed;
        Body.linearVelocity = Vector3.MoveTowards(current, desired, 11f * Time.fixedDeltaTime) + vertical;
        if (motion == Motion.Roll)
            Body.AddTorque(Vector3.Cross(Vector3.up, input) * 12f, ForceMode.Acceleration);
    }

    private bool HasStableGround(Collider support)
    {
        if (!support) return false;

        // Start above the whole collider: a ray that starts inside a part collider
        // cannot report the terrain below it. Use the ground normal rather than a
        // hard-coded layer so terrain, test platforms, and future floor meshes work.
        Bounds bounds = support.bounds;
        Vector3 origin = new(bounds.center.x, bounds.max.y + .03f, bounds.center.z);
        float distance = bounds.size.y + .16f;
        int mask = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));
        foreach (RaycastHit hit in Physics.RaycastAll(origin, Vector3.down, distance, mask,
                     QueryTriggerInteraction.Ignore))
        {
            Transform hitTransform = hit.collider.transform;
            if (hit.collider == support || hitTransform == transform || hitTransform.IsChildOf(transform))
                continue;
            if (hit.normal.y >= .45f && hit.point.y <= bounds.min.y + .18f)
                return true;
        }
        return false;
    }

    public void BeginDock()
    {
        Collected = true;
        Body.isKinematic = true;
        foreach (var collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
    }
}
