using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ForestChapter : MonoBehaviour
{
    public enum Phase { Exploring, Encounter, Chasing, Escaped, Failed }

    [SerializeField] private InputActionAsset controls;
    [SerializeField] private Camera forestCamera;
    [SerializeField] private GameObject hogarthPrefab;
    [SerializeField] private Texture2D forest;
    [SerializeField] private Texture2D giant;
    [SerializeField] private Texture2D frontLeft;
    [SerializeField] private Texture2D frontRight;
    [SerializeField] private Texture2D groundPrint;
    [SerializeField] private string nextScene = "Chapter02_Rockwell_3D";

    private const float TrailLength = 60f;
    private const float StartX = 3f;
    private const float EncounterX = 54f;
    private const float PlayerHeight = 1.65f;
    private const float PursuitSpeed = 5.25f;
    private static readonly Color Ink = new(.10f, .12f, .16f);
    private static readonly Color Cream = new(.98f, .89f, .70f);
    private static readonly Color Orange = new(.94f, .54f, .29f);
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int GroundedId = Animator.StringToHash("IsGrounded");

    public Phase State { get; private set; }
    public bool Grounded { get; private set; }
    public bool Paused { get; private set; }
    public Rigidbody2D PlayerBody { get; private set; }

    private InputActionAsset actions;
    private InputAction move, jump, sprint, interact, cancel;
    private CapsuleCollider2D playerCollider;
    private Animator animator;
    private Transform playerVisual, pursuer, backdrop, foreground;
    private Sprite solid, forestSprite, giantSprite, leftSprite, rightSprite, groundSprite;
    private Text objective, help, pressure;
    private Coroutine departure;
    private float cameraVelocity, jumpRequest, grace, encounterUntil, previousTimeScale;
    private int shownDistance, groundedPresentationFrames;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];

    private void Awake()
    {
        actions = Instantiate(controls);
        var playerMap = actions.FindActionMap("Player", true);
        move = playerMap.FindAction("Move", true);
        jump = playerMap.FindAction("Jump", true);
        sprint = playerMap.FindAction("Sprint", true);
        interact = playerMap.FindAction("Interact", true);
        cancel = actions.FindAction("UI/Cancel", true);
        move.Enable();
        jump.Enable();
        sprint.Enable();
        interact.Enable();
        cancel.Enable();

        BuildTrail();
        BuildPlayer();
        BuildHud();
        ResetTrail();
    }

    private void Update()
    {
        if (State != Phase.Escaped && cancel.WasPressedThisFrame())
            SetPaused(!Paused);
        if (Paused || State == Phase.Escaped)
            return;

        if (State == Phase.Failed)
        {
            if (interact.WasPressedThisFrame() || jump.WasPressedThisFrame())
                ResetTrail();
            return;
        }

        if (jump.WasPressedThisFrame())
            jumpRequest = Time.time + .13f;
    }

    private void FixedUpdate()
    {
        if (State is Phase.Failed or Phase.Escaped)
            return;

        Vector2 velocity = PlayerBody.linearVelocity;
        Grounded = velocity.y <= .1f && HasGround();
        if (Grounded)
            grace = Time.time + .09f;

        float axis = State == Phase.Encounter ? 0f : move.ReadValue<Vector2>().x;
        float speed = sprint.IsPressed() ? 8.5f : 5f;
        velocity.x = Mathf.MoveTowards(velocity.x, axis * speed, 45f * Time.fixedDeltaTime);
        if (State != Phase.Encounter && jumpRequest > Time.time && grace > Time.time)
        {
            velocity.y = 7.7f;
            jumpRequest = grace = 0f;
            Grounded = false;
        }
        PlayerBody.linearVelocity = velocity;

        if (Mathf.Abs(axis) > .05f)
            playerVisual.localRotation = Quaternion.Euler(0, axis > 0 ? 90 : -90, 0);
        if (animator)
        {
            animator.SetFloat(SpeedId, Mathf.Clamp01(Mathf.Abs(velocity.x) / 5f), .10f, Time.fixedDeltaTime);
            animator.SetBool(GroundedId, Grounded);
            animator.speed = sprint.IsPressed() && Grounded ? 1.28f : 1f;
        }

        float x = PlayerBody.position.x;
        switch (State)
        {
            case Phase.Exploring when x >= EncounterX:
                encounterUntil = Time.time + 1.05f;
                pursuer.gameObject.SetActive(true);
                SetPhase(Phase.Encounter);
                break;
            case Phase.Encounter when Time.time >= encounterUntil:
                SetPhase(Phase.Chasing);
                break;
            case Phase.Chasing:
                AdvanceChase(x);
                break;
        }
        if (PlayerBody.position.y < -4f)
            Fail();
    }

    private bool HasGround()
    {
        var filter = new ContactFilter2D { useTriggers = false };
        int count = playerCollider.Cast(Vector2.down, filter, groundHits, .10f);
        for (int i = 0; i < count; i++)
            if (groundHits[i].normal.y > .55f)
                return true;
        return false;
    }

    private void AdvanceChase(float x)
    {
        Vector3 position = pursuer.position;
        position.x -= PursuitSpeed * Time.fixedDeltaTime;
        pursuer.position = position;
        float gap = position.x - x;
        int distance = Mathf.Max(0, Mathf.CeilToInt(gap));
        if (shownDistance != distance)
        {
            shownDistance = distance;
            pressure.text = $"DISTANCE  {distance} m";
        }
        if (gap < 1.65f)
        {
            Fail();
        }
        else if (x <= StartX)
        {
            SetPhase(Phase.Escaped);
            PlayerBody.linearVelocity = Vector2.zero;
            PlayerBody.simulated = false;
            departure = StartCoroutine(LeaveForest());
        }
    }

    private IEnumerator LeaveForest()
    {
        yield return new WaitForSecondsRealtime(.8f);
        departure = null;
        if (SceneTransition.CanLoad(nextScene) && SceneTransition.TryLoad(nextScene))
            yield break;

        SetPhase(Phase.Failed);
        objective.text = "ROCKWELL IS UNAVAILABLE";
        help.text = "Press Space or E to retry the forest.";
    }

    private void Fail()
    {
        SetPhase(Phase.Failed);
        PlayerBody.linearVelocity = Vector2.zero;
        PlayerBody.simulated = false;
        if (animator) animator.SetFloat(SpeedId, 0);
    }

    private void ResetTrail()
    {
        var spawn = new Vector2(StartX, PlayerHeight * .5f + .04f);
        PlayerBody.simulated = false;
        PlayerBody.transform.position = spawn;
        PlayerBody.position = spawn;
        PlayerBody.linearVelocity = Vector2.zero;
        PlayerBody.simulated = true;
        Grounded = false;
        pursuer.position = new Vector3(60.5f, 0, 0);
        pursuer.gameObject.SetActive(false);
        cameraVelocity = jumpRequest = grace = 0f;
        SetPhase(Phase.Exploring);
        FrameCamera(true);
    }

    private void SetPhase(Phase phase)
    {
        State = phase;
        shownDistance = -1;
        pressure.text = string.Empty;
        objective.text = phase switch
        {
            Phase.Exploring => "CHAPTER ONE   /   THE ENCOUNTER",
            Phase.Encounter => "SOMETHING IS MOVING IN THE TREES",
            Phase.Chasing => "RUN LEFT   /   RETURN TO THE TRAILHEAD",
            Phase.Escaped => "TRAILHEAD REACHED   /   ROCKWELL AHEAD",
            _ => "THE GIANT CAUGHT UP"
        };
        help.text = phase switch
        {
            Phase.Exploring => "Follow the trail right   •   A / D  move   •   Space  jump   •   Shift  sprint   •   Esc  pause",
            Phase.Encounter => "Get ready to turn back.",
            Phase.Chasing => "Hold Shift to outrun the Giant. Jump the fallen branches.",
            Phase.Escaped => "Leaving the forest…",
            _ => "Space or E  retry"
        };
    }

    private void SetPaused(bool pause)
    {
        Paused = pause;
        if (pause)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            objective.text = "FOREST PAUSED";
            help.text = "Esc  resume";
        }
        else
        {
            Time.timeScale = previousTimeScale;
            SetPhase(State);
        }
    }

    private void LateUpdate()
    {
        if (!Paused) FrameCamera(false);
        if (Grounded && groundedPresentationFrames < 4 && ++groundedPresentationFrames == 4 && animator.isHuman)
        {
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (left && right)
            {
                float footHeight = Mathf.Min(left.position.y, right.position.y);
                float soleHeight = PlayerBody.transform.position.y - PlayerHeight * .5f + .07f;
                playerVisual.localPosition += Vector3.up * (soleHeight - footHeight);
            }
        }
    }

    private void FrameCamera(bool snap)
    {
        float halfWidth = forestCamera.orthographicSize * forestCamera.aspect;
        float edge = Mathf.Min(halfWidth, TrailLength * .5f);
        float target = Mathf.Clamp(PlayerBody.position.x, edge, TrailLength - edge);
        float x = snap ? target : Mathf.SmoothDamp(forestCamera.transform.position.x,
            target, ref cameraVelocity, .18f, Mathf.Infinity, Time.unscaledDeltaTime);
        x = Mathf.Clamp(x, edge, TrailLength - edge);
        forestCamera.transform.position = new Vector3(x, 3.2f, -20f);
        float height = Mathf.Max(forestCamera.orthographicSize * 2f, halfWidth * 2f / (16f / 9f)) * 1.18f;
        backdrop.localScale = Vector3.one * height;
        backdrop.position = new Vector3(x - (x - TrailLength * .5f) * .035f, 3.2f, 9f);
        foreground.position = Vector3.right * (x - TrailLength * .5f) * -.12f;
    }

    private void BuildTrail()
    {
        solid = Sprite.Create(Texture2D.whiteTexture,
            new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(.5f, .5f), Texture2D.whiteTexture.height);
        forestSprite = MakeSprite(forest, new Rect(0, 0, forest.width, forest.height), new Vector2(.5f, .5f));
        backdrop = Print("Distant Forest", forestSprite, Vector3.zero, Vector2.one, -20, new Color(.78f, .79f, .87f)).transform;
        Block("Trail", 30f, -1.35f, 60f, 2.7f, Ink);
        Print("Warm Ground Edge", solid, new Vector3(30, -.07f, 0), new Vector2(60f, .14f), -1, new Color(.64f, .41f, .28f));
        if (groundPrint)
        {
            groundSprite = MakeComicSprite(groundPrint, new Rect(45, 13, 964, 140), new Vector2(.5f, .5f));
            for (int i = 0; i < 10; i++)
            {
                var strip = Print("Printed Rocks", groundSprite, new Vector3(3 + 6 * i, -.47f, 0),
                    ComicPrintScale(groundPrint, .88f), 0, new Color(.78f, .72f, .74f));
                strip.flipX = i % 2 == 1;
            }
        }
        Block("West Boundary", -.25f, 4f, .5f, 8f, Color.clear);
        Block("East Boundary", 60.25f, 4f, .5f, 8f, Color.clear);
        Branch("Fallen Branch West", 15f, 1.4f, .58f);
        Branch("Fallen Branch East", 37f, 1.8f, .72f);
        Print("Trailhead Post", solid, new Vector3(2f, .95f, 0), new Vector2(.14f, 1.9f), -1, Ink);
        Print("Trailhead Marker", solid, new Vector3(2f, 1.76f, 0), new Vector2(.85f, .34f), -1, Orange);

        foreground = new GameObject("Foreground Trees").transform;
        foreground.SetParent(transform, false);
        leftSprite = MakeComicSprite(frontLeft, new Rect(45, 125, 277, 590), new Vector2(.5f, 0));
        rightSprite = MakeComicSprite(frontRight, new Rect(771, 85, 239, 850), new Vector2(.5f, 0));
        var shadow = new Color(.26f, .26f, .34f, .42f);
        for (int i = 0; i < 4; i++)
        {
            var tree = Print("Foreground Cutout", i % 2 == 0 ? leftSprite : rightSprite,
                new Vector3(5 + 15 * i, -3f, -2f),
                ComicPrintScale(i % 2 == 0 ? frontLeft : frontRight, 4.7f), 5, shadow);
            tree.transform.SetParent(foreground, false);
        }

        giantSprite = MakeComicSprite(giant, new Rect(67, 97, 849, 1090), new Vector2(.5f, 0));
        pursuer = Print("Iron Giant Pursuit", giantSprite, Vector3.zero, ComicPrintScale(giant, 6.4f), 2, Color.white).transform;
    }

    private void BuildPlayer()
    {
        var player = new GameObject("Hogarth 2D");
        player.transform.SetParent(transform, false);
        player.transform.localPosition = new Vector3(StartX, PlayerHeight * .5f + .04f, 0);
        PlayerBody = player.AddComponent<Rigidbody2D>();
        PlayerBody.gravityScale = 2.35f;
        PlayerBody.constraints = RigidbodyConstraints2D.FreezeRotation;
        PlayerBody.interpolation = RigidbodyInterpolation2D.Interpolate;
        PlayerBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        playerCollider = player.AddComponent<CapsuleCollider2D>();
        playerCollider.size = new Vector2(.64f, PlayerHeight);
        var model = Instantiate(hogarthPrefab, player.transform);
        model.name = "Hogarth Visual";
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))
            behaviour.enabled = false;
        foreach (var collider in model.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        animator = model.GetComponentInChildren<Animator>();
        animator.enabled = true;
        animator.applyRootMotion = false;
        var pivot = new GameObject("Presentation Pivot").transform;
        pivot.SetParent(player.transform, false);
        playerVisual = pivot;
        model.transform.SetParent(pivot, false);
        var meshes = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        Bounds bounds = meshes[0].bounds;
        foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        float scale = PlayerHeight / Mathf.Max(.1f, bounds.size.y);
        Vector3 center = bounds.center - player.transform.position;
        float bottom = bounds.min.y - player.transform.position.y;
        model.transform.localScale *= scale;
        model.transform.localPosition = new Vector3(-center.x * scale,
            -PlayerHeight * .5f - bottom * scale, -center.z * scale);
        pivot.localRotation = Quaternion.Euler(0, 90, 0);
    }

    private void BuildHud()
    {
        var hud = new GameObject("Forest HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        hud.transform.SetParent(transform, false);
        hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        var band = new GameObject("Ink Banner", typeof(RectTransform), typeof(Image));
        band.transform.SetParent(hud.transform, false);
        var rect = band.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, 1);
        rect.sizeDelta = new Vector2(0, 78);
        band.GetComponent<Image>().color = Ink;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        objective = Caption(rect, font, 25, Orange, 7);
        help = Caption(rect, font, 16, Cream, 42);
        pressure = Caption(rect, font, 18, Orange, 8);
        pressure.alignment = TextAnchor.MiddleRight;
    }

    private static Text Caption(RectTransform parent, Font font, int size, Color color, float top)
    {
        var caption = new GameObject("Lettering", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        caption.transform.SetParent(parent, false);
        var rect = caption.rectTransform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, 1);
        rect.sizeDelta = new Vector2(-36, 31);
        rect.anchoredPosition = new Vector2(0, -top);
        caption.font = font;
        caption.fontSize = size;
        caption.color = color;
        caption.alignment = TextAnchor.MiddleLeft;
        caption.raycastTarget = false;
        return caption;
    }

    private void Block(string name, float x, float y, float width, float height, Color color)
    {
        var item = Print(name, solid, new Vector3(x, y, 0), Vector2.one, -2, color);
        item.transform.localScale = new Vector3(width, height, 1);
        item.gameObject.AddComponent<BoxCollider2D>();
    }

    private void Branch(string name, float x, float width, float height)
    {
        Block(name, x, height * .5f, width, height, Color.clear);
        var bark = new Color(.31f, .21f, .20f);
        var trunk = Print(name + " Ink", solid, new Vector3(x, height * .48f, 0),
            new Vector2(width * 1.08f, height * .70f), 1, bark);
        trunk.transform.localRotation = Quaternion.Euler(0, 0, 11);
        var twig = Print(name + " Twig", solid, new Vector3(x + width * .23f, height * .65f, 0),
            new Vector2(width * .43f, height * .20f), 1, new Color(.48f, .31f, .25f));
        twig.transform.localRotation = Quaternion.Euler(0, 0, -26);
    }

    private SpriteRenderer Print(string name, Sprite sprite, Vector3 position, Vector2 scale, int order, Color color)
    {
        var art = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        art.transform.SetParent(transform, false);
        art.transform.SetLocalPositionAndRotation(position, Quaternion.identity);
        art.transform.localScale = new Vector3(scale.x, scale.y, 1);
        art.sprite = sprite;
        art.sortingOrder = order;
        art.color = color;
        return art;
    }

    private static Sprite MakeSprite(Texture2D source, Rect region, Vector2 pivot)
        => Sprite.Create(source, region, pivot, region.height, 0, SpriteMeshType.FullRect);

    // The source cutouts share a 1024 × 1536 canvas. Legacy importers may resize it to powers of two.
    private static Sprite MakeComicSprite(Texture2D source, Rect region, Vector2 pivot)
    {
        float x = source.width / 1024f;
        float y = source.height / 1536f;
        return MakeSprite(source, new Rect(region.x * x, region.y * y, region.width * x, region.height * y), pivot);
    }

    private static Vector2 ComicPrintScale(Texture2D source, float height)
        => new(height * (source.height / 1536f) / (source.width / 1024f), height);

    private void OnDestroy()
    {
        if (Paused) Time.timeScale = previousTimeScale;
        if (departure != null) StopCoroutine(departure);
        if (actions)
        {
            actions.Disable();
            Destroy(actions);
        }
        Destroy(solid);
        Destroy(forestSprite);
        Destroy(giantSprite);
        Destroy(leftSprite);
        Destroy(rightSprite);
        Destroy(groundSprite);
    }
}
