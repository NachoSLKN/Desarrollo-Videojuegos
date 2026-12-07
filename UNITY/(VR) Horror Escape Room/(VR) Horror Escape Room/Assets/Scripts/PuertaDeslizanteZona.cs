using UnityEngine;

public sealed class PuertaDeslizanteZona : MonoBehaviour
{
    private static readonly int OpenState = Animator.StringToHash("AnimacionPuertaDeslizanteAbrir");

    public Animator anim;
    [SerializeField] private BoxCollider blocker;
    [SerializeField] private BoxCollider approach;
    [SerializeField] private bool chestRoom;
    [SerializeField] private Transform roomInterior;

    private CharacterController player;
    private Transform head;
    private ListaObjetivosCasa objectives;
    private bool opened, entered, approached;
    private float openness;

    public bool PlayerIsLockedInside => entered && !objectives.ChestCompleted;
    public bool CanOpenChest => PlayerIsLockedInside && RoomSide(head.position) > 0f;
    public Vector3 RoomCheckpoint => roomInterior.position;
    public event System.Action PlayerEntered;

    public void RestoreEntry()
    {
        entered = true;
        openness = 0f;
        ApplyPose();
    }
    public bool Blocks(Collider other) => other == blocker;

    public void Initialize(CharacterController body, Transform camera, ListaObjetivosCasa progress)
    {
        player = body;
        head = camera;
        objectives = progress;
        anim.speed = 0f;
        openness = 0f;
        ApplyPose();
    }

    private float RoomSide(Vector3 point)
    {
        Vector3 normal = blocker.transform.right;
        Vector3 center = blocker.transform.TransformPoint(blocker.center);
        return Vector3.Dot(point - center, normal) *
            Mathf.Sign(Vector3.Dot(roomInterior.position - center, normal));
    }

    public bool RequiresWalking(Vector3 start, Vector3 destination)
    {
        // The chest-room entry has to observe the capsule clearing the threshold.
        if (!chestRoom || objectives.ChestCompleted) return false;

        float from = RoomSide(start);
        float to = RoomSide(destination);
        if ((from > 0f) == (to > 0f)) return false;

        Vector3 intersection = Vector3.Lerp(start, destination, from / (from - to));
        Vector3 local = blocker.transform.InverseTransformPoint(intersection) - blocker.center;
        return Mathf.Abs(local.z) <= blocker.size.z * .5f + player.radius;
    }

    private void LateUpdate()
    {
        if (!player || !blocker || !anim) return;

        if (chestRoom && !objectives.ChestCompleted)
        {
            Vector3 position = head.position;
            bool nearby = approach.bounds.Contains(position) &&
                Mathf.Abs(blocker.transform.InverseTransformPoint(position).z - blocker.center.z) <= blocker.size.z * .5f;
            float side = RoomSide(position);
            float clearance = blocker.size.x * Mathf.Abs(blocker.transform.lossyScale.x) * .5f +
                player.radius + player.skinWidth;
            if (nearby && side <= 0f) approached = true;
            if (!entered && nearby && approached && !blocker.enabled && side > clearance)
            {
                entered = true;
                PlayerEntered?.Invoke();
            }
            if (!nearby && side < -clearance) approached = false;

            // Keep the passage clear while the player is still straddling it.
            opened = !entered && (nearby && approached || opened && Mathf.Abs(side) <= clearance);
        }
        else
            opened = chestRoom ? objectives.ChestCompleted : objectives.DoorCompleted;

        float next = Mathf.MoveTowards(openness, opened ? 1f : 0f, Time.deltaTime);
        if (next == openness) return;
        openness = next;
        ApplyPose();
    }

    private void ApplyPose()
    {
        blocker.enabled = openness < 1f;
        anim.Play(OpenState, 0, openness);
        anim.Update(0f);
    }
}
