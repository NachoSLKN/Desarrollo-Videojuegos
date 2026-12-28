using UnityEngine;

public sealed class DeanUpgradePreview : MonoBehaviour
{
    [SerializeField] private GameObject normal;
    [SerializeField] private GameObject war;
    [SerializeField] private GameObject armorModel;
    [SerializeField, Min(0f)] private float degreesPerSecond = 18f;

    [SerializeField] private CharacterOutfits hogarth;
    [SerializeField] private OutfitDefinition hero;
    private CharacterOutfits explorer, superhero;
    private float resumeRotation;

    [SerializeField] Animator idleSource;
    private void Awake()
    {
        var style=GiantAppearance.Shared;
        var a=GiantAppearance.Geometry(normal.transform);
        var b=GiantAppearance.Geometry(war.transform);
        if(a.size.y>.1f && b.size.y>.1f)
        {
            // The turntable uses its own framing. Match its base figure exactly.
            war.transform.localScale*=a.size.y*normal.transform.lossyScale.y/(b.size.y*war.transform.lossyScale.y);
            war.transform.position+=normal.transform.TransformPoint(a.center)-war.transform.TransformPoint(b.center);
        }
        if(idleSource)
        {
            if(!normal.TryGetComponent<Animator>(out var idle))idle=normal.AddComponent<Animator>();
            idle.avatar=idleSource.avatar;
            idle.runtimeAnimatorController=idleSource.runtimeAnimatorController;
            idle.applyRootMotion=false;
            idle.Rebind();
            idle.SetFloat("Speed",0);
            idle.Play("Base Layer.Locomotion",0,0);
            idle.Update(.01f);
            idle.enabled=false;
        }
        style.Finish(normal.transform);
        style.Finish(war.transform);
    }

    public void Show(bool showWar)
    {
        normal.SetActive(!showWar);
        war.SetActive(showWar);
    }

    public void ShowVariant(UpgradeManager.GiantVariant variant)
    {
        if (explorer) explorer.gameObject.SetActive(false);
        if (superhero) superhero.Select(0);
        Show(variant != UpgradeManager.GiantVariant.Normal);
        IronGiantCannon.ShowArmor(war.transform, armorModel, variant, true);
        Fit(war.activeSelf?war.transform:normal.transform);
    }

    // Only copy the visual hierarchy. The turntable has no player input or movement.
    private CharacterOutfits AddCostume(GameObject root, OutfitDefinition[] outfits)
    {
        var costume = root.AddComponent<CharacterOutfits>();
        costume.enabled = false;
        costume.body = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
        costume.alternatives = outfits;
        return costume;
    }

    public void ShowOffer(DeanShopUI.Offer offer, UpgradeManager.GiantVariant variant)
    {
        if (offer == DeanShopUI.Offer.Explorer && hogarth)
        {
            normal.SetActive(false);
            war.SetActive(false);
            if (!explorer)
            {
                var root = new GameObject("Explorer preview");
                root.transform.SetParent(transform,false);
                var visual = Instantiate(hogarth.transform.Find("Hogarth_Visual"),root.transform,false);
                visual.name = "Hogarth_Visual";
                var source = hogarth.GetComponent<Animator>();
                var animator = root.AddComponent<Animator>();
                animator.avatar = source.avatar;
                animator.runtimeAnimatorController = source.runtimeAnimatorController;
                animator.Update(0);
                animator.enabled = false;
                explorer = AddCostume(root,hogarth.alternatives);
                explorer.Select(1);

            }
            explorer.gameObject.SetActive(true);
            explorer.PoseProps();
            Fit(explorer.transform);
            return;
        }
        if (offer == DeanShopUI.Offer.Cape && hero)
        {
            if (explorer) explorer.gameObject.SetActive(false);
            Show(false);
            if (!superhero) superhero = AddCostume(normal,new[]{hero});
            superhero.Select(1);
            Fit(normal.transform);
            return;
        }
        ShowVariant(variant);
    }

    private void SetPreviewLayer(Transform root)
    {
        int layer = normal.GetComponentInChildren<SkinnedMeshRenderer>(true).gameObject.layer;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = layer;
    }

    Coroutine pending;
    void Fit(Transform root)
    {
        if(pending!=null)StopCoroutine(pending);
        SetPreviewLayer(root);
        pending=StartCoroutine(FramePose(root));
    }

    // Sample the equipped pose in turntable space. Imported skin bounds describe the
    // bind pose, and the helmet, cape and held items can be separate mesh renderers.
    System.Collections.IEnumerator FramePose(Transform root)
    {
        foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
        yield return null;
        pending=null;
        if(!root || !root.gameObject.activeInHierarchy)yield break;
        var bounds=new Bounds();
        bool first=true;
        foreach(var part in root.GetComponentsInChildren<Renderer>())
        {
            if(!part.enabled || part.forceRenderingOff)continue;
            if(part is SkinnedMeshRenderer skin)
            {
                if(!skin.sharedMesh || skin.sharedMesh.vertexCount==0)continue;
            }
            else if(!(part is MeshRenderer))continue;
            if(first){bounds=part.bounds;first=false;}
            else bounds.Encapsulate(part.bounds);
        }
        if(bounds.size.y<.01f)yield break;
        float diameter=new Vector2(bounds.size.x,bounds.size.z).magnitude;
        float scale=transform.lossyScale.y*Mathf.Min(2f/bounds.size.y,3.55f/Mathf.Max(.01f,diameter));
        root.localScale*=scale;
        root.position=(root.position-bounds.center)*scale+transform.TransformPoint(Vector3.up*.16f);
    }

    public void RotateBy(float turns)
    {
        resumeRotation = Time.unscaledTime + 3;
        transform.Rotate(0,-360f*turns,0,Space.World);
    }

    public bool Dragging { get; set; }

    private void Update()
    {
        if (Dragging || Time.unscaledTime < resumeRotation) return;
        transform.Rotate(0f, degreesPerSecond * Time.unscaledDeltaTime, 0f, Space.World);
    }
}