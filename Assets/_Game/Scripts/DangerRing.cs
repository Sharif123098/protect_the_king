using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Red lines round the middle of the screen: one for every enemy, pointing to where he is, also when the commander looks straight at him. They stay until nobody is left.
    /// Whoever still lies hidden has none: that would betray him.
    sealed class DangerRing
    {
        const int Most = 8;
        const float Wide = 28, Together = 20, Near = 30, Far = 90; // degrees of one line; degrees within which several share one; metres: any enemy one can see, and those who attack

        struct Line { public Threat who; public RectTransform place; public CanvasGroup fade; public float far, turn; public bool kept, there, shown, done; }
        readonly Line[] lines = new Line[Most];
        readonly Threat[] found = new Threat[Most];
        readonly float[] fars = new float[Most];
        int many;
        Threat striker;

        /// make: gives one more ring, whole and red.
        internal DangerRing(System.Func<Image> make)
        {
            for (int i = 0; i < Most; i++)
            {
                var ring = make();
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                ring.fillAmount = Wide / 360;
                ring.raycastTarget = false;
                lines[i].place = ring.rectTransform;
                lines[i].fade = ring.gameObject.AddComponent<CanvasGroup>();
                lines[i].fade.alpha = 0;
                ring.gameObject.SetActive(false);
            }
        }

        /// Some times a second: who is there.
        internal void Look(Transform eye)
        {
            many = 0;
            var aside = Creature.FromAside(eye, out bool strikes);
            striker = strikes ? aside.Threat : null;
            foreach (var one in Creature.All) if (one.State == CreatureState.Attacking) Note(one.Threat, eye, Far);
            foreach (var one in Threat.All) if (one.ScaresKing) Note(one, eye, Near);

            for (int i = 0; i < Most; i++) lines[i].kept = false;
            // Whoever has a line keeps it, so that none of them jumps.
            for (int f = 0; f < many; f++)
                for (int i = 0; i < Most; i++)
                    if (lines[i].who == found[f]) { lines[i].kept = true; lines[i].far = fars[f]; found[f] = null; break; }
            for (int f = 0; f < many; f++)
            {
                if (found[f] == null) continue;
                for (int i = 0; i < Most; i++)
                {
                    if (lines[i].kept || lines[i].fade.alpha > 0.01f) continue;
                    lines[i].who = found[f]; lines[i].far = fars[f]; lines[i].kept = true;
                    break;
                }
            }
        }

        /// The nearest ones, in their order.
        void Note(Threat who, Transform eye, float reach)
        {
            if (!who.Alive || who.Hidden) return;
            float far = Walker.Flat(who.Position - eye.position).magnitude;
            if (far > reach) return;
            for (int i = 0; i < many; i++) if (found[i] == who) return;
            int at = many;
            while (at > 0 && fars[at - 1] > far) at--;
            if (at == Most) return;
            for (int i = Mathf.Min(many, Most - 1); i > at; i--) { found[i] = found[i - 1]; fars[i] = fars[i - 1]; }
            found[at] = who; fars[at] = far;
            many = Mathf.Min(many + 1, Most);
        }

        /// Every frame.
        internal void Show(Transform eye)
        {
            float dt = Time.unscaledDeltaTime;
            Vector3 ahead = eye != null ? Walker.Flat(eye.forward) : Vector3.forward;
            for (int i = 0; i < Most; i++)
            {
                ref var line = ref lines[i];
                line.there = line.kept && eye != null && line.who != null && line.who.Alive && !line.who.Hidden;
                if (line.there) line.turn = Vector3.SignedAngle(ahead, Walker.Flat(line.who.Position - eye.position), Vector3.up);
                line.shown = line.done = false;
            }
            // The nearest first. Whoever stands in the same direction as one that is shown needs no line of his own, otherwise they add up to one glaring line.
            for (int n = 0; n < Most; n++)
            {
                int next = -1;
                for (int i = 0; i < Most; i++) if (lines[i].there && !lines[i].done && (next < 0 || lines[i].far < lines[next].far)) next = i;
                if (next < 0) break;
                lines[next].done = lines[next].shown = true;
                if (lines[next].who == striker) continue;
                for (int k = 0; k < Most; k++)
                    if (k != next && lines[k].shown && Mathf.Abs(Mathf.DeltaAngle(lines[k].turn, lines[next].turn)) < Together) { lines[next].shown = false; break; }
            }
            for (int i = 0; i < Most; i++)
            {
                ref var line = ref lines[i];
                var ring = line.place.gameObject;
                if (!line.shown && line.fade.alpha <= 0) { if (!line.there) line.who = null; if (ring.activeSelf) ring.SetActive(false); continue; }
                if (!ring.activeSelf) ring.SetActive(true);
                bool strikes = line.shown && line.who == striker;
                if (line.there) line.place.localRotation = Quaternion.Euler(0, 0, Wide / 2 - line.turn);
                float goal = !line.shown ? 0 : strikes ? 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * 14) : Mathf.Lerp(0.6f, 0.28f, Mathf.InverseLerp(6, 45, line.far));
                line.fade.alpha = Mathf.MoveTowards(line.fade.alpha, goal, dt * (strikes ? 9 : 4));
            }
        }

        /// For tests: which way the lines point, in degrees to the right of the view.
        internal string Tell()
        {
            var words = "lines:";
            foreach (var line in lines) if (line.who != null && line.fade.alpha > 0.02f) words += " " + line.who.Title + " " + line.turn.ToString("0") + " deg, " + line.far.ToString("0") + " m, " + line.fade.alpha.ToString("0.00") + ";";
            return words;
        }
    }
}
