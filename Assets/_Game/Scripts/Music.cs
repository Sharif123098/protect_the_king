using UnityEngine;

namespace ProtectTheKing
{
    /// The night as one hears it: wind, crickets that fall silent before something happens, and music that grows with the danger. Sits beside the SoundPlayer.
    public sealed class Music : MonoBehaviour
    {
        /// One endless sound whose loudness follows a wish.
        sealed class Layer
        {
            readonly AudioSource source;
            readonly Bed bed;
            readonly float most, start;
            float level;

            public Layer(Transform home, Bed bed, float most, float side = 0, float start = 0, float pitch = 1)
            {
                source = new GameObject(bed.ToString()).AddComponent<AudioSource>();
                source.transform.SetParent(home, false);
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0;
                source.panStereo = side;
                source.pitch = pitch;
                source.priority = 20;
                source.volume = 0;
                this.bed = bed;
                this.most = most;
                this.start = start;
            }

            public float Level => level;
            /// Rise and fall: how much of the whole way in a second.
            public void Follow(float wish, float rise, float fall, float dt)
            {
                level = Mathf.MoveTowards(level, wish, (wish > level ? rise : fall) * dt);
                bool sounds = level > 0.001f;
                if (sounds != source.isPlaying)
                {
                    if (!sounds) source.Stop();
                    else
                    {
                        if (source.clip == null) source.clip = SoundPlayer.Instance.Get(bed);
                        if (source.clip == null) { level = 0; return; } // still being made
                        source.time = start * source.clip.length;
                        source.Play();
                    }
                }
                if (sounds) source.volume = level * level * most; // squared: that is how the ear counts
            }
        }

        Layer windLeft, windRight, crickets, drone, strings, drums;
        Transform ear;
        Life commander;
        float dread, nextOwl, nextCall, nextBeat, nextBreath, fightBegan = -100, stung = -100, drumsAt, horn = -1;
        bool fighting, over;

        /// How loud the layers are now: wind, crickets, drone, strings, drums.
        public (float wind, float crickets, float drone, float strings, float drums) Levels => (windLeft.Level, crickets.Level, drone.Level, strings.Level, drums.Level);

        void Awake()
        {
            windLeft = new Layer(transform, Bed.Wind, 0.34f, -0.7f);
            windRight = new Layer(transform, Bed.Wind, 0.34f, 0.7f, 0.45f, 0.93f);
            crickets = new Layer(transform, Bed.Crickets, 0.3f, 0.15f);
            drone = new Layer(transform, Bed.Drone, 0.5f);
            strings = new Layer(transform, Bed.Strings, 0.3f);
            drums = new Layer(transform, Bed.Drums, 0.45f);
            nextOwl = Random.Range(12, 35);
            nextCall = Random.Range(60, 130);
        }

        void OnEnable()
        {
            Ambushes.Sprung += OnSprung;
            Ambushes.Over += OnOver;
            Journey.Ended += OnEnded;
            Journey.Revived += OnRevived;
        }

        void OnDisable()
        {
            Ambushes.Sprung -= OnSprung;
            Ambushes.Over -= OnOver;
            Journey.Ended -= OnEnded;
            Journey.Revived -= OnRevived;
        }

        void OnSprung(Vector3 place)
        {
            float now = Time.timeSinceLevelLoad;
            fightBegan = now;
            drumsAt = now + 0.9f;
            // Not every time, so that one never waits for it.
            if (now < 3 || now - stung < 50 || Random.value < 0.3f) return;
            stung = now;
            Sounds.Play(Noise.Sting, 0.9f);
        }

        void OnOver()
        {
            float now = Time.timeSinceLevelLoad;
            if (!over && now > 3 && now - fightBegan > 6) Sounds.Play(Noise.Release, 0.9f);
            nextOwl = Mathf.Max(nextOwl, now + Random.Range(20, 40));
        }

        void OnRevived() { over = false; Sounds.Play(Noise.Horn, 0.7f); }

        void OnEnded(Outcome how)
        {
            over = true;
            if (how == Outcome.Lost) Sounds.Play(Noise.Lost);
            else { Sounds.Play(Noise.Horn); horn = Time.unscaledTime + 3; }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f), now = Time.timeSinceLevelLoad;
            var ambushes = Ambushes.Instance;
            fighting = ambushes != null && ambushes.Fighting && !over;
            float danger = ambushes == null || over ? 0 : fighting ? 1 : ambushes.Dread;
            dread = Mathf.MoveTowards(dread, danger, dt * (danger > dread ? 0.5f : 0.15f));

            float wind = 1 - 0.3f * dread;
            windLeft.Follow(wind, 0.25f, 0.2f, dt);
            windRight.Follow(wind, 0.25f, 0.2f, dt);
            // The smallest dread silences them at once: whoever listens is warned.
            crickets.Follow(danger < 0.1f && !over ? 1 : 0, 0.1f, 1.6f, dt);
            drone.Follow(fighting ? 0.75f : Mathf.InverseLerp(0.15f, 1, dread), 0.3f, 0.12f, dt);
            bool loud = fighting && now > drumsAt;
            strings.Follow(loud ? 1 : dread > 0.8f && !fighting ? 0.35f : 0, 0.8f, 0.3f, dt);
            drums.Follow(loud ? 1 : 0, 2.5f, 0.45f, dt);

            Heart(now);
            if (horn > 0 && Time.unscaledTime > horn) { horn = -1; Sounds.Play(Noise.Won); }
            if (over) return;
            if (now > nextOwl) { nextOwl = now + Random.Range(28, 75); if (danger < 0.1f) FarOff(Noise.Owl, 24, 38, 2); }
            if (now > nextCall) { nextCall = now + Random.Range(70, 170); if (!fighting && danger < 0.5f) FarOff(Noise.FarCall, 40, 60, 3); }
        }

        void Heart(float now)
        {
            if (commander == null && Commander.Instance != null) Commander.Instance.TryGetComponent(out commander);
            float share = commander != null ? commander.Share : 1, weak = commander != null && commander.Standing ? Mathf.InverseLerp(0.42f, 0.1f, share) : 0;
            float fear = over ? 0 : Mathf.Max(weak, Mathf.InverseLerp(0.35f, 1, dread) * (fighting ? 0.35f : 0.75f));
            if (fear > 0.02f && now >= nextBeat)
            {
                nextBeat = now + Mathf.Lerp(1.1f, 0.55f, fear);
                Sounds.Play(Noise.Heartbeat, 0.15f + 0.6f * fear);
            }
            if (weak > 0 && now >= nextBreath)
            {
                nextBreath = now + Mathf.Lerp(2.6f, 1.95f, weak);
                Sounds.Play(Noise.Breath, 0.4f + 0.6f * weak);
            }
        }

        /// Somewhere in the dark around the commander.
        void FarOff(Noise noise, float near, float far, float volume)
        {
            if (ear == null) { if (Camera.main == null) return; ear = Camera.main.transform; }
            float angle = Random.Range(0, Mathf.PI * 2), away = Random.Range(near, far);
            Sounds.Play(noise, ear.position + new Vector3(Mathf.Sin(angle) * away, Random.Range(1, 7), Mathf.Cos(angle) * away), volume);
        }
    }
}
