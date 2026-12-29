using UnityEngine;

[DefaultExecutionOrder(-50)]
public class WeaponWheel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private readonly string[] labels = { "SIN ARMA", "PISTOLA", "RIFLE" };
    private readonly Vector2[] directions = {
        Vector2.up, new Vector2(-0.866f, -0.5f), new Vector2(0.866f, -0.5f)
    };
    private GameManager manager;
    private InputManager inputManager;
    private int selected;
    private bool open;
    private CursorLockMode previousLock;
    private bool previousVisibility;

    public void Bind(GameManager owner)
    {
        manager = owner;
        inputManager = GetComponent<InputManager>();
    }

    private void Update()
    {
        if (manager == null) return;
        if (Time.timeScale == 0f)
        {
            Close(false, false);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            open = IsOpen = true;
            selected = manager.EquippedSlot + 1;
            previousLock = Cursor.lockState;
            previousVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            inputManager?.ClearGameplayActions();
        }

        if (!open) return;
        if (inputManager != null) inputManager.changeRifleInput = false;
        Vector2 direction = (Vector2)Input.mousePosition - new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        if (direction.sqrMagnitude > 55f * 55f)
        {
            float best = float.NegativeInfinity;
            for (int i = 0; i < directions.Length; i++)
            {
                if (!manager.HasSlot(i - 1)) continue;
                float alignment = Vector2.Dot(direction, directions[i]);
                if (alignment <= best) continue;
                best = alignment;
                selected = i;
            }
        }

        if (Input.GetKeyUp(KeyCode.Tab)) Close(true, true);
    }

    private void OnDisable() => Close(false, Time.timeScale > 0f);

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) Close(false, Time.timeScale > 0f);
    }

    private void Close(bool equip, bool restoreCursor)
    {
        if (!open) return;
        open = IsOpen = false;
        if (equip) manager.EquipSlot(selected - 1);
        inputManager?.ClearGameplayActions();
        if (!restoreCursor) return;
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisibility;
    }

    private void OnGUI()
    {
        if (!open || Event.current.type != EventType.Repaint) return;
        float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 640f);
        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        GUI.color = new Color(0.04f, 0.065f, 0.09f, 0.83f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.Max(14, Mathf.RoundToInt(21 * scale))
        };
        style.normal.textColor = Color.white;
        GUI.color = Color.white;
        GUI.Label(new Rect(center.x - 100, center.y - 20, 200, 40), "ARMAS", style);
        for (int i = 0; i < labels.Length; i++)
        {
            Vector2 point = center + new Vector2(directions[i].x, -directions[i].y) * (152 * scale);
            var card = new Rect(point.x - 82 * scale, point.y - 28 * scale, 164 * scale, 56 * scale);
            GUI.color = i == selected ? new Color32(246, 191, 102, 255) : new Color32(43, 62, 75, 255);
            if (!manager.HasSlot(i - 1)) GUI.color = new Color32(34, 41, 47, 150);
            GUI.DrawTexture(card, Texture2D.whiteTexture);
            style.normal.textColor = i == selected ? new Color32(14, 23, 30, 255) : Color.white;
            GUI.color = Color.white;
            GUI.Label(card, labels[i], style);
        }
    }
}