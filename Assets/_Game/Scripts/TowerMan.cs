using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// One of the two on the watchtower. There is no walkable ground up there, so he goes straight from one place at the parapet to another. He looks out, warms his hands, points at what he sees, and shoots at what comes to the gate.
    [RequireComponent(typeof(Figure))]
    public sealed class TowerMan : MonoBehaviour, IAnswers
    {
        const float Pace = 1.05f, Reach = 62;

        public static readonly List<TowerMan> All = new List<TowerMan>();

        [SerializeField] string title;
        [SerializeField] Vector3[] spots = new Vector3[0]; // as seen from the tower; the last one is beside the fire
        [SerializeField] TowerMan mate;

        Figure figure;
        Vector3 goal, facing, target;
        int at;
        float nextSpot, nextThink, nextShot, landsAt, idleAt, helloAt, pointsUntil, pace;
        bool attends, goes;
        Threat foe;

        public string Title => title;
        public Vector3 Position => transform.position;
        public Figure Figure => figure;
        Haunt IAnswers.Haunt => Haunt.Tower;
        bool IAnswers.Hears => !CastleLife.Raided;
        void IAnswers.Attend(bool on, Vector3 to) { attends = on; if (on) { goes = false; facing = Walker.Flat(to - Position); figure.LookAt(to); } else figure.LookAhead(); }

        public void Setup(string name, Vector3[] places, TowerMan other) { title = name; spots = places; mate = other; }

        void Awake() { figure = GetComponent<Figure>(); goal = transform.localPosition; facing = transform.forward; }
        void OnEnable() { All.Add(this); figure.Rest(); at = Mathf.Min(at, spots.Length - 1); nextSpot = Time.time + Random.Range(6f, 20f); }
        void OnDisable() => All.Remove(this);

        /// Shows it to whoever is up here.
        internal void Point(Vector3 place, string words, float urgency)
        {
            goes = false;
            target = place;
            facing = Walker.Flat(place - Position);
            pointsUntil = Time.time + 4;
            figure.Rest();
            figure.LookAt(place);
            figure.Play(Gesture.Point);
            if (words != null) Speech.Say(title, Position + Vector3.up * 1.6f, words, urgency);
        }

        internal bool Free => !attends && Time.time > pointsUntil && foe == null;

        /// The commander has come up.
        internal void Greet(string words) { helloAt = Time.time; Point(Ambushes.Eye != null ? Ambushes.Eye.position : Position + transform.forward, null, 0); figure.Play(Gesture.Salute); Speech.Say(title, Position + Vector3.up * 1.6f, words, 0.6f); }

        void Update()
        {
            float now = Time.time, dt = Time.deltaTime;
            if (landsAt > 0 && now >= landsAt) Loose();
            if (now >= nextThink) { nextThink = now + 0.25f; Think(now); }
            Vector3 here = transform.localPosition, way = goal - here;
            way.y = 0;
            if (goes && way.sqrMagnitude < 0.002f) goes = false;
            bool blocked = goes && Blocked(transform.parent.TransformDirection(way.normalized));
            pace = Mathf.MoveTowards(pace, goes && !blocked ? Pace : 0, dt * 2.2f);
            if (goes && pace > 0) transform.localPosition = Vector3.MoveTowards(here, new Vector3(goal.x, here.y, goal.z), pace * dt);
            Vector3 look = goes && pace > 0.2f ? transform.parent.TransformDirection(way) : facing;
            if (look.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Walker.Flat(look)), 190 * dt);
        }

        /// He does not walk through the commander or the other man.
        bool Blocked(Vector3 way)
        {
            if (Ambushes.Eye != null) { Vector3 to = Walker.Flat(Ambushes.Eye.position - Position); if (to.sqrMagnitude < 0.8f && Vector3.Dot(to, way) > 0) return true; }
            if (mate == null) return false;
            Vector3 other = Walker.Flat(mate.Position - Position);
            return other.sqrMagnitude < 0.6f && Vector3.Dot(other, way) > 0;
        }

        void Think(float now)
        {
            foe = CastleLife.Raided ? Outside() : null;
            figure.SetStance(CastleLife.Raided || Gatehouse.Warned ? Stance.Wary : Stance.Easy);
            if (foe != null)
            {
                goes = false;
                figure.LookAt(foe.Position + Vector3.up);
                facing = Walker.Flat(foe.Position - Position);
                if (landsAt == 0 && now > nextShot) { figure.Rest(); figure.Play(Gesture.Shoot); landsAt = now + Figure.ImpactTime(Gesture.Shoot); nextShot = now + Random.Range(2.6f, 4.4f); }
                return;
            }
            if (attends || now < pointsUntil) return;
            if (!goes && now > nextSpot)
            {
                nextSpot = now + Random.Range(13f, 34f);
                figure.Rest();
                figure.LookAhead();
                int next = Random.Range(0, spots.Length);
                if (mate == null || (mate.goal - spots[next]).sqrMagnitude > 1.2f) { at = next; goal = spots[next]; goes = true; }
                return;
            }
            if (goes) return;
            // Out over the land, slowly from side to side; or the hands over the fire.
            bool fire = at == spots.Length - 1;
            facing = transform.parent.TransformDirection(fire ? Vector3.right : Quaternion.Euler(0, 180 + (Mathf.PerlinNoise(now * 0.06f, title.Length * 3.3f) - 0.5f) * 110, 0) * Vector3.forward);
            if (now < idleAt) return;
            idleAt = now + Random.Range(6f, 15f);
            if (fire) figure.Work(Gesture.WarmHands); else figure.Play(Random.value < 0.75f ? Gesture.LookAround : Gesture.Nod);
        }

        Threat Outside()
        {
            Threat best = null;
            float least = Reach * Reach;
            foreach (var one in Threat.All)
            {
                if (!one.ScaresKing || one.Hidden || GateLife.Side(one.Position) > -1) continue;
                float away = (one.Position - Position).sqrMagnitude;
                if (away < least) { least = away; best = one; }
            }
            return best;
        }

        void Loose()
        {
            landsAt = 0;
            if (foe == null || !foe.Alive || Volley.Instance == null) return;
            Vector3 from = Position + Vector3.up * 1.6f + transform.forward * 0.9f, to = foe.Position + Vector3.up * 0.9f + Random.insideUnitSphere * 0.8f;
            Volley.Instance.Shoot(from, Volley.Aim(from, to, 40), 16);
        }
    }
}
