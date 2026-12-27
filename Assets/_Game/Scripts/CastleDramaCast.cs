using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Somebody who plays a part in a small story of the castle: one of the people who is borrowed for it, or a stranger who comes for this story only and is gone afterwards.
    sealed class Actor
    {
        public string name;
        public Townsman man;    // people of the castle, and strangers in ordinary clothes
        public Walker walker;   // strangers in arms
        public GameObject body;
        public Figure figure;
        public bool own;        // made for this story: taken away afterwards

        public Vector3 At => body.transform.position;
        public Vector3 Mouth => At + Vector3.up * 1.6f;
        public Vector3 Ahead => body.transform.forward;
        public bool Arrived => man != null ? man.Arrived : walker.Arrived;
        public bool There => body != null && body.activeInHierarchy;

        public void GoTo(Vector3 place, float pace)
        {
            if (man != null) { man.GoTo(place, pace); return; }
            walker.Face(Vector3.zero);
            walker.GoTo(place, pace, 0.4f);
        }
        public void Stop() { if (man != null) man.Stop(); else walker.Stop(); }
        public void Face(Vector3 way) { if (man != null) man.Face(way); else walker.Face(way); }
        public void Play(Gesture what) => figure.Play(what);
        public void Work(Gesture what) => figure.Work(what);
        public void Rest() { figure.Rest(); figure.LookAhead(); }
        public void Hold(Held what) => figure.Hold(what);
        public bool Say(string words, float urgency = 0.8f) => Speech.Say(man != null && !own ? man.Called : name, Mouth, words, urgency);

        public void Warp(Vector3 place, Vector3 way)
        {
            way = Walker.Flat(way);
            if (way.sqrMagnitude < 0.001f) way = Ahead;
            if (man != null) { man.Warp(place, way); return; }
            walker.Lie(true);
            body.transform.SetPositionAndRotation(place, Quaternion.LookRotation(way));
            walker.Lie(false);
            walker.Face(way);
        }

        /// Strangers are moved by the story itself: Town does not know them.
        public void Frame(float dt) { if (own && man != null && body.activeSelf) man.Move(dt, true); }

        /// Lies there as if dead, or gets up again.
        public void Lie() { Stop(); if (walker != null) walker.Lie(true); figure.Play(Gesture.Die); }
        public void Rise() { figure.Rise(); if (walker != null) walker.Lie(false); }
    }

    /// What has happened in this castle, so that nobody forgets it: which stories were told, in which order, and what came of them. Saved together with the reign.
    static class Chronicle
    {
        static readonly Dictionary<string, int> facts = new Dictionary<string, int>();
        static readonly List<string> told = new List<string>(); // the last one was told last

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Fresh() { facts.Clear(); told.Clear(); }

        internal static int Of(string key) => facts.TryGetValue(key, out int n) ? n : 0;
        internal static bool Has(string key) => facts.ContainsKey(key);
        internal static void Note(string key, int n = 1) => facts[key] = n;
        internal static void Drop(string key) => facts.Remove(key);

        /// It will have an end on a later evening, or late on this one.
        internal static void Later(string key) => facts["~" + key] = Campaign.Done;
        internal static bool Waits(string key, out int since) => facts.TryGetValue("~" + key, out since);
        internal static void Over(string key) => facts.Remove("~" + key);

        /// How long ago a story was told: 0 for the last one, many when never.
        internal static int Ago(string key) { int at = told.LastIndexOf(key); return at < 0 ? 99 : told.Count - 1 - at; }
        internal static int Told => told.Count;
        internal static void Tell(string key) { told.Remove(key); told.Add(key); }

        internal static string Write()
        {
            var words = new System.Text.StringBuilder(string.Join(",", told)).Append('|');
            foreach (var pair in facts) words.Append(pair.Key).Append(':').Append(pair.Value).Append(',');
            return words.ToString();
        }

        internal static void Read(string words)
        {
            Fresh();
            var halves = (words ?? "").Split('|');
            if (halves.Length != 2) return;
            foreach (string one in halves[0].Split(',')) if (one.Length > 0) told.Add(one);
            foreach (string one in halves[1].Split(',')) { var pair = one.Split(':'); if (pair.Length == 2 && int.TryParse(pair[1], out int n)) facts[pair[0]] = n; }
        }
    }

    /// Who plays in the small stories, and the few things they need: flames, a light in the dark, a pale shine.
    public sealed partial class CastleDrama
    {
        const int MostActors = 6; // borrowed ones at a time

        readonly List<Actor> cast = new List<Actor>();
        readonly List<GameObject> stage = new List<GameObject>(); // things that belong to the story
        readonly List<Transform> shines = new List<Transform>();
        static Transform flamePattern;

        static bool MayPlay(Townsman one) => one != null && one.InCastle && !one.Acting && !one.Planted && !one.Asleep && one.Title != "Rider" && one.Title != "Queen";

        Actor Enlist(Townsman one)
        {
            if (one == null) return null;
            one.Acting = true;
            var actor = new Actor { name = one.Title, man = one, body = one.gameObject, figure = one.Figure };
            cast.Add(actor);
            return actor;
        }

        int Borrowed { get { int n = 0; foreach (var one in cast) if (!one.own) n++; return n; } }

        /// One of these, if he is free; the first names are not preferred.
        Actor Borrow(params string[] titles)
        {
            if (Borrowed >= MostActors) return null;
            int from = Random.Range(0, titles.Length);
            for (int i = 0; i < titles.Length; i++) { var one = Townsman.Find(titles[(from + i) % titles.Length]); if (MayPlay(one)) return Enlist(one); }
            return BorrowNear(player.position, false);
        }

        /// The nearest who is free: a grown-up, or a child.
        Actor BorrowNear(Vector3 place, bool child)
        {
            if (Borrowed >= MostActors) return null;
            Townsman best = null;
            float least = float.MaxValue;
            foreach (var one in Townsman.All)
            {
                if (!MayPlay(one) || one.Child != child || !child && (one.Does == Trade.Lady || one.Does == Trade.Pray)) continue;
                float far = (one.Position - place).sqrMagnitude * Random.Range(0.6f, 1.6f);
                if (far < least) { least = far; best = one; }
            }
            return Enlist(best);
        }

        /// He goes back to his work.
        void GiveBack(Actor one)
        {
            if (one == null || !cast.Remove(one)) return;
            if (one.own) { if (one.body != null) Destroy(one.body); return; }
            if (one.man != null) one.man.Acting = false;
        }

        /// A stranger who looks like somebody from here, only that nobody knows him.
        Actor Stranger_(string like, string name, Vector3 at, Vector3 way)
        {
            var pattern = Townsman.Find(like);
            if (pattern == null) foreach (var one in Townsman.All) if (one.InCastle && !one.Child) { pattern = one; break; }
            if (pattern == null) return null;
            var body = Copy(pattern.gameObject, name);
            var actor = new Actor { name = name, man = body.GetComponent<Townsman>(), body = body, figure = body.GetComponent<Figure>(), own = true };
            body.transform.SetPositionAndRotation(at, Look(way));
            body.SetActive(true);
            actor.man.Settle();
            actor.man.Acting = true;
            actor.figure.Hold(Held.None);
            actor.Warp(at, way);
            cast.Add(actor);
            return actor;
        }

        /// A man in arms. The castle's own guards lend him their looks.
        Actor Soldier(string name, Vector3 at, Vector3 way, int other = 0)
        {
            Sentry pattern = null;
            int skip = other;
            foreach (var one in home.Garrison) if (one != null && !one.Rounds && !one.Down && one.GetComponent<CarriedLight>() == null && (pattern == null || skip-- > 0)) pattern = one;
            if (pattern == null) return null;
            var body = Copy(pattern.gameObject, name);
            // He neither fights with the garrison nor counts among those whom the creatures hunt.
            DestroyImmediate(body.GetComponent<Sentry>());
            var life = body.GetComponent<Life>();
            if (life != null) DestroyImmediate(life);
            body.transform.SetPositionAndRotation(at, Look(way));
            body.SetActive(true);
            var actor = new Actor { name = name, walker = body.GetComponent<Walker>(), body = body, figure = body.GetComponent<Figure>(), own = true };
            actor.walker.Setup(0.42f, 1.85f, 5.5f, 5);
            cast.Add(actor);
            actor.Warp(at, way);
            return actor;
        }

        static Quaternion Look(Vector3 way) { way = Walker.Flat(way); return Quaternion.LookRotation(way.sqrMagnitude > 0.001f ? way : Vector3.forward); }

        /// Made while the pattern sleeps, so that nothing in the copy wakes up before it is ready.
        static GameObject Copy(GameObject pattern, string name)
        {
            bool was = pattern.activeSelf;
            if (was) pattern.SetActive(false);
            var body = Instantiate(pattern, pattern.transform.parent);
            if (was) pattern.SetActive(true);
            body.name = name;
            foreach (var part in body.GetComponentsInChildren<Transform>(true)) if (part != null && part.name == "Held Thing") DestroyImmediate(part.gameObject); // what the pattern had in his hand
            return body;
        }

        // ---- Things

        /// Flames as they burn under the big pot, with their light. Scale it to let it grow.
        GameObject Flames(Vector3 place, int many = 6)
        {
            if (flamePattern == null) { var pot = GameObject.Find("Cauldron"); if (pot != null && pot.transform.childCount > 0) flamePattern = pot.transform.GetChild(0); }
            var fire = new GameObject("Blaze");
            fire.transform.position = place;
            for (int i = 0; i < many && flamePattern != null; i++)
            {
                var flame = Instantiate(flamePattern.gameObject, fire.transform);
                flame.transform.localPosition = Quaternion.Euler(0, i * 137 + Random.Range(-20f, 20f), 0) * Vector3.forward * (Mathf.Sqrt(i) * 0.38f);
                flame.transform.localScale = Vector3.one * Random.Range(1.6f, 2.8f);
                flame.transform.localRotation = Quaternion.Euler(0, i * 80, 0);
            }
            var glow = fire.AddComponent<Light>();
            glow.color = new Color(1, 0.55f, 0.2f);
            glow.range = 14;
            glow.intensity = 9;
            glow.shadows = LightShadows.None;
            return fire;
        }

        /// A small light that hangs in the fog.
        GameObject Shine_(Vector3 place, Color colour, float size, float range)
        {
            var it = new GameObject("Shine");
            it.transform.position = place;
            var disc = new GameObject("Glow");
            disc.transform.SetParent(it.transform, false);
            disc.transform.localScale = Vector3.one * size;
            disc.AddComponent<MeshFilter>().sharedMesh = Volley.Instance.Disc;
            var look = disc.AddComponent<MeshRenderer>();
            look.sharedMaterial = Glow_(colour);
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            if (range > 0)
            {
                var glow = it.AddComponent<Light>();
                glow.color = new Color(colour.r, colour.g, colour.b);
                glow.range = range;
                glow.intensity = 4;
                glow.shadows = LightShadows.None;
            }
            stage.Add(it);
            shines.Add(disc.transform);
            return it;
        }

        static readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();
        static Material Glow_(Color colour) { if (!glows.TryGetValue(colour, out var it) || it == null) glows[colour] = it = OrderMarker.GlowMaterial(colour); return it; }

        /// The glows look at whoever looks at them.
        void TurnShines()
        {
            var eye = Ambushes.Eye;
            if (eye == null) return;
            for (int i = shines.Count - 1; i >= 0; i--) { if (shines[i] == null) shines.RemoveAt(i); else shines[i].rotation = eye.rotation; }
        }

        void ClearStage()
        {
            for (int i = cast.Count - 1; i >= 0; i--) GiveBack(cast[i]);
            cast.Clear();
            foreach (var one in stage) if (one != null) Destroy(one);
            stage.Clear();
            shines.Clear();
        }
    }
}
