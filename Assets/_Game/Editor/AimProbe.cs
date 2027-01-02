using System.Globalization;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Tries the gentle hand on the aim: does it draw the view to an enemy, and is one free again at once?
    static class AimProbe
    {
        internal static string Do(string what)
        {
            var with = what.Split(',');
            var eye = Camera.main.transform;
            float by = with.Length > 1 ? float.Parse(with[1], CultureInfo.InvariantCulture) : 0;
            switch (with[0])
            {
                case "off":
                    var foe = Threat.Nearest(eye.position, 34);
                    if (foe == null) return "nobody to aim at";
                    var player = GameObject.FindWithTag("Player").transform;
                    player.rotation = Quaternion.LookRotation(Walker.Flat(foe.Position - eye.position)) * Quaternion.Euler(0, -by, 0);
                    break;
                case "hand": AimHelp.TestHand = new Vector2(by, 0); break;
            }
            return AimHelp.Tell(eye);
        }
    }
}
