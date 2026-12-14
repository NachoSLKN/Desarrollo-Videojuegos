using System.Linq;
using UnityEngine.InputSystem;

public static class GameControls
{
    public const Key Timelapse = Key.T;
    public static bool PausePressed => Keyboard.current is { } keys &&
        (keys.escapeKey.wasPressedThisFrame || keys.pKey.wasPressedThisFrame);

    public const string SelfDestruct = "<Keyboard>/f8";
    public const string TestDamage = "<Keyboard>/f7";
    public const string RecoveryNext = "<Keyboard>/tab";
    public const string RecoveryDock = "<Keyboard>/e";

    public static string Binding(InputActionAsset asset, string action, string fallback)
    {
        var binding = asset ? asset.FindAction(action) : null;
        if (binding == null) return fallback;
        var labels = binding.bindings
            .Select((item, index) => (item, index))
            .Where(entry => entry.item.effectivePath.StartsWith("<Keyboard>") ||
                            entry.item.effectivePath.StartsWith("<Mouse>"))
            .Select(entry => binding.GetBindingDisplayString(entry.index,
                InputBinding.DisplayStringOptions.DontIncludeInteractions |
                InputBinding.DisplayStringOptions.DontOmitDevice));
        string display = string.Join(" / ", labels);
        return display.Length == 0 ? fallback : display.Replace(" [Keyboard]", "");
    }

    public static string[] Sections(InputActionAsset asset) => new[]
    {
        "SEA PROLOGUE\nW / S or Up / Down     Throttle and reverse\nA / D or Left / Right     Steer\nMouse     Orbit   /   Middle click     Recenter\nEsc / P     Pause or resume",
        "COMIC MENU\nArrows / WASD     Select\nEnter / left click     Open\nEsc     Back\nWheel / Page Up and Down     Scroll Controls",
        $"HOGARTH  /  FOREST\nA / D or Left / Right     Follow the road\n{Binding(asset, "Player/Jump", "Space")}     Jump\n{Binding(asset, "Player/Sprint", "Left Shift")}     Sprint\n{Binding(asset, "Player/Interact", "E")}     Tap to cut power\nL     Flashlight\nE / Space     Retry chase\nEsc / P     Pause",
        $"ROCKWELL  /  BOTH CHARACTERS\nWASD / arrows     Move\n{Binding(asset, "Player/Interact", "E")}     Interact / lift or release Hogarth\n{Binding(asset, "Player/SwitchCharacter", "Tab")}     Switch character\n{Binding(asset, "Player/Outfit", "K")}     Cycle active outfit\nCompass     Always visible\nMouse     Orbit\nWheel     Zoom\nEsc / P     Pause or resume",
        $"HOGARTH  /  ROCKWELL\n{Binding(asset, "Player/Jump", "Space")}     Jump / jump off Giant\n{Binding(asset, "Player/Sprint", "Left Shift")}     Sprint\nE     Climb / dismount\n{Binding(asset, "Player/Flashlight", "L")}     Explorer flashlight",
        "IRON GIANT  /  GROUND\nWASD     Move\nLeft Shift     Sprint\nLeft click     Punch\nG     Grab car or tank / throw toward view\nE     Lift or release Hogarth\nTab     Change character",
        "IRON GIANT  /  WAR MODE\nQ     Lock on / toggle War arm\nHold right mouse     Aim equipped arms\nLeft click / C     Fire equipped arm\nBoth arms     Alternate plasma and missiles\nV     Eye beam when unlocked",
        "IRON GIANT  /  FLIGHT\nLeg upgrade     Unlock flight at Dean's\nF     Take off or land\nWASD     Fly\nSpace     Ascend\nLeft Ctrl     Descend",
        $"CINEMATICS\n{Timelapse}     Day / night in Rockwell\nN     Rockwell alternate trigger\nEsc     Skip Rockwell cinematic",
        "ROCKWELL  /  REASSEMBLY\nWASD     Drive recovery part\nTab     Change part\nE     Dock at assembly site"
    };
}
