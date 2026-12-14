using UnityEngine;

/// <summary>Restores a complete transient hierarchy without reloading persistent player state.</summary>
public sealed class RockwellWorldReset : MonoBehaviour
{
    [SerializeField] private Transform liveWorld;
    [SerializeField] private RockwellReassembly reassembly;
    [SerializeField] private DestructionManager destructionManager;
    private Transform template;
    public int Generation { get; private set; }

    private void Awake()
    {
        if (!liveWorld) { enabled = false; return; }
        var dormant = new GameObject("Inactive world template");
        dormant.transform.SetParent(transform, false);
        dormant.SetActive(false);
        template = Instantiate(liveWorld, dormant.transform);
        template.name = "Destructibles and debris template";
    }

    public bool TryRestore()
    {
        if (!liveWorld || !template || (reassembly && reassembly.BlocksWorldReset)) return false;
        if (destructionManager) destructionManager.ClearAll();
        // Generated streets and landmarks live outside the cloned debris hierarchy.
        foreach (var target in FindObjectsByType<FracturableTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (target.gameObject.scene == gameObject.scene && !target.transform.IsChildOf(liveWorld))
                target.RestoreIfBroken();
        var parent = liveWorld.parent;
        liveWorld.gameObject.SetActive(false);
        Destroy(liveWorld.gameObject);
        liveWorld = Instantiate(template, parent);
        liveWorld.name = "Destructibles and debris";
        Generation++;
        return true;
    }
}
