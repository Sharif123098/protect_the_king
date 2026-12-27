using UnityEngine;

namespace ProtectTheKing
{
    /// The very first scene. It is nearly empty, so that it is there at once, and opens the way to the main menu behind the loading screen.
    public sealed class StartScreen : MonoBehaviour
    {
        void Start()
        {
            if (Application.isMobilePlatform) Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Curtain.Load(Game.Menu, "Protect the King", "A king, a handful of men, and a road that nobody travels by night.");
        }
    }
}
