using UnityEditor;

namespace ProtectTheKing.EditorTools
{
    /// Shows the buttons of the phone while playing in the Editor; the mouse is the finger.
    static class TouchMenu
    {
        const string Path = "Tools/Protect the King/Play with Touch Buttons";
        [MenuItem(Path)] static void Toggle() => SessionState.SetBool("ptk.touch", !SessionState.GetBool("ptk.touch", false));
        [MenuItem(Path, true)] static bool Check() { Menu.SetChecked(Path, SessionState.GetBool("ptk.touch", false)); return !EditorApplication.isPlaying; }
        [BridgeCommand("touchon")] static string On() { SessionState.SetBool("ptk.touch", true); return "touch buttons on"; }
        [BridgeCommand("touchoff")] static string Off() { SessionState.SetBool("ptk.touch", false); return "touch buttons off"; }
    }
}
