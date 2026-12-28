using System;
using UnityEngine;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    [SerializeField, Min(0)]
    private int startingScrap = 0;

    public int Scrap { get; private set; }

    public event Action<int> OnScrapChanged;

    void OnEnable()
    {
        // Reconnect the live wallet after an Editor assembly reload.
        if (!Instance) Instance=this;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Reload();
    }

    public void Reload()
    {
        Scrap=Mathf.Max(0,PlayerPrefs.GetInt(GameSlots.Wallet+"scrap",startingScrap));
        OnScrapChanged?.Invoke(Scrap);
    }

    void RecordBalance()
    {
        if(StoryArchive.Replay==null && !StoryArchive.Testing){
            PlayerPrefs.SetInt(GameSlots.Wallet+"scrap",Scrap);
        }
        OnScrapChanged?.Invoke(Scrap);
    }

    public void AddScrap(int amount)
    {
        if (amount <= 0)
            return;

        Scrap += amount;
        RecordBalance();
        GameSlots.Collected(amount);
    }

    public bool TrySpendScrap(int amount)
    {
        if (amount <= 0 || Scrap < amount)
            return false;

        Scrap -= amount;
        RecordBalance();
        return true;
    }


    //private void Update()
    //{
    //    if (Input.GetKeyDown(KeyCode.T))
    //    {
    //        AddScrap(10);
    //    }
    //}
}