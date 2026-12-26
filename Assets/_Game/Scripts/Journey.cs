using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProtectTheKing
{
    public enum Outcome { Walking, Won, Lost }

    /// The whole journey: won when the king reaches his throne, lost when he or the commander dies.
    /// Resting places on the way keep a defeat from costing everything.
    [DefaultExecutionOrder(-200)] // everybody has to stand in his place before the others start
    public sealed class Journey : MonoBehaviour
    {
        const int Stages = 8; // the way is divided into so many parts by the resting places
        const float Beat = 0.5f, Quiet = 6, Around = 30, Pause = 1.5f; // seconds, seconds, metres, seconds

        public static Journey Instance { get; private set; }
        public static event Action<Outcome> Ended;
        /// The king has come to a resting place in peace: everybody is well again.
        public static event Action Rested;
        /// Where on the RoyalPath this try began: 0, or the last resting place after a defeat.
        public static int Began { get; private set; }
        /// The resting place reached last, as a point of the RoyalPath.
        public static int Resting { get; private set; }

        public Outcome Outcome { get; private set; }
        /// Whose death ended it, or null.
        public Life Victim { get; private set; }
        /// Won or lost: nobody is hurt any more.
        public static bool Over => Instance != null && Instance.Outcome != Outcome.Walking;
        /// Enter was pressed: the world is being loaded anew.
        public bool Leaving { get; private set; }

        float nextLook, endedAt, leaveAt;

        /// Static things outlive the play mode when the Editor does not reload its scripts.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => Began = Resting = 0;

        void Awake() => Instance = this;
        void OnEnable() => Life.Fell += OnFell;
        void OnDisable() => Life.Fell -= OnFell;

        void Start() { if (Began > 0) Gather(Began); }

        void Update()
        {
            if (Outcome != Outcome.Walking)
            {
                float now = Time.unscaledTime;
                if (Leaving) { if (now >= leaveAt) Reload(); }
                else if (now >= endedAt + Pause && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) TryAgain();
                return;
            }
            if (Time.time < nextLook) return;
            nextLook = Time.time + Beat;
            var king = King.Instance;
            if (king == null) return;
            if (king.State == KingState.Arrived) { End(Outcome.Won); return; }
            if (Guard.Alarmed || king.State == KingState.Afraid || (Ambushes.Instance != null && Ambushes.Instance.Fighting)) return;
            Mend();
            Rest(king);
        }

        void OnFell(Life who)
        {
            if (who.Who == Who.Guard || Outcome != Outcome.Walking) return;
            Victim = who;
            End(Outcome.Lost);
        }

        void End(Outcome how)
        {
            Outcome = how;
            endedAt = Time.unscaledTime;
            StopPlayer();
            Ended?.Invoke(how);
        }

        // ---- Rest

        /// Wounds close slowly while it is calm.
        static void Mend()
        {
            foreach (var life in Life.All)
                if (life.Standing && life.Share < 1 && Time.time > life.HurtAt + Quiet)
                    life.Heal(life.Full * Beat * (life.Who == Who.Commander ? 0.025f : 0.012f));
        }

        static void Rest(King king)
        {
            var path = RoyalPath.Instance;
            if (path == null) return;
            int stage = Mathf.Max(20, path.Count / Stages), place = king.PathIndex / stage * stage;
            if (place <= Resting || path.Count - place < stage / 2) return;
            Resting = place;
            foreach (var life in Life.All)
                if (life.Standing) life.Heal(life.Full);
            for (int i = Guard.Fallen.Count - 1; i >= 0; i--) // whoever gets up leaves the list
            {
                var guard = Guard.Fallen[i];
                if ((guard.Position - king.Position).sqrMagnitude < Around * Around) guard.Life.Heal(guard.Life.Full);
            }
            Rested?.Invoke();
        }

        // ---- Another try

        /// After a defeat from the last resting place, after a victory from the village.
        public void TryAgain()
        {
            if (Outcome == Outcome.Walking || Leaving) return;
            Leaving = true;
            leaveAt = Time.unscaledTime + 0.6f; // the screen darkens first
            if (Outcome == Outcome.Won) Resting = 0;
            Began = Resting;
        }

        static void Reload()
        {
            Time.timeScale = 1;
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            // Also works for a scene that is not in the build list.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        /// Puts king, guards and commander at a point of the path, in the order in which they set out.
        void Gather(int at)
        {
            var path = RoyalPath.Instance;
            var king = King.Instance;
            if (path == null || king == null) return;
            Vector3 from = king.Position, forward = Walker.Flat(king.transform.forward).normalized, right = new Vector3(forward.z, 0, -forward.x);
            foreach (var guard in Guard.All)
            {
                Vector3 off = guard.Position - from;
                int index = Mathf.Clamp(at + Mathf.RoundToInt(Vector3.Dot(off, forward) / 2), 0, path.Count - 1);
                Vector3 way = path.Direction(index), aside = new Vector3(way.z, 0, -way.x) * Mathf.Sign(Vector3.Dot(off, right));
                guard.transform.SetPositionAndRotation(Guard.WalkOut(path[index], aside, Mathf.Abs(Vector3.Dot(off, right)), false), Quaternion.LookRotation(way));
            }
            king.Begin(at);

            var player = GameObject.FindWithTag("Player");
            if (player == null) return;
            bool walks = player.TryGetComponent<CharacterController>(out var body) && body.enabled;
            if (walks) body.enabled = false; // it would put him back
            player.transform.SetPositionAndRotation(path[at - 3] + Vector3.up * 1.1f, Quaternion.LookRotation(path.Direction(at)));
            if (walks) body.enabled = true;
        }

        static void StopPlayer()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent<PlayerMovement>(out var movement)) movement.enabled = false;
        }
    }
}
