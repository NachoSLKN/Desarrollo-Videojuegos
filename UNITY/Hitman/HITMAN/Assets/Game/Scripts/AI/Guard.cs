using UnityEngine;
using System.Collections.Generic;

public class Guard : MonoBehaviour
{
    [Header("Character Info")]
    public float movingSpeed = 1.8f;
    public float runningSpeed = 4f;
    public float turningSpeed = 5f;

    private float currentMovingSpeed;
    private float characterHealth = 40f;

    public float presentHealth;

    [Header("Destination Var")]
    public Animator animator;
    public List<Transform> waypoints;

    private int currentWaypointIndex = 0;
    private bool movingForward = true;

    [Header("Guard AI")]
    public Transform playerBody;
    public LayerMask PlayerLayer;

    public float visionRadius = 15f;
    public float shootingRadius = 10f;

    public bool playerInVisionRadius;
    public bool playerInShootingRadius;

    [Header("Guard Shooting Var")]
    public float giveDamageOf = 3f;
    public float shootingRange = 100f;



    public Transform ShootingRaycastArea;

    public float timebtwShoot = 1f;

    private bool previousShoot;

    [Header("Character Controller and Gravity")]
    private CharacterController characterController;

    public float gravity = 9.81f;
    private Vector3 velocity;
    private bool isAlerted;
    private float visibleTime;
    private float alertUntil;
    private Vector3 lastKnownPosition;

    public GameObject alertImage;
    public GameObject chilImage;

    [Header("Footsteps Sound")]
    AudioSource footstepAudioSource;
    public AudioClip footstepClip;
    public float footstepsInterval = 0.5f;
    public float footstepTimer;


    [Header("Rifle Effects")]
    public ParticleSystem muzzleFlash;
    public GameObject bloodEffect;


    [Header("Static NPC Settings")]
    public bool isStaticNPC = false;


    DeadBodyPick deadBodyPick;
    [Header("Death Settings")]
    public bool useRagdollOnDeath = false;

    private RagdollController ragdollController;

