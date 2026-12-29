using System.Collections.Generic;
using UnityEngine;

public class DeadBodyPick : MonoBehaviour
{
    private static readonly HashSet<DeadBodyPick> Bodies = new();
    private static DeadBodyPick heldBody;

    public Transform player;
    public Transform DeadbodyPickArea;
    public Transform handPosition;
    public float pickUpRange = 3f;
    public float gravity = 9.81f;
    public float fallingSpeedMultiplier = 2f;
    public Animator playerAnimator;

    private CharacterController controller;
    private Transform originalParent;
    private Rigidbody[] bodies;
    private Collider[] colliders;
    private bool[] kinematic;
    private bool[] colliderEnabled;
    private bool controllerEnabled;
    private Vector3 velocity;

    private void OnEnable() => Bodies.Add(this);

    private void OnDisable()
    {
        Bodies.Remove(this);
        if (heldBody == this) Drop();
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        bodies = GetComponentsInChildren<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        kinematic = new bool[bodies.Length];
        colliderEnabled = new bool[colliders.Length];
    }

    public static void Interact(Transform actor)
    {
        if (heldBody != null)
        {
            heldBody.Drop();
            return;
        }

        DeadBodyPick closest = null;
        float minimum = float.PositiveInfinity;
        foreach (DeadBodyPick body in Bodies)
        {
            if (body == null || body.handPosition == null || (body.player != null && body.player != actor)) continue;
            Vector3 point = body.DeadbodyPickArea != null ? body.DeadbodyPickArea.position : body.transform.position;
            float distance = (point - actor.position).sqrMagnitude;
            if (distance > body.pickUpRange * body.pickUpRange || distance >= minimum) continue;
            minimum = distance;
            closest = body;
        }
        if (closest != null) closest.PickUp();
    }

    private void PickUp()
    {
        heldBody = this;
        originalParent = transform.parent;
        controllerEnabled = controller != null && controller.enabled;
        for (int i = 0; i < colliders.Length; i++)
        {
            colliderEnabled[i] = colliders[i].enabled;
            colliders[i].enabled = false;
        }
        for (int i = 0; i < bodies.Length; i++)
        {
            kinematic[i] = bodies[i].isKinematic;
            bodies[i].isKinematic = true;
        }

        transform.SetParent(handPosition, true);
        transform.rotation = handPosition.rotation;
        Vector3 anchor = DeadbodyPickArea != null ? DeadbodyPickArea.position : transform.position;
        transform.position += handPosition.position - anchor;
        PlayAnimation("DeadBodyCarry");
    }

    private void Drop()
    {
        heldBody = null;
        transform.SetParent(originalParent, true);
        if (player != null)
            transform.position += player.forward * 0.65f;
        for (int i = 0; i < bodies.Length; i++)
            if (bodies[i] != null) bodies[i].isKinematic = kinematic[i];
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null) colliders[i].enabled = colliderEnabled[i];
        if (controller != null) controller.enabled = controllerEnabled;
        velocity = Vector3.zero;
        PlayAnimation("Movement");
    }

    private void PlayAnimation(string state)
    {
        if (playerAnimator != null && playerAnimator.HasState(0, Animator.StringToHash(state)))
            playerAnimator.CrossFade(state, 0.12f);
    }

    private void FixedUpdate()
    {
        if (heldBody == this || controller == null || !controller.enabled) return;
        velocity.y = controller.isGrounded ? -2f : velocity.y - gravity * fallingSpeedMultiplier * Time.fixedDeltaTime;
        controller.Move(velocity * Time.fixedDeltaTime);
    }
}