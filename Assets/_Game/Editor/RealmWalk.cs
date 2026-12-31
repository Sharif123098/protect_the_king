using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Walks the commander along the road by himself and writes down how light, fog and trees change on the way: is there a jump? Plan word: walk from,to,metres a second,metres between two pictures (0: none).
    static class RealmWalk
    {
        static bool back;
        static float at, end, pace, every, nextShot, nextLine, windowAt, worst;
        static Vector4 was;
        static float fogWas;

        public static string Begin(string with)
        {
            var p = System.Array.ConvertAll(with.Split(','), w => float.Parse(w, System.Globalization.CultureInfo.InvariantCulture));
            at = p[0] * 2; end = p[1] * 2; pace = p[2]; every = p[3]; nextShot = nextLine = at; worst = 0; windowAt = -1; back = end < at; // the second number smaller: he turns round
            return "walks " + (end - at) + " m";
        }

        /// Puts a place where it is at home on the forest road, or takes the journey with a number. The next "leg" shows it.
        public static string Visit(string with)
        {
            if (with == "menu") { Game.ToMenu(); return "to the menu"; }
            if (with == "back") { Game.Save(King.Instance.PathIndex, 0); int was = Realms.Seed; Realms.Seed = -1; Game.Continue(); return "goes on, journey " + was + " and then " + Realms.Seed; }
            if (int.TryParse(with, out int number)) { Realms.Wish = null; Realms.Seed = number; return "journey " + number; }
            var kind = (RealmKind)System.Enum.Parse(typeof(RealmKind), with);
            Realms.Wish = kind;
            foreach (var place in Game.Places) if (place.kind == kind) return with + ", see leg Out," + place.at;
            return with + " has no home";
        }

        public static string Find(string with)
        {
            var wood = (Wood)System.Enum.Parse(typeof(Wood), with); var path = RoyalPath.Instance; var words = "";
            for (int i = 170; i < path.Count - 200; i++)
            {
                float share = Woods.ShareOf(wood, path[i]);
                if (share < 0.8f || share < Woods.ShareOf(wood, path[i - 2]) || share < Woods.ShareOf(wood, path[i + 2])) continue;
                Realms.At(path[i], out float away);
                words += " " + i + " (" + share.ToString("0.00") + (away < 200 ? ", realm in " + away.ToString("0") + " m" : "") + ")"; i += 40;
            }
            return with + ":" + words;
        }

        /// Words for the log; "picture" asks for one.
        public static string Frame()
        {
            if (pace <= 0 || RoyalPath.Instance == null || Camera.main == null) return null;
            at += (back ? -pace : pace) * Time.deltaTime;
            var man = GameObject.FindWithTag("Player").transform;
            Vector3 Along(float m) { int i = (int)(m / 2); return Vector3.Lerp(RoyalPath.Instance[i], RoyalPath.Instance[i + 1], m / 2 - i); }
            var legs = man.GetComponent<CharacterController>();
            legs.enabled = false;
            var ahead = Along(at + (back ? -14 : 14)) - Along(at); ahead.y = 0;
            man.position = Along(at) + Vector3.Cross(Vector3.up, ahead.normalized) * 0.8f + Vector3.up * 1.1f;
            man.rotation = Quaternion.Slerp(man.rotation, Quaternion.LookRotation(ahead), 1 - Mathf.Exp(-3 * Time.deltaTime));
            legs.enabled = true;
            // As the eye feels it: roots of the colours, and the fog by its logarithm. The greatest change within half a second.
            var fog = RenderSettings.fogColor; var sky = RenderSettings.ambientSkyColor;
            var now = new Vector4(Mathf.Sqrt(fog.r), Mathf.Sqrt(fog.g), Mathf.Sqrt(fog.b), Mathf.Sqrt(sky.maxColorComponent)); float thick = Mathf.Log(RenderSettings.fogDensity);
            if (windowAt < 0) { windowAt = Time.time; was = now; fogWas = thick; }
            else if (Time.time > windowAt + 0.5f)
            {
                float change = ((now - was).magnitude + Mathf.Abs(thick - fogWas) * 0.3f) / (Time.time - windowAt);
                worst = Mathf.Max(worst, change);
                windowAt = Time.time; was = now; fogWas = thick;
            }
            string words = null;
            if (back ? at <= nextLine : at >= nextLine)
            {
                nextLine += back ? -8 : 8;
                string near = Realms.At(man.position, out float off)?.Kind + " " + (off < 999 ? off.ToString("0") : "far");
                words = "  " + (at / 2).ToString("0") + ": " + near + " m, share " + Realms.Share.ToString("0.00") + ", sees " + FogWeather.VisibleDistance.ToString("0") + " m, fog " + (now * 100).ToString("0") + ", roof " + Shader.GetGlobalFloat("_PtkRoof").ToString("0.00") + ", grass " + Terrain.activeTerrain.detailObjectDistance.ToString("0")
                    + ", quickest " + (worst * 100).ToString("0.0") + " | " + Woods.Tell() + " | " + RealmPainter.Drawn;
                worst = 0;
            }
            if (back ? at <= end : at >= end) { pace = 0; return words + "\n  the walk is over"; }
            if (words != null) return words;
            if (every > 0 && (back ? at <= nextShot : at >= nextShot)) { nextShot += back ? -every : every; return "picture"; }
            return null;
        }
    }
}
