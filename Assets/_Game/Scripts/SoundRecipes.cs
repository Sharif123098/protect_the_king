namespace ProtectTheKing
{
    /// Long sounds that run round and round.
    public enum Bed { Wind, Crickets, Drone, Strings, Drums, Reel, Air }

    /// What every sound of the game is made of.
    public sealed partial class SoundForge
    {
        // Samples in a second. Dull sounds need fewer, which saves memory.
        const int Low = 11025, Plain = 13500, Clear = 22050, Bright = 30000;

        /// How many different versions of a sound there are.
        public static int Versions(Noise noise)
        {
            switch (noise)
            {
                case Noise.Horn: case Noise.Won: case Noise.Lost: case Noise.Heartbeat: case Noise.Release: return 1;
                case Noise.LightsDie: case Noise.Owl: case Noise.Breath: case Noise.HelpUp: case Noise.RootfiendDie: case Noise.StalkerDie: case Noise.WraithDie: case Noise.Parry: case Noise.BowDraw: case Noise.GunLoad: return 2;
                case Noise.Step: case Noise.FleshHit: case Noise.SteelHit: case Noise.Swing: case Noise.CrawlerCall: case Noise.CrawlerAttack: case Noise.ZombieCall: case Noise.HorseCall: case Noise.Hoof: return 4;
                case Noise.Laugh: return 5;
                default: return 3;
            }
        }

        static int RateOf(Noise noise)
        {
            switch (noise)
            {
                case Noise.SteelHit: case Noise.Parry: case Noise.TwigSnap: case Noise.Glass: case Noise.Coins: return Bright;
                case Noise.CrawlerCall: case Noise.CrawlerAttack: case Noise.CrawlerHurt: case Noise.WraithAttack: case Noise.Rustle: case Noise.Whisper: case Noise.Swing: case Noise.Step: case Noise.BowDraw: case Noise.BowShot: case Noise.GunShot: case Noise.GunLoad: case Noise.HorseCall: return Clear;
                case Noise.Won: case Noise.Lost: case Noise.Release: case Noise.Heartbeat: case Noise.Owl: case Noise.FarCall: case Noise.CartRoll: case Noise.Thunder: return Low;
                default: return Plain;
            }
        }

        static readonly float[] pitches = { 1, 0.89f, 1.12f, 0.95f }; // of the versions

        public void Make(Bed bed)
        {
            switch (bed)
            {
                case Bed.Wind: Wind(); break;
                case Bed.Crickets: Crickets(); break;
                case Bed.Drone: Drone(); break;
                case Bed.Strings: Strings(); break;
                case Bed.Reel: Reel(); break;
                case Bed.Air: EveningAir(); break;
                default: Drums(); break;
            }
        }

        /// Leaves the sound in Out, Count samples long.
        public void Make(Noise noise, int version)
        {
            Begin(RateOf(noise), (uint)((int)noise * 31 + version * 7 + 1));
            float v = pitches[version % pitches.Length] * Dice(0.97f, 1.03f);
            switch (noise)
            {
                case Noise.CrawlerCall: CrawlerCall(v); break;
                case Noise.CrawlerAttack: CrawlerAttack(v); break;
                case Noise.CrawlerHurt: CrawlerHurt(v); break;
                case Noise.CrawlerDie: CrawlerDie(v); break;
                case Noise.StalkerCall: StalkerCall(v, version); break;
                case Noise.StalkerAttack: StalkerAttack(v); break;
                case Noise.StalkerHurt: StalkerHurt(v); break;
                case Noise.StalkerDie: StalkerDie(v); break;
                case Noise.RootfiendCall: RootfiendCall(v); break;
                case Noise.RootfiendAttack: RootfiendAttack(v); break;
                case Noise.RootfiendHurt: RootfiendHurt(v); break;
                case Noise.RootfiendDie: RootfiendDie(v); break;
                case Noise.WraithCall: WraithCall(v); break;
                case Noise.WraithAttack: WraithAttack(v); break;
                case Noise.WraithHurt: WraithHurt(v); break;
                case Noise.WraithDie: WraithDie(v); break;
                case Noise.TwigSnap: TwigSnap(v, version); break;
                case Noise.Rustle: Rustle(v); break;
                case Noise.Whisper: Whisper(v); break;
                case Noise.LightsDie: LightsDie(v); break;
                case Noise.Swing: Swing(v); break;
                case Noise.SteelHit: SteelHit(v); break;
                case Noise.Parry: Parry(v); break;
                case Noise.FleshHit: FleshHit(v); break;
                case Noise.WoodHit: WoodHit(v); break;
                case Noise.ShieldBlock: ShieldBlock(v); break;
                case Noise.ManHurt: ManHurt(v, version); break;
                case Noise.ManFalls: ManFalls(v); break;
                case Noise.CommanderHurt: CommanderHurt(v); break;
                case Noise.HelpUp: HelpUp(v); break;
                case Noise.Horn: HornCall(); break;
                case Noise.Won: Won(); break;
                case Noise.Lost: Lost(); break;
                case Noise.Step: FootStep(v); break;
                case Noise.Heartbeat: Heartbeat(); break;
                case Noise.Breath: Breath(v); break;
                case Noise.Owl: Owl(v, version); break;
                case Noise.FarCall: FarCall(v, version); break;
                case Noise.Sting: Sting(v, version); break;
                case Noise.Release: Release(); break;
                default: MakeMore(noise, v, version); break;
            }
            Trim();
        }

        // ---------------------------------------------------------------- Crawler: a starved throat, more rattle than voice

        void CrawlerCall(float v)
        {
            float l = Dice(1.05f, 1.5f);
            // So slow that every beat of the cords is heard alone.
            Throat(0, l, 0.9f, new Voice { Size = 1.12f * v, Front = 0.35f, Rough = 0.3f, Breath = 0.16f, Drive = 2.6f, Double = 0.3f },
                new Line(0, 24 * v, l * 0.35f, 38 * v, l * 0.7f, 27 * v, l, 17), new Line(0, 0.15f, l * 0.5f, 0.75f, l, 0.3f), new Line(0, 0, 0.09f, 0.8f, l * 0.6f, 1, l, 0));
            Throat(l * 0.45f, l * 0.55f, 0.3f, new Voice { Size = 1.3f, Front = 0.6f, Rough = 0.08f, Breath = 0.5f, Drive = 1.4f },
                new Line(0, 430 * v, l * 0.3f, 640 * v, l * 0.55f, 510 * v), new Line(0, 0.2f, l * 0.55f, 0.6f), new Line(0, 0, l * 0.3f, 1, l * 0.55f, 0));
            Ticks(0.05f, l * 0.8f, 0.22f, new Line(0, 7, l * 0.5f, 22, l, 5), 1500, 3600, 0.004f, 0.35f);
            Finish(0.3f);
        }

        void CrawlerAttack(float v)
        {
            float l = Dice(0.6f, 0.78f);
            Throat(0, l, 0.9f, new Voice { Size = 1.25f * v, Front = 0.25f, Edge = 1, Rough = 0.12f, Breath = 0.3f, Drive = 1.8f, Growl = 0.45f, GrowlRate = 47, Double = 0.35f },
                new Line(0, 380 * v, 0.1f, 880 * v, l * 0.55f, 760 * v, l, 300 * v), new Line(0, 0.1f, 0.12f, 1, l, 0.45f), new Line(0, 0, 0.035f, 1, l * 0.6f, 0.9f, l, 0));
            Throat(0.02f, l * 0.9f, 0.45f, new Voice { Size = 0.95f, Rough = 0.25f, Breath = 0.3f, Drive = 3 },
                new Line(0, 95 * v, l, 60), new Line(0, 0.5f, l, 0.9f), new Line(0, 0, 0.05f, 1, l * 0.9f, 0));
            Air(0, l, 0.35f, new Line(0, 2600, l * 0.4f, 4200, l, 2500), 1.6f, new Line(0, 0, 0.05f, 1, l, 0));
            Finish(0.36f);
        }

        void CrawlerHurt(float v)
        {
            float l = Dice(0.3f, 0.42f);
            Throat(0, l, 1, new Voice { Size = 1.3f * v, Front = 0.3f, Edge = 1, Rough = 0.12f, Breath = 0.25f, Drive = 1.3f, Growl = 0.35f, GrowlRate = 58, Double = 0.2f },
                new Line(0, 620 * v, 0.05f, 930 * v, l, 330 * v), new Line(0, 0.3f, 0.06f, 0.95f, l, 0.2f), new Line(0, 0, 0.015f, 1, l * 0.5f, 0.6f, l, 0));
            Ticks(l * 0.4f, 0.2f, 0.25f, new Line(0, 45), 1400, 3000, 0.005f, 0.4f);
            Finish(0.32f);
        }

        void CrawlerDie(float v)
        {
            float l = Dice(1.5f, 1.8f);
            Throat(0, l * 0.5f, 0.9f, new Voice { Size = 1.2f * v, Front = 0.25f, Edge = 0.7f, Rough = 0.14f, Breath = 0.3f, Drive = 1.8f, Double = 0.45f, Growl = 0.4f, GrowlRate = 26 },
                new Line(0, 520 * v, 0.08f, 860 * v, l * 0.5f, 140), new Line(0, 0.4f, 0.1f, 1, l * 0.5f, 0.3f), new Line(0, 0, 0.03f, 1, l * 0.3f, 0.8f, l * 0.5f, 0));
            // The last air bubbles out.
            Throat(l * 0.35f, l * 0.65f, 0.9f, new Voice { Size = 1.05f, Rough = 0.42f, Breath = 0.2f, Drive = 2.6f, Double = 0.4f },
                new Line(0, 60, l * 0.3f, 27, l * 0.65f, 9), new Line(0, 0.7f, l * 0.65f, 0.1f), new Line(0, 0, 0.12f, 0.9f, l * 0.4f, 0.6f, l * 0.65f, 0));
            Air(l * 0.4f, l * 0.6f, 0.25f, new Line(0, 1500, l * 0.6f, 600), 2, new Line(0, 0, 0.15f, 1, l * 0.6f, 0), 0.6f, 14);
            Finish(0.3f);
        }

        // ---------------------------------------------------------------- Stalker: a huge chest behind a dead skull

        void StalkerCall(float v, int version)
        {
            float l = Dice(2.1f, 2.6f), top = version == 1 ? 470 : 610;
            // Like a stag at night, only that no stag sounds so torn.
            Throat(0, l, 0.75f, new Voice { Size = 0.82f * v, Front = 0.1f, Rough = 0.045f, Breath = 0.22f, Drive = 2.2f, Shiver = 0.03f, ShiverRate = 6.5f, Double = 0.25f },
                new Line(0, 150 * v, l * 0.22f, 280 * v, l * 0.45f, top * v, l * 0.72f, top * 0.93f * v, l, 170 * v), new Line(0, 0.05f, l * 0.45f, 0.8f, l * 0.75f, 0.6f, l, 0.1f),
                new Line(0, 0, l * 0.18f, 0.55f, l * 0.5f, 1, l * 0.8f, 0.7f, l, 0));
            Throat(0, l, 0.6f, new Voice { Size = 0.55f * v, Rough = 0.2f, Breath = 0.2f, Drive = 2.6f, Growl = 0.6f, GrowlRate = 19 },
                new Line(0, 46, l * 0.5f, 62, l, 38), new Line(0, 0.2f, l * 0.5f, 0.7f, l, 0.2f), new Line(0, 0, l * 0.12f, 1, l * 0.7f, 0.7f, l, 0));
            Forest(0.4f, 1, 0.3f);
            Finish(0.3f);
        }

        void StalkerAttack(float v)
        {
            float l = Dice(1.15f, 1.45f);
            Throat(0, l, 1, new Voice { Size = 0.6f * v, Edge = 0.5f, Rough = 0.17f, Breath = 0.4f, Drive = 2.6f, Growl = 0.55f, GrowlRate = 27, Double = 0.45f },
                new Line(0, 72 * v, 0.2f, 132 * v, l * 0.6f, 104 * v, l, 52), new Line(0, 0.1f, 0.22f, 1, l * 0.7f, 0.9f, l, 0.2f), new Line(0, 0, 0.07f, 0.9f, l * 0.6f, 1, l, 0));
            Throat(0.05f, l * 0.85f, 0.55f, new Voice { Size = 0.8f * v, Edge = 0.6f, Rough = 0.12f, Breath = 0.3f, Drive = 1.8f, Growl = 0.3f, GrowlRate = 41 },
                new Line(0, 190 * v, 0.2f, 330 * v, l * 0.85f, 150), new Line(0, 0.3f, 0.2f, 1, l * 0.85f, 0.4f), new Line(0, 0, 0.12f, 1, l * 0.5f, 0.6f, l * 0.85f, 0));
            Air(0, l, 0.3f, new Line(0, 700, 0.25f, 1700, l, 600), 1.2f, new Line(0, 0, 0.12f, 1, l, 0), 0.4f, 28);
            Thud(0.03f, 0.35f, 80, 38, 0.28f, 0);
            Forest(0.18f, 0.35f);
            Finish(0.4f);
        }

        void StalkerHurt(float v)
        {
            float l = Dice(0.45f, 0.6f);
            Throat(0, l, 1, new Voice { Size = 0.66f * v, Rough = 0.14f, Breath = 0.35f, Drive = 3.4f, Growl = 0.4f, GrowlRate = 33, Double = 0.3f },
                new Line(0, 150 * v, 0.06f, 235 * v, l, 82), new Line(0, 0.2f, 0.07f, 0.95f, l, 0.15f), new Line(0, 0, 0.025f, 1, l * 0.5f, 0.7f, l, 0));
            Air(0, l, 0.3f, new Line(0, 1300, l, 500), 1.4f, new Line(0, 0, 0.03f, 1, l, 0));
            Finish(0.35f);
        }

        void StalkerDie(float v)
        {
            float l = Dice(2.2f, 2.6f);
            Throat(0, l, 1, new Voice { Size = 0.62f * v, Rough = 0.16f, Breath = 0.4f, Drive = 3.4f, Growl = 0.6f, GrowlRate = 21, Double = 0.5f },
                new Line(0, 120 * v, 0.2f, 215 * v, l * 0.4f, 120, l, 24), new Line(0, 0.3f, 0.2f, 1, l * 0.5f, 0.6f, l, 0.05f), new Line(0, 0, 0.05f, 1, l * 0.45f, 0.8f, l * 0.8f, 0.4f, l, 0));
            Throat(0.05f, l * 0.55f, 0.4f, new Voice { Size = 0.9f, Rough = 0.07f, Breath = 0.3f, Drive = 2.4f, Shiver = 0.05f, ShiverRate = 8 },
                new Line(0, 300 * v, 0.25f, 520 * v, l * 0.55f, 150), new Line(0, 0.2f, 0.25f, 0.8f, l * 0.55f, 0.2f), new Line(0, 0, 0.15f, 1, l * 0.55f, 0));
            Air(l * 0.5f, l * 0.5f, 0.3f, new Line(0, 900, l * 0.5f, 350), 1.6f, new Line(0, 0, 0.3f, 1, l * 0.5f, 0), 0.7f, 11);
            Thud(l * 0.82f, 0.6f, 75, 36, 0.16f, 0.5f);
            Forest(0.25f, 0.6f);
            Finish(0.34f);
        }

        // ---------------------------------------------------------------- Rootfiend: a dead tree that moves

        void RootfiendCall(float v)
        {
            float l = Dice(2, 2.5f);
            Creak(0, l, 0.9f, new Line(0, 9 * v, l * 0.3f, 27 * v, l * 0.55f, 15, l * 0.8f, 44 * v, l, 11), 0.72f * v, new Line(0, 0, 0.1f, 0.6f, l * 0.5f, 1, l * 0.85f, 0.8f, l, 0));
            Creak(l * 0.2f, l * 0.7f, 0.4f, new Line(0, 60, l * 0.35f, 130 * v, l * 0.7f, 70), 1.7f * v, new Line(0, 0, l * 0.3f, 1, l * 0.7f, 0));
            Throat(0.1f, l - 0.1f, 0.45f, new Voice { Size = 0.42f * v, Rough = 0.14f, Breath = 0.12f, Drive = 2.4f, Growl = 0.35f, GrowlRate = 9, Double = 0.3f },
                new Line(0, 32, l * 0.5f, 47, l, 27), new Line(0, 0, l * 0.5f, 0.8f, l, 0.1f), new Line(0, 0, l * 0.3f, 0.9f, l * 0.7f, 1, l - 0.1f, 0));
            Crack(l * Dice(0.55f, 0.7f), 0.5f, 420 * v);
            Forest(0.2f, 0.5f);
            Finish(0.32f);
        }

        void RootfiendAttack(float v)
        {
            float land = Dice(0.5f, 0.62f);
            Creak(0, land + 0.1f, 0.7f, new Line(0, 18, land, 95 * v), 0.95f * v, new Line(0, 0, 0.08f, 0.5f, land, 1, land + 0.1f, 0));
            Air(land - 0.28f, 0.4f, 0.5f, new Line(0, 220, 0.24f, 640, 0.4f, 260), 1.5f, new Line(0, 0, 0.24f, 1, 0.4f, 0));
            Throat(0.05f, land + 0.5f, 0.8f, new Voice { Size = 0.45f, Rough = 0.2f, Breath = 0.3f, Drive = 3.4f, Growl = 0.5f, GrowlRate = 17, Double = 0.3f },
                new Line(0, 38, land, 66 * v, land + 0.5f, 34), new Line(0, 0.1f, land, 1, land + 0.5f, 0.2f), new Line(0, 0, land * 0.8f, 1, land + 0.5f, 0));
            Crack(land, 1, 340 * v);
            Crack(land + 0.05f, 0.7f, 520 * v);
            Thud(land, 0.9f, 95, 42, 0.17f, 0.8f);
            Ticks(land + 0.02f, 0.4f, 0.35f, new Line(0, 90, 0.4f, 8), 700, 3200, 0.005f, 0.6f);
            Finish(0.4f);
        }

        void RootfiendHurt(float v)
        {
            Crack(0, 1, 460 * v);
            Crack(Dice(0.05f, 0.09f), 0.6f, 690 * v);
            Creak(0.04f, 0.6f, 0.8f, new Line(0, 85 * v, 0.6f, 16), 0.9f * v, new Line(0, 0, 0.05f, 1, 0.6f, 0));
            Throat(0.03f, 0.55f, 0.6f, new Voice { Size = 0.45f, Rough = 0.18f, Breath = 0.2f, Drive = 3 }, new Line(0, 62 * v, 0.55f, 36), new Line(0, 0.7f, 0.55f, 0.1f), new Line(0, 0, 0.06f, 1, 0.55f, 0));
            Ticks(0.02f, 0.35f, 0.3f, new Line(0, 70, 0.35f, 10), 900, 3500, 0.004f, 0.6f);
            Finish(0.34f);
        }

        void RootfiendDie(float v)
        {
            float fall = Dice(1.9f, 2.2f);
            Throat(0, fall, 0.8f, new Voice { Size = 0.42f, Rough = 0.18f, Breath = 0.2f, Drive = 3, Growl = 0.5f, GrowlRate = 13, Double = 0.4f },
                new Line(0, 66 * v, fall * 0.4f, 48, fall, 18), new Line(0, 0.9f, fall, 0.1f), new Line(0, 0, 0.06f, 1, fall * 0.6f, 0.8f, fall, 0));
            Creak(0.1f, fall, 0.8f, new Line(0, 12, fall * 0.6f, 40 * v, fall, 120 * v), 0.8f * v, new Line(0, 0, 0.2f, 0.6f, fall * 0.9f, 1, fall, 0));
            for (float t = 0.1f; t < fall; t += Dice(0.1f, 0.3f) * (1.25f - t / fall)) Crack(t, Dice(0.3f, 0.8f), Dice(300, 700) * v);
            Air(fall - 0.55f, 0.75f, 0.5f, new Line(0, 260, 0.55f, 700, 0.75f, 300), 1.2f, new Line(0, 0, 0.5f, 1, 0.75f, 0), 0.4f, 20);
            Thud(fall, 1.2f, 85, 33, 0.24f, 0.9f);
            Thud(fall + 0.19f, 0.5f, 90, 40, 0.13f, 0.7f);
            Ticks(fall, 0.9f, 0.4f, new Line(0, 120, 0.9f, 6), 600, 3600, 0.006f, 0.65f);
            Forest(0.2f, 0.5f);
            Finish(0.38f);
        }

        // ---------------------------------------------------------------- Wraith: breath without a body

        void WraithCall(float v)
        {
            float l = Dice(2.2f, 2.7f);
            var ghost = new Voice { Size = 1.16f * v, Front = 0.12f, Rough = 0.02f, Breath = 1.5f, Drive = 1, Shiver = 0.035f, ShiverRate = 4.6f };
            Throat(0, l, 0.7f, ghost, new Line(0, 300 * v, l * 0.4f, 415 * v, l * 0.7f, 372 * v, l, 265 * v), new Line(0, 0.05f, l * 0.35f, 0.75f, l * 0.65f, 0.25f, l, 0.6f), new Line(0, 0, l * 0.35f, 1, l * 0.7f, 0.7f, l, 0));
            Throat(l * 0.08f, l * 0.9f, 0.4f, ghost, new Line(0, 318 * v, l * 0.4f, 442 * v, l * 0.9f, 281 * v), new Line(0, 0.2f, l * 0.45f, 0.9f, l * 0.9f, 0.1f), new Line(0, 0, l * 0.4f, 1, l * 0.9f, 0));
            Air(0, l, 0.3f, new Line(0, 900, l * 0.5f, 2300, l, 1100), 3, new Line(0, 0, l * 0.4f, 1, l, 0), 0.3f, 6);
            Forest(0.6f, 1.3f, 0.45f);
            Finish(0.25f);
        }

        void WraithAttack(float v)
        {
            float l = Dice(1.35f, 1.65f);
            var scream = new Voice { Size = 1.2f * v, Front = 0.18f, Edge = 0.8f, Rough = 0.05f, Breath = 0.4f, Drive = 1.6f, Shiver = 0.035f, ShiverRate = 8.5f, Double = 0.12f };
            Throat(0, l, 0.7f, scream, new Line(0, 520 * v, 0.14f, 1080 * v, l * 0.5f, 1220 * v, l, 560 * v), new Line(0, 0.2f, 0.15f, 1, l * 0.7f, 0.8f, l, 0.3f), new Line(0, 0, 0.05f, 0.9f, l * 0.5f, 1, l, 0));
            Throat(0.03f, l * 0.95f, 0.5f, scream, new Line(0, 495 * v, 0.17f, 1015 * v, l * 0.5f, 1140 * v, l * 0.95f, 610 * v), new Line(0, 0.2f, 0.2f, 1, l * 0.95f, 0.4f), new Line(0, 0, 0.09f, 1, l * 0.6f, 0.8f, l * 0.95f, 0));
            Throat(0, l, 0.35f, new Voice { Size = 0.8f, Rough = 0.25f, Breath = 0.8f, Drive = 2.5f }, new Line(0, 90, l, 60), new Line(0, 0.5f, l, 0.9f), new Line(0, 0, 0.1f, 1, l, 0));
            Forest(0.4f, 0.9f, 0.5f);
            Finish(0.36f);
        }

        void WraithHurt(float v)
        {
            float l = Dice(0.6f, 0.75f);
            // Air drawn in instead of let out.
            Air(0, l, 0.7f, new Line(0, 700 * v, l * 0.8f, 2600 * v, l, 3000), 2.2f, new Line(0, 0, l * 0.8f, 1, l, 0), 0.3f, 16);
            Throat(0, l, 0.7f, new Voice { Size = 1.2f * v, Front = 0.3f, Rough = 0.05f, Breath = 0.9f, Drive = 1.8f, Shiver = 0.05f, ShiverRate = 9 },
                new Line(0, 330 * v, l * 0.8f, 760 * v, l, 690 * v), new Line(0, 0.1f, l, 0.8f), new Line(0, 0, l * 0.72f, 1, l, 0));
            Forest(0.45f, 0.6f, 0.5f);
            Finish(0.3f);
        }

        void WraithDie(float v)
        {
            float l = Dice(2.2f, 2.5f);
            var scream = new Voice { Size = 1.18f * v, Front = 0.15f, Edge = 0.6f, Rough = 0.05f, Breath = 0.6f, Drive = 1.5f, Shiver = 0.06f, ShiverRate = 7 };
            Throat(0, l * 0.75f, 0.7f, scream, new Line(0, 700 * v, 0.12f, 1160 * v, l * 0.75f, 210 * v), new Line(0, 0.4f, 0.12f, 1, l * 0.75f, 0.1f), new Line(0, 0, 0.05f, 1, l * 0.3f, 0.7f, l * 0.75f, 0));
            Throat(0.05f, l * 0.75f, 0.5f, scream, new Line(0, 640 * v, 0.14f, 1040 * v, l * 0.75f, 160 * v), new Line(0, 0.4f, 0.12f, 1, l * 0.75f, 0.1f), new Line(0, 0, 0.08f, 1, l * 0.3f, 0.7f, l * 0.75f, 0));
            Air(l * 0.15f, l * 0.85f, 0.6f, new Line(0, 2600, l * 0.85f, 320), 1.8f, new Line(0, 0, l * 0.35f, 1, l * 0.85f, 0), 0.5f, 7);
            Forest(0.55f, 1.4f, 0.4f);
            Finish(0.3f);
        }

        // ---------------------------------------------------------------- In the undergrowth

        void TwigSnap(float v, int version)
        {
            Crack(0.02f, 1, 1050 * v);
            if (version > 0) Crack(0.02f + Dice(0.06f, 0.14f), 0.55f, 1400 * v);
            Ticks(0.03f, 0.3f, 0.12f, new Line(0, 70, 0.3f, 8), 2200, 8000, 0.003f, 0.8f);
            Thud(0.02f, 0.25f, 130, 70, 0.03f, 0.2f);
            Forest(0.2f, 0.25f);
            Finish(0.24f);
        }

        void Rustle(float v)
        {
            float l = Dice(0.8f, 1.2f), pause = l * Dice(0.35f, 0.6f);
            var often = new Line(0, 20, l * 0.18f, 520, pause, 60, pause + 0.12f, 420, l, 15);
            Ticks(0, l, 0.5f, often, 1700 * v, 7500, 0.0045f, 0.85f);
            Air(0, l, 0.35f, new Line(0, 2600 * v, l * 0.2f, 4400, pause, 3000, l, 3600), 0.9f, new Line(0, 0, l * 0.18f, 1, pause, 0.15f, pause + 0.14f, 0.8f, l, 0), 0.6f, 24);
            Ticks(0, l, 0.35f, new Line(0, 6, l, 9), 500, 1300, 0.006f, 0.5f);
            Finish(0.2f);
        }

        void Whisper(float v)
        {
            // Words that are none: hisses, stops and vowels, in no language.
            float t = 0;
            int parts = 6 + (int)Dice(0, 3);
            for (int i = 0; i < parts; i++)
            {
                float l = Dice(0.11f, 0.26f), o = Dice(0, 1), next = Dice(0, 1), kind = Dice(0, 3);
                if (kind < 1) Air(t, 0.13f, Dice(0.35f, 0.6f), new Line(0, Dice(4200, 6200), 0.13f, 4600), 2.4f, new Line(0, 0, 0.05f, 1, 0.13f, 0)); // s
                else if (kind < 2) Air(t, 0.11f, 0.5f, new Line(0, 2700, 0.11f, 2300), 2.2f, new Line(0, 0, 0.04f, 1, 0.11f, 0)); // sh
                else Tick(t + 0.03f, 0.35f, Dice(1800, 3200), 0.006f, 0.9f); // t, k
                t += kind < 2 ? 0.08f : 0.035f;
                Throat(t, l, 1, new Voice { Size = 1.12f * v, Front = Dice(0, 0.9f), Rough = 0.05f, Breath = 2.6f, Drive = 1.2f }, new Line(0, 12), new Line(0, o, l, next), new Line(0, 0, l * 0.3f, Dice(0.6f, 1), l, 0));
                t += l * 0.8f + (i % 3 == 2 ? Dice(0.08f, 0.22f) : 0);
            }
            Forest(0.5f, 0.8f, 0.6f);
            Finish(0.2f);
        }

        void LightsDie(float v)
        {
            // The flame ducks, flaps twice and is gone; cold air after it.
            for (int i = 0; i < 5; i++) Air(i * 0.09f * v, 0.13f, 0.7f - i * 0.1f, new Line(0, 260, 0.05f, 520, 0.13f, 180), 0.9f, new Line(0, 0, 0.035f, 1, 0.13f, 0));
            Air(0.3f, 1.3f, 0.5f, new Line(0, 1500 * v, 0.5f, 520, 1.3f, 210), 2.2f, new Line(0, 0, 0.18f, 1, 1.3f, 0), 0.4f, 10);
            Thud(0, 0.3f, 110, 48, 0.12f, 0.3f);
            Forest(0.35f, 0.7f, 0.3f);
            Finish(0.26f);
        }

        // ---------------------------------------------------------------- Weapons

        void Swing(float v)
        {
            float l = Dice(0.26f, 0.34f);
            Air(0, l, 0.8f, new Line(0, 320 * v, l * 0.55f, 1300 * v, l, 480 * v), 1.7f, new Line(0, 0, l * 0.3f, 0.25f, l * 0.58f, 1, l, 0));
            Air(0, l, 0.35f, new Line(0, 1500, l * 0.55f, 4200 * v, l, 1900), 2.5f, new Line(0, 0, l * 0.35f, 0.15f, l * 0.6f, 1, l * 0.9f, 0));
            Finish(0.22f);
        }

        void SteelHit(float v)
        {
            Tick(0, 0.9f, 5200, 0.003f, 0.9f);
            Ring(0, 0.42f, 1130 * v, 0.2f, steel, 0.28f, 0.035f);
            Ring(0.004f, 0.3f, 1710 * v, 0.13f, steel, 0.25f, 0.035f);
            Thud(0, 0.45f, 260, 140, 0.03f, 0.5f);
            Air(0.01f, 0.13f, 0.22f, new Line(0, 5200, 0.13f, 7600), 3, new Line(0, 0, 0.03f, 1, 0.13f, 0)); // the blades slide
            Forest(0.12f, 0.2f, 0.6f);
            Finish(0.3f);
        }

        void Parry(float v)
        {
            Tick(0, 1, 6000, 0.003f, 0.8f);
            Ring(0, 0.5f, 1560 * v, 0.55f, steel, 0.3f, 0.02f);
            Ring(0, 0.3f, 1572 * v, 0.5f, steel, 0.35f, 0.02f); // the pair beats
            Air(0.02f, 0.3f, 0.3f, new Line(0, 4200, 0.3f, 8800), 4, new Line(0, 0, 0.06f, 1, 0.3f, 0));
            Forest(0.2f, 0.4f, 0.7f);
            Finish(0.28f);
        }

        void FleshHit(float v)
        {
            Thud(0, 1, 165 * v, 62, 0.055f, 0.9f);
            Air(0.004f, 0.16f, 0.6f, new Line(0, 1900 * v, 0.16f, 420), 1.1f, new Line(0, 0, 0.012f, 1, 0.16f, 0), 0.5f, 60);
            Ticks(0.015f, 0.14f, 0.4f, new Line(0, 190, 0.14f, 30), 500, 2100, 0.006f, 0.55f); // wet
            Finish(0.34f);
        }

        void WoodHit(float v)
        {
            Tick(0, 0.7f, 2600, 0.004f, 0.8f);
            Ring(0, 0.9f, 215 * v, 0.055f, wood, 0.3f, 0.05f);
            Thud(0, 0.6f, 150, 85, 0.045f, 0.5f);
            Ticks(0.01f, 0.18f, 0.25f, new Line(0, 120, 0.18f, 15), 1200, 4200, 0.004f, 0.7f);
            Finish(0.32f);
        }

        void ShieldBlock(float v)
        {
            Thud(0, 1, 170 * v, 88, 0.075f, 0.9f);
            Ring(0, 0.6f, 262 * v, 0.07f, wood, 0.25f, 0.05f);
            Ring(0.002f, 0.2f, 940 * v, 0.16f, steel, 0.4f, 0.04f); // the iron rim
            Ticks(0.05f, 0.2f, 0.18f, new Line(0, 60, 0.2f, 10), 900, 2600, 0.006f, 0.4f); // straps and rivets
            Finish(0.36f);
        }

        // ---------------------------------------------------------------- Men

        void Grunt(float start, float l, float loud, float hz, float opening, float strain) =>
            Throat(start, l, loud, new Voice { Size = Dice(0.95f, 1.05f), Front = Dice(0, 0.12f), Rough = 0.03f + strain * 0.07f, Breath = 0.14f + strain * 0.2f, Drive = 1.6f + strain * 1.6f, Double = strain * 0.35f },
                new Line(0, hz * 0.95f, l * 0.18f, hz * 1.18f, l, hz * 0.68f), new Line(0, opening * 0.5f, l * 0.2f, opening, l, opening * 0.4f), new Line(0, 0, l * 0.09f, 1, l * 0.45f, 0.75f, l, 0));

        void ManHurt(float v, int version)
        {
            float l = version == 0 ? 0.3f : version == 1 ? 0.42f : 0.55f;
            Grunt(0, l, 1, (version == 2 ? 205 : 160) * v, version == 0 ? 0.55f : 0.85f, 0.4f + version * 0.25f);
            Air(l * 0.7f, 0.3f, 0.18f, new Line(0, 1500, 0.3f, 900), 1.6f, new Line(0, 0, 0.06f, 1, 0.3f, 0)); // the breath after it
            Finish(0.3f);
        }

        void ManFalls(float v)
        {
            Grunt(0, 0.75f, 0.9f, 150 * v, 0.7f, 0.7f);
            float down = Dice(0.6f, 0.72f);
            Thud(down, 1.1f, 105, 48, 0.09f, 0.8f);
            Thud(down + 0.14f, 0.6f, 120, 60, 0.06f, 0.7f);
            for (int i = 0; i < 4; i++) Ring(down + Dice(0, 0.32f), Dice(0.06f, 0.16f), Dice(700, 1500), 0.06f, steel, 0.4f, 0.06f); // his gear
            Ticks(down, 0.45f, 0.25f, new Line(0, 110, 0.45f, 10), 600, 2800, 0.006f, 0.7f);
            Finish(0.32f);
        }

        void CommanderHurt(float v)
        {
            Thud(0, 0.7f, 140, 58, 0.07f, 0.6f);
            Grunt(0.02f, Dice(0.3f, 0.42f), 1, 132 * v, 0.45f, 0.5f);
            Air(0.38f, 0.42f, 0.28f, new Line(0, 900, 0.42f, 1700), 1.5f, new Line(0, 0, 0.25f, 1, 0.42f, 0)); // through the teeth
            Finish(0.3f);
        }

        void HelpUp(float v)
        {
            Grunt(0.05f, 0.6f, 0.8f, 118 * v, 0.3f, 0.6f);
            Air(0, 0.9f, 0.3f, new Line(0, 1800, 0.4f, 2800, 0.9f, 1500), 0.9f, new Line(0, 0, 0.3f, 1, 0.55f, 0.3f, 0.7f, 0.8f, 0.9f, 0), 0.6f, 14); // cloth
            for (int i = 0; i < 5; i++) Ring(Dice(0.2f, 0.85f), Dice(0.04f, 0.1f), Dice(1100, 2300), 0.05f, steel, 0.4f, 0.06f);
            Thud(0.78f, 0.35f, 110, 65, 0.05f, 0.5f);
            Finish(0.24f);
        }

        void FootStep(float v)
        {
            float toe = Dice(0.07f, 0.1f);
            Thud(0, 0.8f, 105 * v, 62, 0.028f, 0.35f);
            Ticks(0, 0.09f, 0.35f, new Line(0, 420, 0.09f, 60), 500, 2600 * v, 0.004f, 0.75f);
            Thud(toe, 0.35f, 130 * v, 80, 0.02f, 0.3f);
            Ticks(toe, 0.12f, 0.28f, new Line(0, 380, 0.12f, 30), 700, 3400 * v, 0.004f, 0.8f);
            Finish(0.2f);
        }

        void Heartbeat()
        {
            Thud(0.01f, 1, 78, 44, 0.055f, 0.06f);
            Thud(0.2f, 0.65f, 92, 52, 0.045f, 0.05f);
            Dull(260);
            Finish(0.34f);
        }

        void Breath(float v)
        {
            Air(0, 0.75f, 0.45f, new Line(0, 900 * v, 0.6f, 1900 * v, 0.75f, 1700), 1.7f, new Line(0, 0, 0.45f, 1, 0.75f, 0), 0.2f, 12);
            Air(0.85f, 1, 0.7f, new Line(0, 1150 * v, 1, 480), 1.5f, new Line(0, 0, 0.13f, 1, 0.5f, 0.55f, 1, 0), 0.25f, 12);
            Throat(0.86f, 0.5f, 0.16f, new Voice { Rough = 0.12f, Breath = 0.8f }, new Line(0, 105, 0.5f, 78), new Line(0, 0.4f, 0.5f, 0.1f), new Line(0, 0, 0.12f, 1, 0.5f, 0));
            Finish(0.17f);
        }

        // ---------------------------------------------------------------- The night

        void Owl(float v, int version)
        {
            void Hoo(float t, float l, float loud, float hz) => Flute(t, l, loud, new Line(0, hz * 0.93f, l * 0.3f, hz, l, hz * 0.9f), new Line(0, 0, l * 0.25f, 1, l * 0.6f, 0.8f, l, 0), 0.25f);
            float hz = 355 * v;
            if (version == 0) { Hoo(0, 0.42f, 1, hz); Hoo(0.85f, 0.14f, 0.5f, hz * 0.97f); Hoo(1.06f, 0.16f, 0.6f, hz); Hoo(1.3f, 0.75f, 1, hz * 0.98f); }
            else { Hoo(0, 0.3f, 0.8f, hz); Hoo(0.5f, 0.3f, 0.8f, hz * 0.98f); Hoo(1.1f, 0.9f, 1, hz * 0.95f); }
            Forest(0.5f, 1.3f, 0.3f);
            Finish(0.2f);
        }

        /// Nobody knows what that was.
        void FarCall(float v, int version)
        {
            if (version == 0)
                Throat(0, 2.8f, 1, new Voice { Size = 0.85f * v, Rough = 0.03f, Breath = 0.3f, Drive = 1.8f, Shiver = 0.03f }, new Line(0, 190 * v, 0.9f, 410 * v, 1.7f, 380 * v, 2.8f, 130), new Line(0, 0, 1, 0.7f, 2.8f, 0.05f), new Line(0, 0, 0.7f, 0.8f, 1.6f, 1, 2.8f, 0));
            else if (version == 1)
                for (int i = 0; i < 3; i++) { float t = i * 0.62f + (i == 2 ? 0.25f : 0); Ring(t, 1, 190 * v, 0.07f, wood, 0.4f, 0.03f); Thud(t, 0.5f, 120, 80, 0.05f, 0.3f); } // something knocks on a trunk
            else
                for (int i = 0; i < 4; i++) Throat(i * 0.42f, 0.34f, 1 - i * 0.18f, new Voice { Size = 1.15f * v, Front = 0.2f, Rough = 0.05f, Breath = 0.4f, Drive = 2 }, new Line(0, 460 * v, 0.1f, 690 * v, 0.34f, 380 * v), new Line(0, 0.2f, 0.1f, 0.8f, 0.34f, 0.2f), new Line(0, 0, 0.06f, 1, 0.34f, 0)); // laughter, or a bird
            Dull(1500);
            Forest(0.9f, 2.2f, 0.2f, 1.25f);
            Finish(0.2f);
        }

        void Wind()
        {
            Begin(Plain, 11);
            const float l = 10, all = 12;
            var steady = new Line(0, 1);
            Air(0, all, 0.6f, new Line(0, 210, 3, 330, 5.5f, 240, 8, 390, 11, 230, 13.5f, 300), 1.1f, new Line(0, 0.7f, 3, 1, 5.5f, 0.55f, 8, 1, 10.5f, 0.6f, 13.5f, 0.8f), 0.3f, 1.2f);
            Air(0, all, 0.2f, new Line(0, 620, 4, 880, 7, 560, 9, 940, 13.5f, 700), 3.5f, new Line(0, 0.3f, 2.8f, 1, 5, 0.2f, 8.2f, 0.9f, 11, 0.3f, 13.5f, 0.7f), 0.4f, 2);
            Air(0, all, 0.17f, new Line(0, 3300, 6, 4100, 13.5f, 3400), 0.8f, new Line(0, 0.35f, 3.2f, 1, 6, 0.25f, 8.4f, 1, 11, 0.3f, 13.5f, 0.9f), 0.65f, 7); // leaves
            Air(0, all, 0.35f, new Line(0, 95), 1, steady, 0.5f, 0.8f);
            Round(l);
            Finish(0.2f, true);
        }

        void Crickets()
        {
            Begin(Clear, 12);
            const float l = 7;
            for (int who = 0; who < 5; who++)
            {
                float hz = Dice(3400, 4700), loud = Dice(0.15f, 1) * 0.5f, every = Dice(0.55f, 1.3f);
                int beats = 2 + (int)Dice(0, 3);
                for (float t = Dice(0, 0.8f); t < l - 0.3f; t += every * Dice(0.8f, 1.35f))
                {
                    if (Dice(0, 1) < 0.18f) { t += Dice(0.4f, 1.4f); continue; } // he listens
                    for (int b = 0; b < beats; b++) Flute(t + b * 0.031f, 0.026f, loud * (0.7f + 0.3f * b / beats), new Line(0, hz * 0.985f, 0.026f, hz), new Line(0, 0, 0.008f, 1, 0.026f, 0), 0);
                }
            }
            Count = (int)(l * Rate);
            Forest(0.35f, 0.5f, 0.6f);
            Round(l, false);
            Finish(0.1f, true);
        }

        void Drone()
        {
            Begin(Low, 13);
            const float l = 11, all = 14;
            Tone(0, all, 36.7f, 1, 0.01f, 0.01f, 210, 0.009f);
            Tone(0, all, 55, 0.6f, 0.01f, 0.01f, 330, 0.007f, 0.5f, 0.14f);
            Tone(0, all, 77.8f, 0.5f, 0.01f, 0.01f, 420, 0.006f, 0.85f, 0.21f); // the tritone comes and goes
            Tone(0, all, 116.5f, 0.22f, 0.01f, 0.01f, 700, 0.01f, 0.95f, 0.11f);
            Air(0, all, 0.5f, new Line(0, 140, 6, 260, 12, 150, 17, 230), 2.5f, new Line(0, 0.5f, 5, 1, 9, 0.4f, 14, 0.9f, 17, 0.6f), 0.3f, 2);
            Round(l);
            Finish(0.24f, true);
        }

        const float Beat = 60 / 104f;

        void Strings()
        {
            Begin(Plain, 14);
            const float l = Beat * 16;
            // Two notes that cannot bear each other, trembling; below them a bow that saws on and on.
            foreach (var (hz, loud, from) in new[] { (587.3f, 0.5f, 0f), (622.3f, 0.5f, 0f), (880f, 0.22f, 4f), (932.3f, 0.22f, 8f) })
                Tone(from * Beat, l - from * Beat - 0.15f, hz, loud, 1.6f, 0.4f, 3600, 0.005f, 0.75f, 13);
            for (int i = 0; i < 32; i++)
            {
                int bar = i / 8, at = i % 8;
                float hz = bar == 3 ? 77.8f : bar == 1 ? 69.3f : 73.4f;
                if (at == 3 || at == 6) hz *= at == 3 ? 1.0595f : 1.414f;
                Tone(i * Beat * 0.5f, Beat * 0.3f, hz, at % 4 == 0 ? 0.95f : 0.6f, 0.02f, 0.12f, 1500, 0.008f);
            }
            Forest(0.25f, 0.9f, 0.4f);
            Round(l, false);
            Finish(0.2f, true);
        }

        void Drums()
        {
            Begin(Plain, 15);
            const float l = Beat * 16;
            string big = "x..x..x.x..x.xx.", low = "..x...x...x.x..x";
            for (int bar = 0; bar < 4; bar++)
                for (int i = 0; i < 16; i++)
                {
                    float t = (bar * 4 + i * 0.25f) * Beat + Dice(0, 0.008f) + 0.004f;
                    bool fill = bar == 3 && i >= 10;
                    if (big[(i + (bar == 2 ? 4 : 0)) % 16] == 'x' && !fill) Drum(t, i == 0 ? 1.15f : Dice(0.6f, 0.85f), Dice(84, 90), 49, 0.2f);
                    if (low[i] == 'x' || fill) Drum(t, fill ? 0.35f + (i - 10) * 0.1f : Dice(0.3f, 0.5f), Dice(150, 172), 96, 0.09f);
                    if (i % 2 == 1) Ticks(t, 0.05f, 0.1f, new Line(0, 160), 1500, 4200, 0.004f, 0.8f); // bones
                }
            Forest(0.25f, 0.8f, 0.3f);
            Round(l, false);
            Finish(0.3f, true);

            void Drum(float t, float loud, float high, float deep, float fade)
            {
                Thud(t, loud, high * 1.6f, deep, fade, 0.35f);
                Ring(t, loud * 0.16f, deep * 3.1f, 0.05f, wood, 0.3f, 0.03f);
            }
        }

        // ---------------------------------------------------------------- Music for great moments

        void Sting(float v, int version)
        {
            // A blow, and a cluster that opens like an eye.
            Thud(0, 1.3f, 90, 34, 0.4f, 0.5f);
            float hz = version == 0 ? 73.4f : version == 1 ? 69.3f : 82.4f;
            foreach (float n in new[] { 1, 1.0595f, 1.414f }) Tone(0, 1.1f, hz * n, 0.7f, 0.05f, 1.1f, 1300, 0.01f, 0, 0, -0.03f);
            foreach (float n in new[] { 8, 8.48f, 11.3f, 12 }) Tone(version == 2 ? 0.12f : 0, 1, hz * n, 0.24f, version == 2 ? 0.5f : 0.03f, 0.9f, 5200, 0.012f, 0.6f, 15, version == 1 ? 0.09f : 0.03f);
            Ring(0, 0.2f, 410 * v, 0.5f, steel, 0.3f, 0.04f);
            Forest(0.35f, 1.1f, 0.4f);
            Finish(0.3f);
        }

        void Release()
        {
            foreach (var (hz, t) in new[] { (73.4f, 0f), (110f, 0.25f), (146.8f, 0.6f), (220f, 1.1f) }) Tone(t, 2.4f - t * 0.6f, hz, 0.45f, 1, 2, 700, 0.004f);
            Air(0, 3, 0.2f, new Line(0, 900, 3, 300), 1.4f, new Line(0, 0, 0.6f, 1, 3, 0));
            Forest(0.45f, 1.4f, 0.3f);
            Finish(0.17f);
        }

        void Blow(float t, float l, float hz, float loud)
        {
            Tone(t, l, hz, loud, 0.07f, 0.22f, hz * 6.5f, 0.003f);
            Air(t, 0.12f, 0.12f * loud, new Line(0, hz * 3), 1.5f, new Line(0, 0, 0.03f, 1, 0.12f, 0));
        }

        void HornCall()
        {
            Blow(0, 0.36f, 146.8f, 0.8f); Blow(0.42f, 0.18f, 146.8f, 0.7f); Blow(0.64f, 0.5f, 220, 0.9f); Blow(1.2f, 1.6f, 293.7f, 1);
            Blow(1.22f, 1.6f, 220, 0.5f); Blow(1.24f, 1.6f, 146.8f, 0.4f);
            Forest(0.45f, 1.7f, 0.35f, 1.2f);
            Finish(0.26f);
        }

        void Won()
        {
            const float b = 0.46f;
            foreach (var (at, beats, hz) in new[] { (0f, 1f, 293.7f), (1f, 0.5f, 293.7f), (1.5f, 0.5f, 329.6f), (2f, 1.5f, 370f), (3.5f, 0.5f, 392f), (4f, 1f, 440f), (5f, 1f, 370f), (6f, 1f, 493.9f), (7f, 1f, 440f), (8f, 4.5f, 587.3f) }) Blow(at * b, beats * b * 0.92f, hz, 0.8f);
            foreach (var (at, beats, one, two, low) in new[] { (0f, 2f, 220f, 146.8f, 73.4f), (2f, 2f, 293.7f, 220f, 73.4f), (4f, 2f, 293.7f, 220f, 55f), (6f, 2f, 392f, 293.7f, 98f), (8f, 4.7f, 440f, 370f, 73.4f) })
            {
                Blow(at * b, beats * b * 0.94f, one, 0.4f); Blow(at * b, beats * b * 0.94f, two, 0.4f);
                Tone(at * b, beats * b, low, 0.8f, 0.05f, 0.4f, 600);
                Thud(at * b, 0.9f, 110, 50, 0.22f, 0.3f);
            }
            for (int i = 0; i < 6; i++) Thud((7 + i / 6f) * b, 0.25f + i * 0.08f, 150, 85, 0.07f, 0.4f);
            foreach (float hz in new[] { 587.3f, 740, 880 }) Tone(8 * b, 2.2f, hz, 0.22f, 0.5f, 1, 4200, 0.004f, 0.3f, 6);
            Ring(8 * b, 0.25f, 587.3f, 1.1f, bell, 0.2f, 0.003f);
            Forest(0.35f, 1.8f, 0.45f, 1.2f);
            Finish(0.26f);
        }

        void Lost()
        {
            // A bell far away and strings that sink.
            for (int i = 0; i < 3; i++) Ring(i * 2.1f, 0.6f - i * 0.12f, 146.8f, 1.5f, bell, 0.25f, 0.002f);
            foreach (var (t, l, a, c, low) in new[] { (0.3f, 1.8f, 293.7f, 349.2f, 73.4f), (2.2f, 1.8f, 277.2f, 329.6f, 69.3f), (4.1f, 3f, 233.1f, 293.7f, 58.3f) })
            {
                Tone(t, l, a, 0.4f, 0.7f, 0.8f, 1500, 0.005f); Tone(t, l, c, 0.35f, 0.8f, 0.8f, 1500, 0.005f);
                Tone(t, l, low, 0.8f, 0.5f, 0.9f, 500, 0.006f); Tone(t, l, low * 2, 0.5f, 0.5f, 0.9f, 700, 0.006f);
            }
            Thud(0, 0.9f, 80, 36, 0.5f, 0.2f);
            Forest(0.5f, 2.2f, 0.3f, 1.25f);
            Finish(0.24f);
        }
    }
}
