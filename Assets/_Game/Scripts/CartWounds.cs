using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// What the walls of the carriage bear. As long as the cabin holds, nobody inside is hurt: every blow at the king goes into wood and glass, and one sees it there.
    /// Windows crack and burst, the walls get gouges, dents and holes, it hangs to one side, and its lamp falters. When the cabin is broken open, he is in danger himself.
    /// At a resting place the men patch it up.
    public sealed partial class Cart
    {
        const float Oak = 1000, PerMark = 62; // what plain walls bear, and how much of it leaves one mark

        /// A window. state: 0 whole, 1 cracked, 2 broken.
        struct Window { public Matrix4x4 Place; public Vector3 At; public int State; }
        /// A place on a wall. level: 0 nothing, 1 clawed, 2 dented, 3 broken through.
        struct Spot { public Vector3 At, Out; public int Level; public float Turn, Size; }

        Window[] windows;
        Spot[] spots;
        MeshFilter panes, scars;
        MeshRenderer iron;
        Mesh panesNow, scarsNow;
        float whole = 1, bruise, sag;
        bool warned;
        readonly List<CombineInstance> pieces = new List<CombineInstance>();

        /// 0 to 1: how much of the cabin still holds.
        public float Whole => whole;
        /// He sits behind walls that hold: no blow reaches him.
        public bool Shelters => Carries && whole > 0;

        /// A blow at the king. True when the walls have taken it.
        internal bool Absorb(float damage, Vector3 from)
        {
            if (!Shelters) return false;
            float before = whole, bears = Oak * Purse.Worn(Shelf.Walls).Might * pull.Might;
            whole = Mathf.Max(0, whole - Mathf.Min(damage, bears * 0.2f) / bears);
            bruise += Mathf.Min(damage, 260);
            Vector3 at = body.InverseTransformPoint(from);
            sag = Mathf.Clamp(sag + (at.x > 0 ? 1 : -1) * (before - whole) * 2, -1, 1);
            bool marked = false;
            for (int i = 0; i < 4 && bruise >= PerMark; i++) { bruise -= PerMark; Mark(at); marked = true; }
            if (whole <= 0)
            {
                for (int i = 0; i < 5; i++) Mark(at);
                marked = true;
                Sounds.Play(Noise.TreeFall, transform.position + Vector3.up * 1.5f, 1);
                CommandScreen.Say("The cabin is broken open! Nothing covers the king any more!");
                Scare(2);
            }
            else if (!warned && whole < 0.4f) { warned = true; CommandScreen.Say("The cabin will not hold much longer!"); }
            if (marked) Redraw();
            return true;
        }

        /// The nearest window or the nearest place on a wall gets a little worse.
        void Mark(Vector3 at)
        {
            Prepare();
            if (windows == null) return;
            int window = -1, spot = -1;
            float near = 2.4f, close = float.MaxValue;
            for (int i = 0; i < windows.Length; i++)
            {
                if (windows[i].State == 2) continue;
                float d = (windows[i].At - at).magnitude + Random.Range(0, 0.7f);
                if (d < near) { near = d; window = i; }
            }
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i].Level == 3 || Vector3.Dot(spots[i].Out, at - spots[i].At) < -0.3f) continue;
                float d = (spots[i].At - at).magnitude + spots[i].Level * 0.35f + Random.Range(0, 0.8f);
                if (d < close) { close = d; spot = i; }
            }
            if (window >= 0 && (spot < 0 || Random.value < 0.5f))
            {
                ref var w = ref windows[window];
                w.State++;
                Vector3 place = body.TransformPoint(w.At), way = (place - body.TransformPoint(new Vector3(0, w.At.y, w.At.z * 0.6f))).normalized;
                if (w.State == 2) Bursts.At(place, -way, Bursts.Matter.Bone, 1.8f);
                Sounds.Play(Noise.Glass, place, w.State == 2 ? 1.2f : 0.5f);
            }
            else if (spot >= 0)
            {
                ref var s = ref spots[spot];
                if (s.Level == 0) { s.Turn = Random.Range(-28f, 28f); s.Size = Random.Range(0.8f, 1.1f); }
                s.Level++;
                Vector3 place = body.TransformPoint(s.At);
                Bursts.At(place, body.TransformDirection(s.Out), Bursts.Matter.Bark, 0.6f + 0.4f * s.Level);
                if (s.Level > 1) Sounds.Play(Noise.Crunch, place, 0.4f + 0.2f * s.Level);
            }
        }

        /// The men mend what they can: new panes, new planks.
        void Patch()
        {
            if (whole >= 1 && bruise <= 0) return;
            whole = 1;
            bruise = sag = 0;
            warned = false;
            if (windows == null) return;
            for (int i = 0; i < windows.Length; i++) windows[i].State = 0;
            for (int i = 0; i < spots.Length; i++) spots[i].Level = 0;
            Redraw();
        }

        /// Another life for the king: at least the walls stand again.
        internal void Brace() { if (whole < 0.5f) whole = 0.5f; warned = false; }

        /// Where the glass sits and where blows can leave something.
        void Prepare()
        {
            if (windows != null || body == null) return;
            var models = WareModels.Now;
            if (models == null) return;
            float rear = CartBody.CabinRear, head = CartBody.CabinHead, middle = (rear + head) / 2, length = head - rear, wall = CartBody.WallHalf, sill = CartBody.SillHigh;
            windows = new Window[6];
            for (int i = 0; i < 4; i++)
            {
                int side = i < 2 ? 1 : -1;
                var at = new Vector3(side * wall, sill, middle + (i % 2 == 0 ? -1 : 1) * length / 4);
                windows[i] = new Window { At = at + Vector3.up * 0.4f, Place = Matrix4x4.TRS(at, Quaternion.Euler(0, side > 0 ? 0 : 180, 0), new Vector3(1, 1, i % 3 == 0 ? 1 : -1)) };
            }
            for (int i = 0; i < 2; i++)
            {
                var at = new Vector3(-0.46f, sill, i == 0 ? rear : head);
                windows[4 + i] = new Window { At = at + Vector3.up * 0.4f, Place = Matrix4x4.TRS(at, Quaternion.Euler(0, i == 0 ? 90 : -90, 0), new Vector3(1, 1, 0.92f)) };
            }
            spots = new Spot[12];
            for (int i = 0; i < 8; i++)
            {
                int side = i < 4 ? 1 : -1;
                spots[i] = new Spot { At = new Vector3(side * (wall + 0.075f), CartBody.Floor + 0.47f, middle + (i % 4 - 1.5f) * length / 4), Out = Vector3.right * side };
            }
            spots[8] = new Spot { At = new Vector3(-0.46f, CartBody.Floor + 0.47f, rear - 0.045f), Out = Vector3.back };
            spots[9] = new Spot { At = new Vector3(0.45f, CartBody.CeilingHigh + 0.24f, middle - 0.62f), Out = Vector3.up };
            spots[10] = new Spot { At = new Vector3(-0.45f, CartBody.CeilingHigh + 0.24f, middle + 0.62f), Out = Vector3.up };
            spots[11] = new Spot { At = new Vector3(-0.42f, CartBody.CeilingHigh + 0.24f, middle - 0.62f), Out = Vector3.up };
            panes = Layer("Glass", models.glass, out _);
            scars = Layer("Wounds", Paints.Lacquer(models.figure), out _);
            Redraw();
        }

        MeshFilter Layer(string name, Material material, out MeshRenderer drawn)
        {
            var part = new GameObject(name);
            part.hideFlags = HideFlags.DontSave;
            part.transform.SetParent(body, false);
            drawn = part.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part.AddComponent<MeshFilter>();
        }

        /// All panes are one mesh and all wounds another: two draws, however bad it looks. Only made anew when something breaks.
        void Redraw()
        {
            var models = WareModels.Now;
            if (models == null || windows == null) return;
            pieces.Clear();
            var wide = Matrix4x4.Scale(new Vector3(Widens, 1, 1)); // the long carriage has its walls further out
            foreach (var w in windows) pieces.Add(new CombineInstance { mesh = models.panes[w.State], transform = wide * w.Place });
            Join(panes, ref panesNow, "Panes");
            pieces.Clear();
            int steel = Purse.Worn(Shelf.Walls).Number == 2 ? 3 : 0;
            foreach (var s in spots)
                if (s.Level > 0) pieces.Add(new CombineInstance { mesh = models.scars[s.Level - 1 + (s.Out.x != 0 ? steel : 0)], transform = Matrix4x4.TRS(MarkAt(s), Quaternion.FromToRotation(Vector3.right, s.Out) * Quaternion.Euler(s.Turn, 0, 0), new Vector3(1, s.Size, s.Size)) });
            Join(scars, ref scarsNow, "Wounds");
        }

        void Join(MeshFilter into, ref Mesh mesh, string name)
        {
            bool any = pieces.Count > 0;
            if (into.gameObject.activeSelf != any) into.gameObject.SetActive(any);
            if (!any) return;
            if (mesh == null) mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.Clear();
            mesh.CombineMeshes(pieces.ToArray(), true, true);
            into.sharedMesh = mesh;
        }

        /// Iron, lacquer and lamps as the player has chosen them in the shop.
        internal void Dress()
        {
            var walls = Purse.Worn(Shelf.Walls);
            var mesh = walls.Number > 0 ? WareModels.MeshOf(walls) : null;
            if (mesh != null && iron == null) Layer("Iron", WareModels.Now.figure, out iron);
            if (iron != null) { iron.gameObject.SetActive(mesh != null); iron.GetComponent<MeshFilter>().sharedMesh = mesh; }
            burns = Kindle(lamp, 4);
            cabinLamp.color = lamp.color;
            Fit();
            if (iron != null) iron.transform.localScale = new Vector3(Widens, 1, 1);
            if (scars != null) Redraw();
        }

        const float GlassSeen = 26; // metres: glass shines by itself, so in the fog further off it would glow
        void ShowGlass(Vector3 eye)
        {
            if (panes == null) return;
            bool near = (eye - transform.position).sqrMagnitude < GlassSeen * GlassSeen;
            if (panes.gameObject.activeSelf != near) panes.gameObject.SetActive(near);
        }

        float Widens => Saloon ? SaloonShape.Wider : 1;
        /// Where a mark is drawn: on the walls as they are now, and on the boards of the flat roof.
        Vector3 MarkAt(in Spot s) => !Saloon ? s.At : s.Out.y > 0 ? new Vector3(s.At.x, SaloonShape.Deck + 0.01f, s.At.z) : new Vector3(s.Out.x != 0 ? s.At.x + s.Out.x * (SaloonShape.Wider - 1) * CartBody.WallHalf : s.At.x, s.At.y, s.At.z);

        /// How far the lamp still burns evenly.
        float Falter => whole > 0.45f ? 1 : Mathf.PerlinNoise(Time.time * 5, 11) > 0.36f + 0.2f * (0.45f - whole) ? 1 : 0.35f;
        Quaternion Hangs => sag == 0 ? Quaternion.identity : Quaternion.Euler(0, 0, -2.6f * sag * (1 - whole));

        /// For pictures and tests: with this iron, and so much of it left.
        internal void Rehearse(int walls, float left)
        {
            Prepare();
            var models = WareModels.Now;
            if (walls > 0) { Layer("Iron", models.figure, out var plates).sharedMesh = models.irons[walls]; }
            for (int i = 0; i < (1 - left) * 24; i++) Mark(new Vector3(i % 2 == 0 ? 2 : -2, i % 5 == 0 ? 3.4f : 1.6f, Random.Range(-2f, 2f)));
            whole = left;
            Redraw();
        }
    }
}
