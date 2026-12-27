using System;
using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// Whom the number keys 1 to 6 choose, in this order. Banner bearer and axemen belong to the shield guards.
    public enum Group { Shield, Outer, Torch, Scout, Marksmen, Riders }

    /// The player's orders: choosing groups of guards, giving orders by key or wheel, and what the commander looks at. Sits on the Player.
    [DefaultExecutionOrder(-50)]
    public sealed class Commander : MonoBehaviour
    {
        /// The entries of the wheel, clockwise from the top.
        public enum Pick { None = -1, Scout, Attack, Hold, KingWalk, FallBack, KingWait, Follow, Protect }
        public const int Picks = 8, Groups = 6;

        static readonly string[] names = { "Close guards", "Outer guards", "Torchbearers", "Scouts", "Marksmen", "Riders" };
        public static string NameOf(Group group) => names[(int)group];
        public static Group GroupOf(Duty duty)
        {
            switch (duty)
            {
                case Duty.Outer: return Group.Outer;
                case Duty.Torch: return Group.Torch;
                case Duty.Scout:
                case Duty.Hound: return Group.Scout;
                case Duty.Archer:
                case Duty.Crossbow:
                case Duty.Alchemist:
                case Duty.Gunner: return Group.Marksmen;
                case Duty.Rider: return Group.Riders;
                default: return Group.Shield;
            }
        }

        const float AimReach = 45, GroundReach = 40, SlowTime = 0.35f;
        static readonly Color Gold = new Color(1.5f, 1.1f, 0.5f), Danger = new Color(1.7f, 0.35f, 0.2f);

        [SerializeField] Camera eye;
        public void Assign(Camera camera) => eye = camera;

        public static Commander Instance { get; private set; }
        /// Other groups are chosen now.
        public static event Action ChosenChanged;
        /// A short answer for the screen, such as "Scouts: hold here".
        public static event Action<string> Said;

        public bool WheelOpen { get; private set; }
        public Pick Picked { get; private set; } = Pick.None;
        /// The living threat near the middle of the view, which F would attack.
        public Threat Aimed { get; private set; }
        /// How many guards are chosen.
        public int ChosenCount
        {
            get
            {
                int count = 0;
                foreach (var guard in Guard.All) if (IsChosen(GroupOf(guard.Duty))) count++;
                return count;
            }
        }
        public bool IsChosen(Group group) => chosen[(int)group];
        /// guard: his place in Guard.All.
        public bool IsChosen(int guard) => guard >= 0 && guard < Guard.All.Count && IsChosen(GroupOf(Guard.All[guard].Duty));
        /// All groups or none of them: an order then goes to everyone.
        public bool Everyone { get { foreach (bool one in chosen) if (one != chosen[0]) return false; return true; } }

        readonly bool[] chosen = new bool[Groups];
        readonly OrderMarker[] markers = new OrderMarker[4];
        int nextMarker;
        PlayerMovement movement;
        float lookBefore, timeBefore, nextAim;
        Vector2 pointer;

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            if (eye == null) eye = GetComponentInChildren<Camera>();
            if (eye == null) return;
            SoundPlayer.Create(eye.transform);
            gameObject.AddComponent<Wounds>();
        }

        void OnEnable() => Instance = this;

        void OnDisable()
        {
            CloseWheel();
            Aimed = null;
            if (Instance == this) Instance = null;
        }

        void OnDestroy() { foreach (var marker in markers) if (marker != null) Destroy(marker.gameObject); }
        void OnApplicationFocus(bool focused) { if (!focused) CloseWheel(); }

        void Update()
        {
            if (eye == null) return;
            if (Journey.Over || Story.Plays) { CloseWheel(); Aimed = null; return; }
            if (Time.unscaledTime >= nextAim) { nextAim = Time.unscaledTime + 0.1f; Aimed = FindAimed(); }

            if (Choices.Open) { CloseWheel(); return; } // the number keys belong to the cards
            for (int i = 0; i < Groups; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Choose((Group)i, !chosen[i]);
            if (Controls.Down(Act.All)) ChooseAll();

            if (WheelOpen) { TurnWheel(); return; }
            if (Time.timeScale == 0) return; // paused
            if (Controls.Down(Act.Wheel)) OpenWheel();
            else if (Controls.Down(Act.Order)) { if ((Aimed = FindAimed()) != null) Attack(Aimed); else HoldThere(); }
            else if (Controls.Down(Act.Protect)) Do(Pick.Protect);
            else if (Controls.Down(Act.Follow)) Do(Pick.Follow);
            else if (Controls.Down(Act.KingWait)) Do(King.Instance != null && King.Instance.Halted ? Pick.KingWalk : Pick.KingWait);
        }

        // ---- Choosing

        void ChooseAll()
        {
            bool on = !(chosen[0] && Everyone);
            for (int i = 0; i < Groups; i++) Choose((Group)i, on);
        }

        public void Choose(Group group, bool on)
        {
            chosen[(int)group] = on;
            foreach (var guard in Guard.All)
                if (GroupOf(guard.Duty) == group && guard.TryGetComponent<Figure>(out var figure)) figure.SetChosen(on);
            ChosenChanged?.Invoke();
        }

        // ---- The wheel

        void OpenWheel()
        {
            WheelOpen = true;
            Picked = Pick.None;
            pointer = Vector2.zero;
            if (movement != null) { lookBefore = movement.lookSpeed; movement.lookSpeed = 0; }
            timeBefore = Time.timeScale;
            Time.timeScale = SlowTime;
        }

        void TurnWheel()
        {
            if (Controls.Touch) return; // the glass points and closes
            if (Controls.Down(Act.Guard) || Controls.Down(Act.Cancel)) { CloseWheel(); return; }
            pointer = Vector2.ClampMagnitude(pointer + Controls.Look * 0.18f, 1);
            if (pointer.sqrMagnitude > 0.16f)
                Picked = (Pick)(Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(pointer.x, pointer.y) * Mathf.Rad2Deg, 360) / 45) % Picks);
            if (Controls.Held(Act.Wheel)) return;
            var picked = Picked;
            CloseWheel();
            Do(picked);
        }

        // ---- With fingers

        public void OpenByTouch() { if (!WheelOpen && !Journey.Over && !Story.Plays && Time.timeScale > 0) OpenWheel(); }
        /// off: from the middle of the wheel, 1 = its rim.
        public void PointByTouch(Vector2 off)
        {
            Picked = off.sqrMagnitude < 0.16f ? Pick.None : (Pick)(Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(off.x, off.y) * Mathf.Rad2Deg, 360) / 45) % Picks);
        }
        public void CloseByTouch() { if (!WheelOpen) return; var picked = Picked; CloseWheel(); Do(picked); }
        public void DropWheel() => CloseWheel();
        /// A tap on one of the groups beside the open wheel. pixel: from the lower left corner of the screen.
        public bool TouchGroup(Vector2 pixel)
        {
            int group = CommandScreen.GroupAt(pixel);
            if (group < 0) return false;
            Choose((Group)group, !chosen[group]);
            return true;
        }

        void CloseWheel()
        {
            if (!WheelOpen) return;
            WheelOpen = false;
            Picked = Pick.None;
            if (movement != null) movement.lookSpeed = lookBefore;
            if (Mathf.Approximately(Time.timeScale, SlowTime)) Time.timeScale = timeBefore; // not when someone paused meanwhile
        }

        // ---- Orders

        void Do(Pick pick)
        {
            switch (pick)
            {
                case Pick.Protect: Tell(Order.ProtectKing, "protect the king"); break;
                case Pick.Follow: Tell(Order.FollowMe, "follow me"); break;
                case Pick.FallBack: Tell(Order.FallBack, "fall back"); break;
                case Pick.Hold: HoldThere(); break;
                case Pick.Attack:
                    var threat = FindAimed();
                    if (threat == null) threat = Threat.Nearest(transform.position, AimReach);
                    if (threat != null) Attack(threat); else Said?.Invoke("No enemy in sight");
                    break;
                case Pick.Scout:
                    // Without a place the guards scout along the path, ahead of the king.
                    if (King.Instance != null && RoyalPath.Instance != null) Tell(Order.Scout, "scout ahead");
                    else if (LookedAt(out var ahead)) { Tell(Order.Scout, "scout there", ahead); ShowMarker(ahead, Gold); }
                    else Said?.Invoke("Too far to see");
                    break;
                case Pick.KingWait: Halt(true); break;
                case Pick.KingWalk: Halt(false); break;
            }
        }

        void Halt(bool wait)
        {
            var king = King.Instance;
            if (king == null) return;
            king.Halt(wait);
            Said?.Invoke(wait ? "The king waits" : "The king walks on");
        }

        void Attack(Threat threat)
        {
            Tell(Order.Attack, "attack", default, threat);
            ShowMarker(threat.Position, Danger, threat.transform);
        }

        void HoldThere()
        {
            if (!LookedAt(out var place)) { Said?.Invoke("They cannot stand there"); return; }
            Tell(Order.HoldHere, "hold there", place);
            ShowMarker(place, Gold);
        }

        void Tell(Order order, string words, Vector3 place = default, Threat target = null)
        {
            if (Guard.All.Count == 0) return;
            bool all = Everyone;
            foreach (var guard in Guard.All)
            {
                if (!all && !IsChosen(GroupOf(guard.Duty))) continue;
                guard.Give(order, place, target);
                if (order != Order.Attack && guard.TryGetComponent<Figure>(out var figure)) figure.Play(Gesture.Salute);
            }
            Said?.Invoke(Receivers(", ") + ": " + words);
        }

        /// Who gets the next order, for the screen.
        public string Receivers(string between)
        {
            if (Everyone) return "All guards";
            string who = "";
            for (int i = 0; i < Groups; i++)
                if (chosen[i]) who += (who.Length > 0 ? between : "") + names[i];
            return who;
        }

        void ShowMarker(Vector3 place, Color colour, Transform target = null)
        {
            if (markers[nextMarker] == null) markers[nextMarker] = OrderMarker.Create();
            markers[nextMarker].Show(place, colour, target);
            nextMarker = (nextMarker + 1) % markers.Length;
        }

        // ---- What the commander looks at

        /// By angle only, so it costs no physics.
        Threat FindAimed()
        {
            if (eye == null) return null;
            Vector3 from = eye.transform.position, way = eye.transform.forward;
            Threat best = null;
            float closest = 1;
            foreach (var threat in Threat.All)
            {
                if (!threat.Alive || threat.Hidden) continue;
                Vector3 to = threat.Position + Vector3.up * 1.1f - from;
                float along = Vector3.Dot(to, way);
                if (along < 0.5f || along > AimReach) continue;
                // Off the middle of the view, as a share of what still counts as aiming at him.
                float off = (to - way * along).magnitude / Mathf.Max(0.9f, along * 0.07f);
                if (off < closest) { closest = off; best = threat; }
            }
            return best;
        }

        /// Walkable ground where he looks. One ray, only when an order is given.
        bool LookedAt(out Vector3 place)
        {
            place = default;
            var ray = new Ray(eye.transform.position, eye.transform.forward);
            float closest = float.MaxValue;
            RaycastHit seen = default;
            foreach (var hit in Physics.RaycastAll(ray, GroundReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= closest || hit.transform.IsChildOf(transform)) continue;
                if (hit.collider.GetComponentInParent<Guard>() != null || hit.collider.GetComponentInParent<King>() != null) continue;
                closest = hit.distance;
                seen = hit;
            }
            if (closest == float.MaxValue) return false;

            // Looking at a tree or wall means the ground in front of it.
            bool flat = seen.normal.y > 0.6f;
            Vector3 point = flat ? seen.point : seen.point - ray.direction * 0.5f;
            if (NavMesh.SamplePosition(point, out var near, flat ? 2.5f : 5, NavMesh.AllAreas)) { place = near.position; return true; }
            place = point;
            return false;
        }
    }
}