    private void Start()
    {
        currentMovingSpeed = movingSpeed;
        presentHealth = characterHealth;
        footstepAudioSource = GetComponent<AudioSource>();
        characterController = GetComponent<CharacterController>();
        deadBodyPick = GetComponent<DeadBodyPick>();
        ragdollController = GetComponent<RagdollController>();

        if (deadBodyPick != null)
        {
            deadBodyPick.enabled = false;
        }


        if (characterController == null)
        {
            Debug.LogError(
                "Guard: falta el componente CharacterController.",
                this
            );
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (playerBody == null)
            playerBody = GameObject.FindWithTag("Player")?.transform;

        if (playerBody == null && !isStaticNPC)
        {
            Debug.LogError(
                "Guard: Player Body no está asignado en el Inspector.",
                this
            );
        }

        if (ShootingRaycastArea == null)
        {
            Debug.LogWarning(
                "Guard: Shooting Raycast Area no está asignado.",
                this
            );
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f || isStaticNPC)
        {
            return;
        }

        CheckPlayerRanges();
        visibleTime = playerInVisionRadius
            ? visibleTime + Time.deltaTime
            : Mathf.Max(0f, visibleTime - Time.deltaTime * 2f);
        if (visibleTime >= 0.6f || (isAlerted && playerInVisionRadius))
            AlertGuard();
        if (isAlerted && Time.time >= alertUntil)
            isAlerted = false;

        if (!isAlerted)
        {
            currentMovingSpeed = movingSpeed;
            if (alertImage != null) alertImage.SetActive(false);
            if (chilImage != null) chilImage.SetActive(true);
            Walk();
        }
        else
        {
            if (alertImage != null) alertImage.SetActive(true);
            if (chilImage != null) chilImage.SetActive(false);

            if (playerInShootingRadius)
            {
                ShootPlayer();
            }
            else
            {
                ChasePlayer();
            }
        }

        ApplyGravity();
    }

    private void CheckPlayerRanges()
    {
        playerInVisionRadius = false;
        playerInShootingRadius = false;
        if (playerBody == null) return;

        Vector3 origin = transform.position + Vector3.up * 1.55f;
        Vector3 delta = playerBody.position + Vector3.up - origin;
        float distance = delta.magnitude;
        if (distance <= 0.01f || distance > visionRadius) return;
        Vector3 direction = delta / distance;
        if (!isAlerted && Vector3.Dot(transform.forward, direction) < 0.55f) return;
        if (!Physics.Raycast(origin, direction, out RaycastHit hit, distance + 0.6f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
        if (hit.transform != playerBody && !hit.transform.IsChildOf(playerBody)) return;

        playerInVisionRadius = true;
        playerInShootingRadius = distance <= shootingRadius;
    }
    private void Walk()
    {
        if (characterController == null)
            return;

        if (waypoints == null || waypoints.Count == 0)
        {
            SetAnimation(false, false, false);
            return;
        }

        Transform targetWaypoint = waypoints[currentWaypointIndex];

        if (targetWaypoint == null)
        {
            SelectNextWaypoint();
            SetAnimation(false, false, false);
            return;
        }

        Vector3 directionToWaypoint =
            targetWaypoint.position - transform.position;


        HandleFootstepsSound();



        directionToWaypoint.y = 0f;

        float distanceToWaypoint = directionToWaypoint.magnitude;

        if (distanceToWaypoint > 0.3f)
        {
            directionToWaypoint.Normalize();

            Vector3 moveVector =
                directionToWaypoint * movingSpeed * Time.deltaTime;

            characterController.Move(moveVector);
            RotateTowards(directionToWaypoint);
            SetAnimation(false, true, false);
        }

        if (distanceToWaypoint <= 0.3f)
        {
            SelectNextWaypoint();
            SetAnimation(false, false, false);
        }


    }

    private void SelectNextWaypoint()
    {
        if (waypoints.Count <= 1)
            return;

        if (movingForward)
        {
            currentWaypointIndex++;

            if (currentWaypointIndex >= waypoints.Count)
            {
                currentWaypointIndex = waypoints.Count - 2;
                movingForward = false;
            }
        }
        else
        {
            currentWaypointIndex--;

            if (currentWaypointIndex < 0)
            {
                currentWaypointIndex = 1;
                movingForward = true;
            }
        }
    }

    private void ChasePlayer()
    {
        if (characterController == null || !characterController.enabled)
            return;

        Vector3 directionToPlayer =
            playerBody.position - transform.position;

        directionToPlayer.y = 0f;

        if (directionToPlayer.sqrMagnitude < 0.001f)
            return;

        directionToPlayer.Normalize();

        currentMovingSpeed = runningSpeed;

        Vector3 moveVector =
            directionToPlayer * currentMovingSpeed * Time.deltaTime;

        characterController.Move(moveVector);
        RotateTowards(directionToPlayer);
        SetAnimation(true, false, false);
        HandleFootstepsSound();
    }

    private void ShootPlayer()
    {
        if (playerBody == null)
            return;

        currentMovingSpeed = 0f;
        if (alertImage != null) alertImage.SetActive(true);
        if (chilImage != null) chilImage.SetActive(false);

        Vector3 directionToPlayer =
            playerBody.position - transform.position;

        directionToPlayer.y = 0f;

        if (directionToPlayer.sqrMagnitude > 0.001f)
        {
            directionToPlayer.Normalize();
            RotateTowards(directionToPlayer);
        }

        SetAnimation(false, false, true);

        if (previousShoot)
            return;

        previousShoot = true;
        if (animator != null) animator.SetTrigger("PistolShoot");


        if (muzzleFlash != null)
        {
            muzzleFlash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            muzzleFlash.Play(true);
        }


        if (ShootingRaycastArea == null)
        {
            Debug.LogWarning(
                "No se puede disparar: Shooting Raycast Area no está asignado.",
                this
            );

            Invoke(nameof(ActiveShooting), timebtwShoot);
            return;
        }

        Vector3 targetPosition = playerBody.position + Vector3.up;

        Vector3 shootingDirection =
            (targetPosition - ShootingRaycastArea.position).normalized;

        Debug.DrawRay(
            ShootingRaycastArea.position,
            shootingDirection * shootingRange,
            Color.red,
            timebtwShoot
        );

        if (Physics.Raycast(
            ShootingRaycastArea.position,
            shootingDirection,
            out RaycastHit hit,
            shootingRange
        ))
        {

            // GetComponentInParent funciona aunque el rayo toque un collider hijo.
            PlayerMovement player =
                hit.transform.GetComponentInParent<PlayerMovement>();

            if (player != null)
            {
                player.characterHitDamage(giveDamageOf);

                if (bloodEffect != null)
                {
                    GameObject blood = Instantiate(
                        bloodEffect,
                        hit.point,
                        Quaternion.LookRotation(hit.normal)
                    );

                    Destroy(blood, 1f);
                }
            }
        }

        Invoke(nameof(ActiveShooting), timebtwShoot);
    }

    private void ActiveShooting()
    {
        previousShoot = false;
    }

    private void RotateTowards(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            turningSpeed * Time.deltaTime
        );
    }

    private void ApplyGravity()
    {
        if (characterController == null)
            return;

        if (characterController.isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }
        else
        {
            velocity.y -= gravity * Time.deltaTime;
        }

        characterController.Move(velocity * Time.deltaTime);
    }

    private void SetAnimation(bool run, bool walk, bool shoot)
    {
        if (animator == null)
            return;

        animator.SetBool("Run", run);
        animator.SetBool("Walk", walk);
        animator.SetBool("Shoot", shoot);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, visionRadius);
        Gizmos.DrawWireSphere(transform.position, shootingRadius);
    }

    public void characterHitDamage(float takeDamage)
    {
        visionRadius = 155f;
        isAlerted = true;
        presentHealth -= takeDamage;

        if (presentHealth <= 0)
        {
            characterDie();
        }
    }

    private void characterDie()
    {
        currentMovingSpeed = 0f;
        shootingRange = 0f;

        SetAnimation(false, false, false);

        if (useRagdollOnDeath)
        {
            if (characterController != null)
            {
                characterController.enabled = false;
            }

            if (ragdollController != null)
            {
                ragdollController.ActivateRagdoll();
            }
        }
        else
        {
            // Muerte normal mediante Animator.
            if (animator != null)
            {
                animator.SetBool("Die", true);
            }
        }

        if (deadBodyPick != null)
        {
            deadBodyPick.enabled = true;
        }

        if (alertImage != null)
        {
            alertImage.SetActive(false);
        }

        if (chilImage != null)
        {
            chilImage.SetActive(false);
        }

        this.enabled = false;
    }

    public void AlertGuard()
    {
        if (!isActiveAndEnabled || isStaticNPC || playerBody == null) return;
        isAlerted = true;
        lastKnownPosition = playerBody.position;
        alertUntil = Time.time + 7f;
    }
    public void HandleFootstepsSound()
    {


        if (footstepAudioSource != null && footstepClip != null)
        {

            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0)
            {
                footstepAudioSource.PlayOneShot(footstepClip);
                footstepTimer = footstepsInterval;
            }

        }



    }





}