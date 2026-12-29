using UnityEngine;

public class GameManager : MonoBehaviour
{
    private InputManager inputManager;

    [Header("Weapons")]
    public GameObject rifle1;
    public GameObject rifle2;

    [Header("Animator")]
    public Animator animator;

    private readonly string rifle1AnimBool = "pistolActive";
    private readonly string rifle2AnimBool = "rifleActive";

    private GameObject[] rifles;
    private string[] rifleAnimBools;

    public float alertRadius = 20f;
    public LayerMask guardLayer;
    GameObject player;


    /*
     * -1 = sin arma
     *  0 = pistola
     *  1 = rifle
     */

    private int currentRifleIndex = -1;


    [Header("UI")]
    public GameObject Rifle1Image;
    public GameObject Rifle2Image;

    private GameObject[] rifleImages;

    private void Awake()
    {
        inputManager = GetComponent<InputManager>();

        rifles = new GameObject[]
        {
            rifle1,
            rifle2
        };

        rifleAnimBools = new string[]
        {
            rifle1AnimBool,
            rifle2AnimBool
        };
    }

    private void Start()
    {

        rifleImages = new GameObject[]
        {
            Rifle1Image,
            Rifle2Image
        };

        DeactivateAllRifles();
        player = GameObject.FindGameObjectWithTag("Player");
        gameObject.AddComponent<WeaponWheel>().Bind(this);
    }

    private void Update()
    {
        if (Time.timeScale == 0f || inputManager == null || !inputManager.changeRifleInput)
            return;

        CycleRifles();

        inputManager.changeRifleInput = false;

    }

    public int EquippedSlot => currentRifleIndex >= rifles.Length ? -1 : currentRifleIndex;
    public bool HasSlot(int slot) => slot == -1 || (slot >= 0 && slot < rifles.Length && rifles[slot] != null);

    public void EquipSlot(int slot)
    {
        if (!HasSlot(slot) || EquippedSlot == slot) return;
        currentRifleIndex = slot == -1 ? rifles.Length - 1 : slot - 1;
        CycleRifles();
    }

    private void CycleRifles()
    {
        DeactivateAllRifles();

        currentRifleIndex++;

        if (currentRifleIndex > rifles.Length)
        {
            currentRifleIndex = 0;
        }

        // rifles.Length representa el estado SIN ARMA.
        // Hay que comprobarlo ANTES de acceder a los arrays.
        if (currentRifleIndex == rifles.Length)
        {
            return;
        }

        if (rifles[currentRifleIndex] == null) return;

        // UI del arma actual
        if (
            rifleImages != null &&
            currentRifleIndex < rifleImages.Length &&
            rifleImages[currentRifleIndex] != null
        )
        {
            rifleImages[currentRifleIndex].SetActive(true);
        }

        GameObject currentRifle =
            rifles[currentRifleIndex];

        string currentAnimBool =
            rifleAnimBools[currentRifleIndex];

        if (currentRifle != null)
        {
            currentRifle.SetActive(true);
        }

        if (animator != null && currentRifle != null) animator.SetBool(currentAnimBool, true);
    }

    private void DeactivateAllRifles()
    {
        foreach (GameObject rifle in rifles)
        {
            if (rifle != null)
            {
                rifle.SetActive(false);
            }
        }

        foreach (string animBool in rifleAnimBools)
        {
            if (animator != null) animator.SetBool(animBool, false);
        }


        foreach (GameObject rifleImage in rifleImages)
        {
            if (rifleImage != null)
            {
                rifleImage.SetActive(false);
            }
        }
    }

    public void AlertNearbyGuards()
    {
        if (player == null) return;

        Collider[] guards = Physics.OverlapSphere(player.transform.position, alertRadius, guardLayer);
        foreach (Collider guardCollider in guards)
        {
            Guard guard = guardCollider.GetComponentInParent<Guard>();
            if (guard != null)
            {
                guard.AlertGuard();
            }
        }
    }

}
