using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProtectTheKing
{
    /// Puts on what the player has chosen in the shop: lacquer of the carriage, uniforms, coloured fire. All figures share one small picture of colours,
    /// so another colour is only another picture of 64 dots: nothing is drawn more often than before.
    static class Paints
    {
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static readonly Dictionary<Color, Mesh> flames = new Dictionary<Color, Mesh>();
        static Material plain; // the figures' own
        static readonly List<Renderer> found = new List<Renderer>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { made.Clear(); flames.Clear(); plain = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            Purse.Changed -= Dress;
            Purse.Changed += Dress;
            Dress();
        }

        static void OnScene(Scene scene, LoadSceneMode how) { dressed = false; Dress(); }

        static bool dressed; // something in this scene wears other colours than its own

        static Transform shown; // the body of the carriage in the menu, where no Cart moves it
        static Transform Shown()
        {
            if (shown != null) return shown;
            foreach (var mesh in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (mesh.sharedMesh != null && mesh.sharedMesh.name == "Cart") return shown = mesh.transform;
            return null;
        }

        /// Everything that is there now. Costs nothing while the player wears what he had from the beginning.
        internal static void Dress()
        {
            var paint = Purse.Worn(Shelf.Paint);
            var coat = Purse.Worn(Shelf.Coats);
            bool other = paint.Number > 0 || coat.Number > 0 || Purse.Worn(Shelf.Lamps).Number > 0;
            var cart = Cart.Instance;
            if (cart != null) cart.Dress();
            else if (Shown() != null) { CartFittings.On(shown).Dress(); Pull(); Shine(shown); }
            if (other || dressed)
            {
                dressed = other;
                foreach (var figure in Object.FindObjectsByType<Figure>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (figure.GetComponent<Guard>() != null || figure.GetComponent<Sentry>() != null || figure.GetComponent<MenuMan>() != null) Wear(figure.transform, coat);
                if (cart != null) Wear(cart.transform, null);
                else if (shown != null) Wear(shown.root, null);
            }
            foreach (var light in CarriedLight.All) light.Kindle();
        }

        /// coat null: the carriage.
        static void Wear(Transform who, Goods coat)
        {
            found.Clear();
            who.GetComponentsInChildren(true, found);
            foreach (var one in found)
            {
                var now = one.sharedMaterial;
                if (now == null || coat == null && !(one is MeshRenderer) || one.name == "Iron" || one is ParticleSystemRenderer) continue;
                if (now != plain && !Ours(now)) { if (plain == null && now.name == "Figure") plain = now; else continue; }
                one.sharedMaterial = coat != null ? Coat(plain, coat) : Lacquer(plain);
            }
            found.Clear();
        }

        static bool Ours(Material one) { foreach (var m in made.Values) if (m == one) return true; return false; }

        /// What stands before the carriage in the menu: its horses or the engine, and the coachman where he belongs then.
        static void Pull()
        {
            int number = Purse.Worn(Shelf.Pull).Number;
            bool steams = number > 0;
            if (!steams && !shown.TryGetComponent<Engine>(out _)) return;
            var engine = Engine.On(shown);
            if (engine.There == steams) { engine.Show(number); return; }
            engine.Show(number);
            foreach (var horse in shown.parent.GetComponentsInChildren<Horse>(true)) horse.gameObject.SetActive(!engine.There);
            foreach (Transform one in shown.parent) if (one.TryGetComponent<Figure>(out var man)) { man.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity); Engine.Seat(man); }
        }

        /// The lamps of the carriage in the menu.
        static void Shine(Transform root)
        {
            foreach (var lamp in root.parent.GetComponentsInChildren<Light>(true))
            {
                Cart.Kindle(lamp, 4);
                if (root.TryGetComponent<Engine>(out var engine)) engine.Carry(lamp, Purse.Worn(Shelf.Front).Number > 0);
            }
            var night = Object.FindFirstObjectByType<NightLights>();
            if (night != null && night.enabled) { night.enabled = false; night.enabled = true; } // it draws their glow in the fog
        }

        // ---- Materials

        /// The carriage: lacquer, trimmings and the flames in its lamps.
        internal static Material Lacquer(Material figure)
        {
            var paint = Purse.Worn(Shelf.Paint);
            var lamps = Purse.Worn(Shelf.Lamps);
            if (paint.Number == 0 && lamps.Number == 0 || figure == null) return figure;
            string key = paint.Id + "+" + lamps.Id;
            if (made.TryGetValue(key, out var mine) && mine != null) return mine;
            var picture = Copy(figure);
            if (picture == null) return figure;
            if (paint.Number > 0)
            {
                Ink(picture, ProtectTheKing.Ink.DeepRed, paint.Main);
                Ink(picture, ProtectTheKing.Ink.Crimson, Color.Lerp(paint.Main * 1.5f, paint.Main, 0.2f));
                Ink(picture, ProtectTheKing.Ink.Gold, paint.Second);
            }
            if (lamps.Number > 0) Ink(picture, ProtectTheKing.Ink.EmberGlow, lamps.Glow);
            return made[key] = Made(figure, picture, "Carriage " + key);
        }

        /// For the men, and the sleeves of the commander.
        internal static Material Coat(Material from, Goods coat = null)
        {
            coat ??= Purse.Worn(Shelf.Coats);
            if (coat.Number == 0 || from == null) return from;
            string key = coat.Id + "+" + from.shader.name;
            if (made.TryGetValue(key, out var mine) && mine != null) return mine;
            var picture = Copy(from);
            if (picture == null) return from;
            Ink(picture, ProtectTheKing.Ink.Blue, Color.Lerp(coat.Main, Color.white, 0.06f));
            Ink(picture, ProtectTheKing.Ink.DeepBlue, coat.Main * 0.62f);
            return made[key] = Made(from, picture, "Coat " + coat.Id);
        }

        static Material Made(Material from, Texture2D picture, string name)
        {
            picture.Apply(false, true);
            var one = new Material(from) { name = name, hideFlags = HideFlags.DontSave };
            one.SetTexture("_BaseMap", picture);
            if (one.HasProperty("_EmissionMap")) one.SetTexture("_EmissionMap", picture);
            return one;
        }

        static Texture2D Copy(Material from)
        {
            if (!(from.GetTexture("_BaseMap") is Texture2D old) || !old.isReadable) return null;
            var picture = new Texture2D(old.width, old.height, TextureFormat.RGBA32, false) { name = old.name + " Dyed", filterMode = old.filterMode, wrapMode = old.wrapMode, hideFlags = HideFlags.DontSave };
            picture.SetPixels32(old.GetPixels32());
            return picture;
        }

        /// One column of the picture anew, shaded as Figure.PaintPalette does it.
        static void Ink(Texture2D picture, Ink ink, Color tone)
        {
            int left = (int)ink % Shape.Across * Shape.CellWide, low = (int)ink / Shape.Across * Shape.CellHigh;
            for (int y = 0; y < Shape.CellHigh; y++)
            {
                float shade = y / (Shape.CellHigh - 1f);
                Color c = tone;
                if (shade < 0.65f) { float k = shade / 0.65f; c *= Color.Lerp(new Color(0.2f, 0.21f, 0.27f), Color.white, k * (0.55f + 0.45f * k)); }
                else c = Color.Lerp(c, c * 1.25f + new Color(0.05f, 0.05f, 0.05f), (shade - 0.65f) / 0.35f);
                c.a = 1;
                for (int x = 0; x < Shape.CellWide; x++) picture.SetPixel(left + x, low + y, c);
            }
        }

        // ---- Fire

        static readonly Color[] feast = { new Color(1, 0.53f, 0.2f), new Color(0.25f, 0.62f, 1), new Color(0.3f, 1, 0.42f), new Color(1, 0.25f, 0.3f), new Color(0.72f, 0.35f, 1), new Color(1, 0.85f, 0.35f) };

        /// The colour of a torch. which: his number among the torchbearers.
        internal static Color Fire(int which)
        {
            var ware = Purse.Worn(Shelf.Torches);
            return ware.Mixed ? feast[which % feast.Length] : ware.Glow;
        }

        /// One of the colours of the festival fire.
        internal const int Feasts = 6;
        internal static Color Feast(int which) => feast[which % feast.Length];

        static Material clear;
        /// Glow that leaves colours as they are. One for all dyed flames.
        internal static Material Clear { get { if (clear == null) { clear = OrderMarker.GlowMaterial(Color.white); clear.hideFlags = HideFlags.DontSave; } return clear; } }

        /// The usual flame in another colour: white where it is hottest.
        internal static Mesh Flame(Mesh usual, Color glow)
        {
            if (flames.TryGetValue(glow, out var mesh) && mesh != null) return mesh;
            if (usual == null || !usual.isReadable) return usual;
            mesh = Object.Instantiate(usual);
            mesh.name = usual.name;
            mesh.hideFlags = HideFlags.DontSave;
            var tints = mesh.colors32;
            for (int i = 0; i < tints.Length; i++)
            {
                float white = tints[i].b / 255f; // the usual one has little blue where it is only orange
                var c = Color.Lerp(glow, Color.white, white * 0.85f);
                c.a = tints[i].a / 255f;
                tints[i] = c;
            }
            mesh.colors32 = tints;
            return flames[glow] = mesh;
        }
    }
}
