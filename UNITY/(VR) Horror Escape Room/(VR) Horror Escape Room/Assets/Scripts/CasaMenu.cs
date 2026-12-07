using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;
using System;
using System.Collections.Generic;
using System.Linq;

[DisallowMultipleComponent]
public sealed class CasaMenu : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private Texture2D logo;
    [SerializeField] private TMP_FontAsset font;
    private CasaSession session;
    private RectTransform screen, hud;
    private Canvas hudCanvas;
    private Pose entranceMenuPose;
    private TMP_Text compass, staminaLabel, crosshair;
    private Image staminaBar, edges;
    private Sprite edgeSprite;
    private float heading;
    private static readonly string[] Cardinals = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
    private bool open = true;
    private static readonly Color Ink = new(.055f, .046f, .046f, 1);
    private static readonly Color Sheet = new(.09f, .072f, .070f, 1);
    private static readonly Color Iron = new(.28f, .195f, .146f, 1);
    private static readonly Color Rust = new(.38f, .13f, .102f, 1);
    private static readonly Color Ivory = new(.93f, .86f, .74f, 1);
    private static readonly Color Muted = new(.72f, .63f, .54f, 1);

    public void Initialize(CasaSession runtime)
    {
        session = runtime;
        entranceMenuPose = new Pose(canvas.transform.position, canvas.transform.rotation);
        var hudObject = new GameObject("HUD · Brújula y resistencia", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        hudCanvas = hudObject.GetComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.WorldSpace;
        hudCanvas.sortingOrder = 20;
        hud = MakeRect(hudObject.transform, "Indicadores", Vector2.zero, Vector2.zero);
        SetStretch(hud);
        compass = Text(hud, "", new Vector2(220, 40), Vector2.zero, 24, TextAlignmentOptions.Right);
        compass.rectTransform.anchorMin = compass.rectTransform.anchorMax = Vector2.one;
        compass.rectTransform.pivot = Vector2.one;
        compass.rectTransform.anchoredPosition = new Vector2(-30, -24);
        staminaLabel = Text(hud, "RESISTENCIA", new Vector2(185, 26), Vector2.zero, 16, TextAlignmentOptions.Left);
        staminaLabel.rectTransform.anchorMin = staminaLabel.rectTransform.anchorMax = Vector2.zero;
        staminaLabel.rectTransform.pivot = Vector2.zero;
        staminaLabel.rectTransform.anchoredPosition = new Vector2(28, 32);
        var track = Graphic(hud, "Resistencia", new Vector2(182, 6), Vector2.zero, Iron);
        track.rectTransform.anchorMin = track.rectTransform.anchorMax = Vector2.zero;
        track.rectTransform.pivot = Vector2.zero;
        track.rectTransform.anchoredPosition = new Vector2(30, 26);
        staminaBar = Graphic(track.transform, "Nivel", new Vector2(182, 6), Vector2.zero, Ivory);
        SetStretch(staminaBar.rectTransform);
        staminaBar.type = Image.Type.Filled;
        staminaBar.fillMethod = Image.FillMethod.Horizontal;
        crosshair = Text(hud, "·", new Vector2(34, 34), Vector2.zero, 35, TextAlignmentOptions.Center);
        edges = Graphic(hud, "Efecto configurable", Vector2.zero, Vector2.zero, Color.clear);
        SetStretch(edges.rectTransform);
        edges.transform.SetAsFirstSibling();
        edgeSprite = CreateEdgeSprite();
        edges.sprite = edgeSprite;
        SetOpen(true);
    }

    private void OnDestroy()
    {
        if (hudCanvas) Destroy(hudCanvas.gameObject);
        if (edgeSprite)
        {
            Destroy(edgeSprite.texture);
            Destroy(edgeSprite);
        }
    }

    private void LateUpdate()
    {
        if (!session) return;
        var direction = session.View.transform.forward;
        float angle = Mathf.Repeat(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 360);
        heading = Mathf.LerpAngle(heading, angle, 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime));
        int sector = Mathf.RoundToInt(Mathf.Repeat(heading, 360) / 45) % 8;
        compass.text = $"{Cardinals[sector]}   {Mathf.RoundToInt(Mathf.Repeat(heading, 360)) % 360:000}°";
        bool playing = !open && session.Phase != CasaEscapeFlow.Phase.Finished;
        compass.gameObject.SetActive(playing && session.Settings.compass && (!session.IsVr || session.Settings.vrCompass));
        staminaLabel.gameObject.SetActive(playing && !session.IsVr);
        staminaBar.transform.parent.gameObject.SetActive(playing && !session.IsVr);
        crosshair.gameObject.SetActive(playing && !session.IsVr);
        staminaBar.rectTransform.anchorMax = new Vector2(session.Desktop.Stamina, 1);
        staminaBar.color = session.Desktop.Sprinting ? new Color(.86f, .44f, .23f) : Ivory;
        float alpha = playing ? session.IsVr ? session.VrComfortStrength :
            session.Desktop.Sprinting ? session.Settings.sprintEffect * .55f : 0 : 0;
        edges.color = new Color(.13f, .035f, .028f, alpha);
        var view = session.View.transform;
        hudCanvas.transform.SetPositionAndRotation(view.TransformPoint(0, 0, 1.5f), view.rotation);
    }

    public void SetOpen(bool show)
    {
        if (!session) return;
        open = show;
        canvas.gameObject.SetActive(show);
        ConfigureCanvases();
        if (!show) return;

        if (session.Phase == CasaEscapeFlow.Phase.WaitingToStart)
            canvas.transform.SetPositionAndRotation(entranceMenuPose.position, entranceMenuPose.rotation);
        else
        {
            var view = session.View.transform;
            canvas.transform.SetPositionAndRotation(view.TransformPoint(0, 0, 2.25f), view.rotation);
        }
        ShowMain();
    }

    private void ConfigureCanvases()
    {
        Configure(canvas, false);
        Configure(hudCanvas, true);
    }

    private void Configure(Canvas target, bool isHud)
    {
        var rect = (RectTransform)target.transform;
        target.renderMode = RenderMode.WorldSpace;
        target.worldCamera = session.View;
        rect.sizeDelta = new Vector2(1120, 720);
        rect.localScale = Vector3.one * (isHud ? .0016f : .0025f);
        if (!isHud)
        {
            target.GetComponent<GraphicRaycaster>().enabled = !session.IsVr || !session.XrReady;
            target.GetComponent<TrackedDeviceGraphicRaycaster>().enabled = session.IsVr;
        }
    }
    private void Frame(string title, string subtitle = null)
    {
        if (screen)
        {
            screen.gameObject.SetActive(false);
            Destroy(screen.gameObject);
        }
        screen = MakeRect(canvas.transform, "Panel", new Vector2(1000, 662), Vector2.zero);
        var plate = Graphic(screen, "Marco", new Vector2(1000, 662), Vector2.zero, Iron);
        var slate = Graphic(plate.transform, "Fondo", new Vector2(994, 656), Vector2.zero, Ink);
        var inset = Graphic(slate.transform, "Superficie", new Vector2(954, 618), Vector2.zero, Sheet);
        Graphic(inset.transform, "Filete", new Vector2(954, 2), new Vector2(0, 308), Rust);
        foreach (float x in new[] { -485f, 485f })
            foreach (float y in new[] { -315f, 315f })
                Graphic(screen, "Remache", new Vector2(8, 8), new Vector2(x, y), new Color(.55f, .43f, .31f));
        if (!string.IsNullOrEmpty(title))
            Text(screen, title, new Vector2(875, 55), new Vector2(0, 261), 36, TextAlignmentOptions.Left);
        if (!string.IsNullOrEmpty(subtitle))
            Text(screen, subtitle, new Vector2(875, 38), new Vector2(0, 215), 19, TextAlignmentOptions.Left).color = Muted;
    }

    public void ShowMain()
    {
        Frame(null);
        Graphic(screen, "Separador", new Vector2(1, 494), new Vector2(12, 0), Iron);
        if (logo)
        {
            var art = MakeRect(screen, "Logotipo", new Vector2(430, 430 * logo.height / (float)logo.width), new Vector2(-236, 20));
            var image = art.gameObject.AddComponent<RawImage>();
            image.texture = logo;
            image.raycastTarget = false;
        }
        var buttons = new (string, Action)[]
        {
            ("INICIAR PARTIDA", session.StartFresh), ("CONTINUAR", session.Continue),
            ("OPCIONES", () => ShowOptions(0)), ("CONTROLES", ShowControls),
            ("CAMBIAR ESTILO DE JUEGO", ShowModes), ("SALIR", ShowQuit)
        };
        bool canContinue = session.CanContinue ||
            session.Phase is not (CasaEscapeFlow.Phase.WaitingToStart or CasaEscapeFlow.Phase.Finished);
        for (int i = 0; i < buttons.Length; i++)
            Button(screen, buttons[i].Item1, new Vector2(250, 188 - 72 * i), new Vector2(390, 55),
                buttons[i].Item2, i == 0, (i != 0 || session.CanStart) && (i != 1 || canContinue && session.CanStart));
        string mode = session.IsVr ? "MODO VR" : "TECLADO Y RATÓN";
        if (session.IsVr && !session.XrReady && !string.IsNullOrEmpty(session.ModeMessage))
            Text(screen, session.ModeMessage, new Vector2(405, 62), new Vector2(-236, -178), 18,
                TextAlignmentOptions.Center).color = Muted;
        Text(screen, mode, new Vector2(420, 40), new Vector2(-236, -246), 19,
            TextAlignmentOptions.Center).color = Muted;
    }

    public void ShowModes()
    {
        ConfigureCanvases();
        Frame("ESTILO DE JUEGO", session.ModeMessage);
        Button(screen, "MODO VR", new Vector2(-231, 30), new Vector2(402, 84),
            () => session.RequestMode(true), session.IsVr);
        Button(screen, "MODO TECLADO Y RATÓN", new Vector2(231, 30), new Vector2(402, 84),
            () => session.RequestMode(false), !session.IsVr);
        Text(screen, "Visor OpenXR y mandos compatibles", new Vector2(390, 64),
            new Vector2(-231, -55), 21, TextAlignmentOptions.Center).color = Muted;
        Text(screen, "Primera persona, ratón y esprint", new Vector2(390, 64),
            new Vector2(231, -55), 21, TextAlignmentOptions.Center).color = Muted;
        Back();
    }

    private void ShowQuit()
    {
        Frame("SALIR");
        Text(screen, "¿Cerrar el juego?", new Vector2(750, 75), new Vector2(0, 60), 38, TextAlignmentOptions.Center);
        Button(screen, "SALIR", new Vector2(0, -55), new Vector2(300, 58), Application.Quit, true);
        Back();
    }

    private void ShowOptions(int page)
    {
        Frame("OPCIONES");
        var categories = new[] { "AUDIO Y VÍDEO", "ESCRITORIO", "REALIDAD VIRTUAL" };
        for (int i = 0; i < categories.Length; i++)
        {
            int p = i;
            Button(screen, categories[i], new Vector2(-297 + i * 297, 199), new Vector2(278, 45),
                () => ShowOptions(p), i == page);
        }

        var s = session.Settings;
        int n = 0;
        void Value(string label, float value, float min, float max, float step, Action<float> write)
        {
            float y = 124 - 39 * n++;
            Text(screen, label, new Vector2(400, 36), new Vector2(-235, y), 20, TextAlignmentOptions.Left);
            var number = Text(screen, value.ToString("0.##"), new Vector2(142, 36), new Vector2(328, y), 20, TextAlignmentOptions.Center);
            float current = value;
            void Adjust(float change)
            {
                current = Mathf.Clamp(Mathf.Round((current + change) / step) * step, min, max);
                number.text = current.ToString("0.##");
                write(current);
                session.SaveOptions();
            }
            Button(screen, "−", new Vector2(205, y), new Vector2(50, 33), () => Adjust(-step));
            Button(screen, "+", new Vector2(439, y), new Vector2(50, 33), () => Adjust(step));
        }
        void Choice(string label, string value, Action action)
        {
            float y = 124 - 39 * n++;
            Text(screen, label, new Vector2(480, 36), new Vector2(-195, y), 20, TextAlignmentOptions.Left);
            Button(screen, value, new Vector2(322, y), new Vector2(280, 33), () => { action(); ShowOptions(page); });
        }
        string Yes(bool value) => value ? "SÍ" : "NO";
        void Toggle(string label, bool value, Action toggle, bool display = false)
            => Choice(label, Yes(value), () => { toggle(); session.SaveOptions(display); });

        if (page == 0)
        {
            Value("Volumen general", s.master, 0, 1, .05f, v => s.master = v);
            Value("Música y ambiente", s.music, 0, 1, .05f, v => s.music = v);
            Value("Efectos", s.effects, 0, 1, .05f, v => s.effects = v);
            Value("Brillo ambiental", s.brightness, .4f, 2, .1f, v => s.brightness = v);
            int quality = QualitySettings.GetQualityLevel();
            Choice("Calidad gráfica", QualitySettings.names[quality], () =>
            {
                s.quality = (quality + 1) % QualitySettings.names.Length;
                session.SaveOptions();
            });
            Toggle("Sombras", s.shadows, () => s.shadows = !s.shadows);
            int aa = QualitySettings.antiAliasing;
            Choice("Antialiasing", aa == 0 ? "DESACTIVADO" : aa + "× MSAA", () =>
            {
                s.aa = aa switch { 0 => 2, 2 => 4, 4 => 8, _ => 0 };
                session.SaveOptions();
            });
        }
        else if (page == 1)
        {
            Value("Marcha (unidades/s)", s.desktopSpeed, 5, 28, .5f, v => s.desktopSpeed = v);
            Value("Sensibilidad del ratón", s.sensitivity, .025f, .5f, .025f, v => s.sensitivity = v);
            Value("Multiplicador de esprint", s.sprintMultiplier, 1, 2, .1f, v => s.sprintMultiplier = v);
            Value("Duración de esprint (s)", s.sprintSeconds, 1, 12, 1, v => s.sprintSeconds = v);
            Value("Recuperación (s)", s.recovery, 1, 16, 1, v => s.recovery = v);
            Value("Efecto visual de esprint", s.sprintEffect, 0, 1, .1f, v => s.sprintEffect = v);
            Toggle("Mostrar brújula", s.compass, () => s.compass = !s.compass);
            if (!session.IsVr)
            {
                Choice("Resolución de escritorio", s.width > 0 ? $"{s.width} × {s.height}" : "ACTUAL", CycleResolution);
                Toggle("Pantalla completa", s.fullscreen, () =>
                {
                    if (s.width == 0) { s.width = Screen.width; s.height = Screen.height; }
                    s.fullscreen = !s.fullscreen;
                }, true);
            }
        }
        else
        {
            Value("Marcha VR (unidades/s)", s.vrSpeed, 2, 14, .5f, v => s.vrSpeed = v);
            Choice("Giro", s.smoothTurn ? "CONTINUO" : "POR SALTOS", () =>
            {
                s.smoothTurn = !s.smoothTurn;
                session.SaveOptions();
            });
            Value(s.smoothTurn ? "Velocidad de giro (°/s)" : "Paso de giro (ajuste × 0,5)", s.turnSpeed, 30, 120, 10, v => s.turnSpeed = v);
            Toggle("Movimiento con stick", s.vrWalk, () => s.vrWalk = !s.vrWalk);
            Toggle("Permitir teletransporte", s.teleport, () => s.teleport = !s.teleport);
            Toggle("Viñeta de confort", s.comfort, () => s.comfort = !s.comfort);
            Toggle("Mostrar brújula en VR", s.vrCompass, () => s.vrCompass = !s.vrCompass);
            Choice("Visual de control", s.handModels ? "MANOS" : "MANDOS", () =>
            {
                s.handModels = !s.handModels;
                session.SaveOptions();
            });
            if (session.IsVr && session.HasHardware)
                Value("Escala de renderizado XR", s.vrScale, .65f, 1.35f, .05f, v => s.vrScale = v);
        }
        Back(new Vector2(-345, -275));
    }

    private void CycleResolution()
    {
        var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct().ToList();
        if (sizes.Count == 0)
            sizes.AddRange(new[] { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080) });
        var s = session.Settings;
        var current = new Vector2Int(s.width, s.height);
        var next = sizes[(sizes.IndexOf(current) + 1) % sizes.Count];
        s.width = next.x;
        s.height = next.y;
        session.SaveOptions(true);
    }

    private void ShowControls()
    {
        Frame("CONTROLES");
        Text(screen, "TECLADO Y RATÓN", new Vector2(420, 40), new Vector2(-234, 187), 24, TextAlignmentOptions.Left);
        Text(screen, "MANDOS VR", new Vector2(420, 40), new Vector2(234, 187), 24, TextAlignmentOptions.Left);
        Text(screen, $"WASD  ·  Mover\nRatón  ·  Mirar\n{session.Desktop.InteractionBinding}  ·  Interactuar\n{session.Desktop.SprintBinding}  ·  Esprintar\nEsc  ·  Pausa y menú",
            new Vector2(420, 219), new Vector2(-234, 48), 21, TextAlignmentOptions.TopLeft);
        Text(screen, "Stick izquierdo  ·  Mover\nStick derecho  ·  Girar / apuntar teletransporte\nGrip  ·  Agarrar, seleccionar o cancelar teletransporte\nGatillo  ·  Activar o pulsar UI\nMenú izquierdo / botón secundario derecho  ·  Pausa",
            new Vector2(420, 239), new Vector2(234, 38), 20, TextAlignmentOptions.TopLeft);
        Text(screen, "Las manos visuales siguen los mandos. El seguimiento de dedos requiere un perfil de manos compatible. Cambia de modo en ESTILO DE JUEGO.",
            new Vector2(420, 116), new Vector2(234, -150), 19, TextAlignmentOptions.TopLeft).color = Muted;
        if (!session.IsVr)
        {
            Button(screen, "REASIGNAR INTERACCIÓN", new Vector2(-239, -109), new Vector2(350, 45), () => CaptureBinding(false));
            Button(screen, "REASIGNAR ESPRINT", new Vector2(-239, -171), new Vector2(350, 45), () => CaptureBinding(true));
        }
        Back();
    }

    private void CaptureBinding(bool sprint)
    {
        Frame("REASIGNAR", "Pulsa el nuevo control. Esc cancela.");
        session.Desktop.Rebind(sprint, ShowControls);
    }

    private void Back(Vector2? pos = null) =>
        Button(screen, "VOLVER", pos ?? new Vector2(-344, -266), new Vector2(189, 43), ShowMain);

    private Button Button(Transform parent, string label, Vector2 localPosition, Vector2 size,
        Action clicked, bool primary = false, bool interactable = true)
    {
        var g = Graphic(parent, label, size, localPosition, primary ? Rust : Iron);
        g.raycastTarget = true;
        var b = g.gameObject.AddComponent<Button>();
        b.targetGraphic = g;
        var colors = b.colors;
        colors.highlightedColor = new Color(1f, .8f, .64f);
        colors.pressedColor = new Color(.7f, .57f, .48f);
        colors.disabledColor = new Color(.53f, .48f, .46f, .62f);
        b.colors = colors;
        b.interactable = interactable;
        b.onClick.AddListener(() => clicked());
        Text(g.transform, label, size - new Vector2(10, 4), Vector2.zero,
            size.y >= 52 ? 23 : 18, TextAlignmentOptions.Center);
        return b;
    }

    private TMP_Text Text(Transform parent, string label, Vector2 size, Vector2 position, float pointSize,
        TextAlignmentOptions alignment)
    {
        var rect = MakeRect(parent, "Texto", size, position);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font) text.font = font;
        text.text = label;
        text.alignment = alignment;
        text.fontSize = pointSize;
        text.lineSpacing = 9;
        text.color = Ivory;
        text.raycastTarget = false;
        return text;
    }

    private static Image Graphic(Transform parent, string name, Vector2 size, Vector2 position, Color color)
    {
        var rect = MakeRect(parent, name, size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform MakeRect(Transform parent, string name, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static void SetStretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Sprite CreateEdgeSprite()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2(x / (size - 1f) - .5f, y / (size - 1f) - .5f).magnitude;
                pixels[y * size + x] = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .60f, radius)));
            }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
    }
}

