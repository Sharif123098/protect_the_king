using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace ProtectTheKing
{
    /// Has all sounds made beside the game when it starts, and plays them through a handful of voices. Commander creates it.
    public sealed class SoundPlayer : MonoBehaviour
    {
        const int WorldVoices = 12, HeadVoices = 4, SameAtOnce = 3;
        const float Reach = 45, Near = 0.0004f; // m; what is quieter than this is not played

        struct Job { public bool isBed; public Bed bed; public Noise noise; public int version; }

        public static SoundPlayer Instance { get; private set; }

        // Kept over a new try, so that they are made only once.
        static readonly int kinds = Enum.GetValues(typeof(Noise)).Length;
        static readonly AudioClip[][] clips = new AudioClip[kinds][];
        static readonly AudioClip[] beds = new AudioClip[Enum.GetValues(typeof(Bed)).Length];

        readonly AudioSource[] voices = new AudioSource[WorldVoices + HeadVoices];
        readonly AudioLowPassFilter[] dulls = new AudioLowPassFilter[WorldVoices];
        readonly Noise[] playing = new Noise[WorldVoices + HeadVoices];
        readonly float[] loudness = new float[WorldVoices + HeadVoices], until = new float[WorldVoices + HeadVoices];
        readonly int[] lastVersion = new int[kinds];
        readonly float[] lastTime = new float[kinds];
        Transform ear;

        /// Everything is made.
        public bool Ready { get; private set; }
        public AudioClip Get(Bed bed) => beds[(int)bed];
        /// How many sounds are to be heard now.
        public int Busy { get { int n = 0; foreach (float t in until) if (t > Time.unscaledTime) n++; return n; } }

        public static void Create(Transform ear)
        {
            if (Instance != null) return;
            var player = new GameObject("Sounds").AddComponent<SoundPlayer>();
            player.ear = ear;
            player.gameObject.AddComponent<Music>();
        }

        void Awake()
        {
            Instance = this;
            var falloff = new AnimationCurve();
            for (int i = 0; i <= 12; i++) falloff.AddKey(new Keyframe(i / 12f, Fades(i / 12f)));
            for (int i = 0; i < falloff.length; i++) falloff.SmoothTangents(i, 0);
            for (int i = 0; i < voices.Length; i++)
            {
                bool world = i < WorldVoices;
                var voice = new GameObject(world ? "World " + i : "Head " + i).AddComponent<AudioSource>();
                voice.transform.SetParent(transform, false);
                voice.playOnAwake = false;
                voice.dopplerLevel = 0;
                voice.spatialBlend = world ? 1 : 0;
                voice.priority = world ? 100 : 40;
                if (world)
                {
                    voice.spread = 25;
                    voice.rolloffMode = AudioRolloffMode.Custom;
                    voice.SetCustomCurve(AudioSourceCurveType.CustomRolloff, falloff);
                    dulls[i] = voice.gameObject.AddComponent<AudioLowPassFilter>();
                }
                voices[i] = voice;
            }
            StartForge();
        }

        void OnDestroy()
        {
            stop = true;
            wake?.Set();
            if (Instance == this) Instance = null;
        }

        // ---- Making the sounds

        readonly Queue<Job> jobs = new Queue<Job>();
        SoundForge forge;
        AutoResetEvent wake;
        volatile bool stop, made;
        volatile string trouble;
        Job job;

        void StartForge()
        {
            // What is needed first comes first.
            void Bed(Bed bed) { if (beds[(int)bed] == null) jobs.Enqueue(new Job { isBed = true, bed = bed }); }
            void Noise(Noise noise)
            {
                var all = clips[(int)noise] ??= new AudioClip[SoundForge.Versions(noise)];
                for (int v = 0; v < all.Length; v++) if (all[v] == null) jobs.Enqueue(new Job { noise = noise, version = v });
            }
            Bed(ProtectTheKing.Bed.Wind);
            Noise(ProtectTheKing.Noise.Step);
            Bed(ProtectTheKing.Bed.Crickets);
            foreach (var noise in new[] { ProtectTheKing.Noise.Swing, ProtectTheKing.Noise.WoodHit, ProtectTheKing.Noise.TwigSnap, ProtectTheKing.Noise.Rustle }) Noise(noise);
            foreach (Bed bed in Enum.GetValues(typeof(Bed))) if (bed != ProtectTheKing.Bed.Wind && bed != ProtectTheKing.Bed.Crickets) Bed(bed);
            var before = new HashSet<Job>(jobs);
            foreach (Noise noise in Enum.GetValues(typeof(Noise)))
            {
                var first = new Job { noise = noise };
                if (!before.Contains(first)) Noise(noise);
            }
            if (jobs.Count == 0) { Ready = true; return; }

            forge = new SoundForge();
            wake = new AutoResetEvent(false);
            job = jobs.Dequeue();
            new Thread(Work) { IsBackground = true, Priority = System.Threading.ThreadPriority.Lowest, Name = "Sounds" }.Start();
        }

        /// Beside the game: makes one sound, then waits until it has been taken.
        void Work()
        {
            try
            {
                while (!stop)
                {
                    if (job.isBed) forge.Make(job.bed); else forge.Make(job.noise, job.version);
                    made = true;
                    wake.WaitOne();
                }
            }
            catch (Exception e) { trouble = e.ToString(); }
        }

        void Update()
        {
            if (Ready) return;
            if (trouble != null) { Debug.LogError("No sounds: " + trouble); Ready = true; return; }
            if (!made) return;
            made = false;
            var clip = AudioClip.Create(job.isBed ? job.bed.ToString() : job.noise.ToString(), forge.Count, 1, forge.Rate, false);
            clip.SetData(new ReadOnlySpan<float>(forge.Out, 0, forge.Count), 0);
            if (job.isBed) beds[(int)job.bed] = clip; else clips[(int)job.noise][job.version] = clip;
            if (jobs.Count > 0) job = jobs.Dequeue(); else { stop = Ready = true; forge = null; }
            wake.Set();
        }

        // ---- Playing them

        /// How loud each is by nature, next to the others.
        static float Natural(Noise noise)
        {
            switch (noise)
            {
                case Noise.StalkerAttack: case Noise.RootfiendAttack: case Noise.RootfiendDie: case Noise.WraithAttack: case Noise.Sting: case Noise.GunShot: return 1;
                case Noise.ThiefAttack: case Noise.StalkerDie: case Noise.WraithDie: case Noise.Won: case Noise.Lost: case Noise.Horn: case Noise.CommanderHurt: case Noise.Parry: case Noise.ZombieAttack: return 0.85f;
                case Noise.ThiefCall: case Noise.WraithCall: case Noise.TwigSnap: case Noise.ZombieCall: case Noise.BowShot: case Noise.HorseCall: case Noise.Thunder: return 0.65f;
                case Noise.Rustle: case Noise.Swing: case Noise.Owl: case Noise.Release: case Noise.LightsDie: case Noise.HelpUp: case Noise.GunLoad: return 0.5f;
                case Noise.Whisper: case Noise.FarCall: case Noise.Breath: return 0.45f;
                case Noise.BowDraw: case Noise.Gnaw: case Noise.Snore: case Noise.Scrape: return 0.4f;
                case Noise.Steam: return 0.55f;
                case Noise.Chuff: return 0.5f;
                case Noise.Step: case Noise.Hoof: return 0.35f;
                case Noise.CartRoll: return 0.3f;
                default: return 0.75f;
            }
        }

        /// What is left of a sound at a part of its reach.
        static float Fades(float far) { float d = far * 6.4f; return (1 / (1 + d * d) + 0.12f * (1 - far)) / 1.12f * Mathf.Clamp01((1 - far) * 5); }

        public void InWorld(Noise noise, Vector3 at, float volume)
        {
            if (ear == null) return;
            float reach = Reach * Mathf.Clamp(volume, 1, 3), away = Vector3.Distance(ear.position, at);
            if (away >= reach) return;
            float loud = Natural(noise) * Mathf.Min(volume, 1), heard = loud * Fades(away / reach);
            if (heard < Near) return;
            var voice = Take(0, WorldVoices, noise, heard, out int which);
            if (voice == null) return;
            voice.transform.position = at;
            voice.maxDistance = reach;
            // The fog swallows the high tones first.
            dulls[which].cutoffFrequency = 16000 * Mathf.Exp(-away / 15) + 900;
            Begin(voice, loud);
        }

        public void InHead(Noise noise, float volume)
        {
            float loud = Natural(noise) * Mathf.Clamp01(volume);
            var voice = Take(WorldVoices, voices.Length, noise, loud, out _);
            if (voice != null) Begin(voice, loud);
        }

        /// A free voice with one of the sounds, or that of a much quieter one.
        AudioSource Take(int from, int to, Noise noise, float heard, out int which)
        {
            which = -1;
            var all = clips[(int)noise];
            float now = Time.unscaledTime;
            if (all == null || now - lastTime[(int)noise] < 0.03f) return null; // the same twice in one moment is only louder
            int same = 0;
            float quietest = heard;
            for (int i = from; i < to; i++)
            {
                if (now >= until[i]) { if (which < 0 || quietest >= 0) { which = i; quietest = -1; } continue; }
                if (playing[i] == noise) same++;
                if (loudness[i] < quietest) { quietest = loudness[i]; which = i; }
            }
            if (which < 0 || same >= SameAtOnce) return null;
            int version = UnityEngine.Random.Range(0, all.Length);
            if (version == lastVersion[(int)noise]) version = (version + 1) % all.Length;
            var clip = all[version];
            if (clip == null) return null; // not made yet
            lastVersion[(int)noise] = version;
            lastTime[(int)noise] = now;
            playing[which] = noise;
            loudness[which] = heard;
            var voice = voices[which];
            voice.Stop();
            voice.clip = clip;
            voice.pitch = noise == Noise.Won || noise == Noise.Lost || noise == Noise.Horn ? 1 : UnityEngine.Random.Range(0.94f, 1.07f) * SlowMotion.Pitch;
            until[which] = now + clip.length / voice.pitch;
            return voice;
        }

        static void Begin(AudioSource voice, float loud)
        {
            voice.volume = loud * UnityEngine.Random.Range(0.88f, 1);
            voice.Play();
        }
    }
}
