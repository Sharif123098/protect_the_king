using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// Moves one character over the baked walkable ground. King, guards and creatures all use it.
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Walker : MonoBehaviour
    {
        [SerializeField] float radius = 0.45f, height = 1.8f, acceleration = 12, turning = 6;

        NavMeshAgent agent;
        Figure figure;
        Vector3 goal, spot, rest, facing; // asked for, its place on the walkable ground, where he came to stand
        float pace = 3, near = 0.4f, still, retryAt, landAt;
        bool aside, going, sent, cut; // cut: the way ended before the goal
        Vector3 drift, drifting, seen;
        Clearance clearance;
        int turn;

        /// How he is being pushed aside just now, for tests.
        internal Vector3 Pushed => drifting;

        bool Ready => agent.enabled && agent.isOnNavMesh;
        bool AtEnd => sent && !agent.pathPending && agent.remainingDistance <= near + 0.1f;

        public Vector3 Velocity => agent != null && Ready ? agent.velocity : Vector3.zero;
        public bool Arrived => !going || (Ready && AtEnd);
        /// Slides him gently aside to make room, in metres per second, until it is changed. Zero ends it.
        public void Drift(Vector3 velocity) => drift = Flat(velocity);
        /// Moves him a step at once, as far as the ground allows.
        public void Nudge(Vector3 step) { if (!Ready) return; agent.Move(step); rest += step; }
        /// Where he stands on the walkable ground, with every step that was given to him in this frame.
        public Vector3 Place => Ready ? agent.nextPosition : transform.position;
        /// Puts him down at another place if there is free ground within that many metres of it.
        public bool Stand(Vector3 place, float within)
        {
            if (!NavMesh.SamplePosition(place, out var hit, within, agent.areaMask)) return false;
            if (Ready) { agent.Warp(hit.position); sent = false; } else transform.position = hit.position;
            rest = hit.position;
            return true;
        }
        /// Keeps his face where Face told him to while he walks slowly, as around an enemy.
        public bool Strafes { get; set; }
        /// Who gives way: the higher number does (0 to 99).
        public void SetPriority(int priority) => agent.avoidancePriority = priority;

        /// Metres, metres per second squared, and how quickly it turns (6 is a man).
        public void Setup(float radius, float height, float acceleration, float turning)
        {
            this.radius = radius;
            this.height = height;
            this.acceleration = acceleration;
            this.turning = turning;
            if (agent != null) Shape();
        }

        void Shape()
        {
            agent.radius = radius;
            agent.height = height;
            agent.acceleration = acceleration;
        }

        /// Goes its way and leaves it to the others to step aside.
        public void Yield(bool yields)
        {
            if (agent != null) agent.obstacleAvoidanceType = yields ? ObstacleAvoidanceType.MedQualityObstacleAvoidance : ObstacleAvoidanceType.NoObstacleAvoidance;
        }

        /// Lies on the ground: walks nowhere and is in nobody's way. Or is up again.
        public void Lie(bool down)
        {
            Stop();
            facing = drift = drifting = Vector3.zero;
            agent.enabled = !down;
            enabled = !down;
        }

        /// Stands still at once: something else moves him now.
        public void Freeze() { Stop(); facing = Vector3.zero; if (Ready) agent.velocity = Vector3.zero; }

        /// A blow throws him back.
        public void Shove(Vector3 push) { if (Ready) agent.velocity += Flat(push); }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            figure = GetComponent<Figure>();
            Shape();
            agent.autoBraking = true;
            agent.updateRotation = false;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
        }

        void OnDisable() => sent = false;

        /// May be called often; a new way is only searched when the place has moved noticeably.
        public void GoTo(Vector3 place, float speed, float closeEnough = 0.4f)
        {
            pace = speed;
            near = Mathf.Max(0.05f, closeEnough);
            if (!Ready) { goal = place; going = true; sent = false; return; }

            agent.speed = pace;
            agent.stoppingDistance = near;
            Vector3 here = transform.position;
            float away = Flat(place - here).magnitude, slack = Mathf.Max(0.25f, away * 0.08f);
            bool moved = !sent || (place - goal).sqrMagnitude > slack * slack;
            bool pushed = !going && Flat(here - rest).magnitude > 0.6f && Flat(here - spot).magnitude > near + 0.5f;
            bool again = !going && cut && away > near + 1 && Time.time > retryAt;
            if (!moved && !pushed && !again) return;
            goal = place;
            Send();
        }

        public void Stop()
        {
            going = sent = false;
            if (Ready && (agent.hasPath || agent.pathPending)) agent.ResetPath();
        }

        /// Turn on the spot towards a level direction while standing. Zero lets the walking direction decide.
        public void Face(Vector3 direction) => facing = Flat(direction);

        void Update()
        {
            if (!Ready)
            {
                if (Time.time >= landAt) Land();
                if (figure != null) figure.SetSpeed(0);
                return;
            }
            if (going && !sent) Send();
            if (drift != Vector3.zero || drifting != Vector3.zero)
            {
                drifting = Vector3.Lerp(drifting, drift, 1 - Mathf.Exp(-7 * Time.deltaTime));
                if (drift == Vector3.zero && drifting.sqrMagnitude < 0.0004f) drifting = Vector3.zero;
                Vector3 step = drifting * Time.deltaTime;
                agent.Move(step);
                rest += step;
            }

            if (turn++ % 3 == 0)
            {
                // The ground only knows the middle of a trunk: its spreading foot and the roots beside it are kept clear here.
                clearance ??= new Clearance();
                Vector3 clear = clearance.Step(agent.nextPosition, 0.2f, Time.deltaTime * 3);
                if (clear != Vector3.zero) { agent.Move(clear); rest += clear; }
            }

            Vector3 velocity = agent.velocity;
            float speed = velocity.magnitude;
            // What one sees of him: his real way with every little push, but smoothed as a body of some weight does it.
            seen = Vector3.Lerp(seen, Flat(velocity + drifting), 1 - Mathf.Exp(-Mathf.Clamp(acceleration * 0.9f, 4, 11) * Time.deltaTime));
            if (going && !agent.pathPending)
            {
                still = speed < 0.2f ? still + Time.deltaTime : 0;
                if (still > 0 && AtEnd) Settle();
                else if (still > 1.5f && Flat(spot - transform.position).sqrMagnitude < 2.25f) Settle(); // someone stands there
                else if (still > 3) Send();
            }

            Vector3 look = seen;
            aside = Strafes && facing != Vector3.zero && speed < (aside ? 4.3f : 3); // two limits, or he turns to and fro between them
            if (look.sqrMagnitude < 0.12f || aside) look = facing;
            if (look.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1 - Mathf.Exp(-turning * Time.deltaTime)), turning * turning * 10 * Time.deltaTime); // nobody whirls round
            if (figure != null) figure.SetSpeed(seen.magnitude);
        }

        void Send()
        {
            sent = true;
            still = 0;
            retryAt = Time.time + 2;
            agent.speed = pace;
            agent.stoppingDistance = near;
            if ((NavMesh.SamplePosition(goal, out var hit, 4, agent.areaMask) || NavMesh.SamplePosition(goal, out hit, 25, agent.areaMask))
                && agent.SetDestination(hit.position))
            {
                spot = hit.position;
                going = true;
            }
            else if (!going || !agent.hasPath) // otherwise he finishes the way he is on
            {
                going = false;
                spot = transform.position;
                Settle();
            }
        }

        void Settle()
        {
            cut = !going || agent.pathStatus != NavMeshPathStatus.PathComplete;
            going = false;
            rest = transform.position;
            agent.ResetPath();
        }

        /// Puts him on the walkable ground if he stands beside it. Without any he simply stands still.
        void Land()
        {
            landAt = Time.time + 0.5f;
            if (!NavMesh.SamplePosition(transform.position, out var hit, 6, agent.areaMask)) return;
            agent.enabled = false;
            transform.position = hit.position;
            agent.enabled = true;
        }

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        /// Turns a level direction part of the way towards another, also when they are opposite.
        public static Vector3 Turn(Vector3 from, Vector3 to, float part) =>
            Quaternion.AngleAxis(Vector3.SignedAngle(from, to, Vector3.up) * part, Vector3.up) * from.normalized;
    }
}
