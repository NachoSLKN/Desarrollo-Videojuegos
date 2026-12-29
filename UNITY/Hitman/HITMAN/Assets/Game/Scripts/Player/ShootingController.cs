using UnityEngine;
using System.Collections;

public class ShootingController : MonoBehaviour
{
    public Transform firePoint;

    public float fireRate = 1f;
    public float reloadTime = 3f;

    public int magzineCapacity = 30;
    public int maxAmmo = 300;
    public float fireRange = 100f;
    public float giveDamageOf = 5f;

    private float nextFireTime;

    [SerializeField] private int currentMagazine;
    [SerializeField] private int currentAmmo;

    public InputManager inputManager;
    public Animator animator;

    private bool isReloading;


    [Header("Sound Effects")]
    public AudioSource soundAudioSource;
    public AudioClip shootingSoundClip;
    public AudioClip reloadingSoundClip;

    [Header("Rifle Effects")]
    public ParticleSystem muzzleFlash;
    public GameObject bloodEffect;



    void Start()
    {
        inputManager = FindAnyObjectByType<InputManager>();

        if (animator == null)
            animator = GetComponentInParent<Animator>();

        currentMagazine = magzineCapacity;
        currentAmmo = maxAmmo;
    }

    void Update()
    {
        if (Time.timeScale == 0f || WeaponWheel.IsOpen || inputManager == null || firePoint == null)
            return;

        if (
            inputManager.shootInput &&
            Time.time >= nextFireTime &&
            currentMagazine > 0 &&
            !isReloading
        )
        {
            Shoot();
            nextFireTime = Time.time + 1f / fireRate;
        }

        if (
            inputManager.reloadInput &&
            currentMagazine < magzineCapacity &&
            currentAmmo > 0 &&
            !isReloading
        )
        {
            StartCoroutine(Reload());
        }
    }

    void Shoot()
    {
        if (inputManager.TryGetComponent(out GameManager gameManager)) gameManager.AlertNearbyGuards();


        if (muzzleFlash != null)
        {
            muzzleFlash.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );

            muzzleFlash.Play(true);
        }
        if (animator != null) animator.SetTrigger("RifleShoot");

        Debug.DrawRay(
            firePoint.position,
            firePoint.forward * fireRange,
            Color.red,
            2f
        );

        if (Physics.Raycast(
            firePoint.position,
            firePoint.forward,
            out RaycastHit hit,
            fireRange
        ))
        {
            Debug.Log("Hit: " + hit.transform.name);

            // GetComponentInParent permite acertar a un collider hijo del guardia.
            WaypointCharacterAI characterAI = hit.transform.GetComponentInParent<WaypointCharacterAI>();

            if (characterAI != null)
            {
                characterAI.characterHitDamage(giveDamageOf);

                // Blood Effect

                if (bloodEffect != null)
                {
                    GameObject blood = Instantiate(
                        bloodEffect,
                        hit.point,
                        Quaternion.LookRotation(hit.normal)
                    );

                    Destroy(blood, 1f);
                }

                // Alert Guard: characterHitDamage ya lo alerta.
            }


            Guard guard = hit.transform.GetComponentInParent<Guard>();

            if (guard != null)
            {
                guard.characterHitDamage(giveDamageOf);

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

            Boss boss = hit.transform.GetComponentInParent<Boss>();

            if (boss != null)
            {
                boss.characterHitDamage(giveDamageOf);
            }



        }

        currentMagazine--;

        // Play Shooting Sound
        soundAudioSource.PlayOneShot(shootingSoundClip);

    }

    private IEnumerator Reload()
    {
        isReloading = true;

        soundAudioSource.PlayOneShot(reloadingSoundClip);      

        inputManager.reloadInput = false;
        animator.SetBool("Reloading", true);

        int ammoToReload = Mathf.Min(
            magzineCapacity - currentMagazine,
            currentAmmo
        );

        yield return new WaitForSeconds(reloadTime);

        currentMagazine += ammoToReload;
        currentAmmo -= ammoToReload;

        animator.SetBool("Reloading", false);
        isReloading = false;

        Debug.Log(
            $"Recarga terminada | Cargador: {currentMagazine} | Reserva: {currentAmmo}"
        );
    }






}