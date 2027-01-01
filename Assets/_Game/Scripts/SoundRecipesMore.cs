namespace ProtectTheKing
{
    /// The walking dead, bows and powder, the horse and its cart, and thunder.
    public sealed partial class SoundForge
    {
        void MakeMore(Noise noise, float v, int version)
        {
            switch (noise)
            {
                case Noise.ZombieCall: ZombieCall(v, version); break;
                case Noise.ZombieAttack: ZombieAttack(v, version); break;
                case Noise.ZombieHurt: ZombieHurt(v); break;
                case Noise.ZombieDie: ZombieDie(v, version); break;
                case Noise.BowDraw: BowDraw(v); break;
                case Noise.BowShot: BowShot(v); break;
                case Noise.ArrowHit: ArrowHit(v); break;
                case Noise.GunShot: GunShot(v); break;
                case Noise.GunLoad: GunLoad(v); break;
                case Noise.HorseCall: HorseCall(v, version); break;
                case Noise.Hoof: Hoof(v); break;
                case Noise.CartRoll: CartRoll(v, version); break;
                case Noise.Thunder: Thunder(v, version); break;
                case Noise.Crunch: Crunch(v); break;
                case Noise.Slash: Slash(v); break;
                case Noise.Gnaw: Gnaw(v); break;
                case Noise.Snore: Snore(v, version); break;
                case Noise.Scrape: Scrape(v); break;
                case Noise.ManTalk: ManTalk(v, version); break;
                case Noise.ManShout: ManShout(v, version); break;
                case Noise.Drum: FieldDrum(v, version); break;
                case Noise.Bark: Bark(v, version); break;
                case Noise.Glass: Glass(v, version); break;
                case Noise.Coins: Coins(v, version); break;
                case Noise.Drink: Drink(v); break;
                case Noise.Laugh: Laugh(1, version); break;
                case Noise.Claps: Claps(version); break;
                case Noise.Chuff: Chuff(v, version); break;
                case Noise.Whistle: Whistle(version); break;
                case Noise.Steam: Steam(v); break;
                default: MakeAdventure(noise, v, version); break;
            }
        }

        /// A pane bursts, and its pieces fall.
        void Glass(float v, int version)
        {
            Tick(0, 1, 2600 * v, 0.02f, 0.9f);
            Air(0, 0.16f, 0.6f, new Line(0, 5200 * v, 0.16f, 3000), 0.8f, new Line(0, 1, 0.04f, 0.5f, 0.16f, 0), 0.5f, 60);
            for (int i = 0; i < 9 + version * 2; i++) Ring(0.01f + Dice(0, 0.5f) * Dice(0.2f, 1), Dice(0.1f, 0.35f), Dice(2100, 5200) * v, Dice(0.05f, 0.16f), bell, 0.2f, 0.02f);
            Forest(0.2f, 0.6f, 0.4f);
            Finish(0.26f);
        }

        /// A handful of coins into a purse.
        void Coins(float v, int version)
        {
            for (int i = 0; i < 6 + version; i++) Ring(i * Dice(0.035f, 0.07f), Dice(0.3f, 0.6f), Dice(2500, 4300) * v, Dice(0.07f, 0.16f), bell, 0.15f, 0.012f);
            Finish(0.2f);
        }

        /// A cork, and three gulps.
        void Drink(float v)
        {
            Thud(0, 0.7f, 620 * v, 280, 0.03f, 0.5f);
            for (int i = 0; i < 3; i++) Thud(0.34f + i * 0.27f, 0.8f, 150 * v, 330 * v, 0.06f, 0.15f);
            Air(1.15f, 0.4f, 0.3f, new Line(0, 900, 0.4f, 500), 0.9f, new Line(0, 0, 0.1f, 1, 0.4f, 0), 0.3f, 8);
            Finish(0.25f);
        }

        /// A skin drum carried on a belt: deep, with the rattle of its strings.
        void FieldDrum(float v, int version)
        {
            Thud(0, 1, 185 * v, 84 * v, 0.085f, 0.5f);
            Air(0.004f, 0.11f, version == 1 ? 0.2f : 0.32f, new Line(0, 2100, 0.11f, 1300), 1.1f, new Line(0, 1, 0.03f, 0.5f, 0.11f, 0), 0.6f, 90);
            if (version == 2) Thud(0.045f, 0.5f, 190 * v, 88 * v, 0.06f, 0.4f); // a grace note
            Finish(0.36f);
        }

        /// A big dog, once or twice.
        void Bark(float v, int version)
        {
            float t = 0;
            for (int i = 0; i < (version == 2 ? 2 : 1); i++)
            {
                float l = Dice(0.15f, 0.2f);
                Throat(t, l, 1, new Voice { Size = 1.02f * v, Edge = 0.8f, Rough = 0.12f, Breath = 0.3f, Drive = 2.4f, Growl = 0.35f, GrowlRate = 60 },
                    new Line(0, 210 * v, 0.03f, 420 * v, l * 0.5f, 360 * v, l, 170 * v), new Line(0, 0.1f, 0.05f, 1, l, 0.25f), new Line(0, 0, 0.012f, 1, l * 0.55f, 0.75f, l, 0));
                t += l + Dice(0.09f, 0.14f);
            }
            Finish(0.36f);
        }

        // ---------------------------------------------------------------- Blows that tell, and what is heard from a lair

        /// A skull, or a bone.
        void Crunch(float v)
        {
            Crack(0, 0.9f, 760 * v);
            Crack(Dice(0.02f, 0.035f), 0.5f, 1150 * v);
            Thud(0, 1, 210 * v, 70, 0.05f, 0.8f);
            Ticks(0.01f, 0.18f, 0.5f, new Line(0, 170, 0.18f, 25), 700, 2600, 0.005f, 0.6f);
            Finish(0.38f);
        }

        /// A long cut that goes home.
        void Slash(float v)
        {
            Air(0, 0.3f, 0.8f, new Line(0, 3600 * v, 0.08f, 2100, 0.3f, 480), 1.6f, new Line(0, 0, 0.015f, 1, 0.12f, 0.5f, 0.3f, 0), 0.5f, 70);
            Thud(0.012f, 0.9f, 150 * v, 58, 0.07f, 0.8f);
            Ticks(0.02f, 0.26f, 0.5f, new Line(0, 230, 0.26f, 20), 420, 1900, 0.007f, 0.65f);
            Finish(0.38f);
        }

        /// Teeth on a bone, tearing and smacking.
        void Gnaw(float v)
        {
            float t = 0;
            for (int i = 0; i < 4; i++)
            {
                float l = Dice(0.13f, 0.22f);
                Ticks(t, l, 0.6f, new Line(0, 60, l * 0.6f, 150, l, 20), 420 * v, 1700 * v, 0.008f, 0.5f);
                Air(t, l, 0.3f, new Line(0, 500 * v, l, 1300 * v), 1.6f, new Line(0, 0, l * 0.5f, 1, l, 0), 0.6f, 30);
                if (i % 2 == 0) Tick(t + l * 0.6f, 0.5f, 1500 * v, 0.006f, 0.5f);
                t += l + Dice(0.08f, 0.24f);
            }
            Finish(0.3f);
        }

        /// It sleeps. In, and rattling out.
        void Snore(float v, int version)
        {
            float l = Dice(1, 1.3f), hz = version == 1 ? 52 : 40;
            Air(0, l, 0.5f, new Line(0, 380 * v, l, 900 * v), 1.2f, new Line(0, 0, l * 0.6f, 1, l, 0), 0.7f, 19);
            Throat(l * 1.1f, l * 1.2f, 0.7f, new Voice { Size = 1.15f * v, Rough = 0.25f, Breath = 0.9f, Drive = 1.6f, Growl = 0.6f, GrowlRate = 21 },
                new Line(0, hz * v, l * 0.5f, hz * 1.2f * v, l * 1.2f, hz * 0.8f), new Line(0, 0.2f, l * 0.5f, 0.35f, l * 1.2f, 0.1f), new Line(0, 0, l * 0.3f, 1, l * 1.2f, 0));
            Finish(0.24f);
        }

        /// Claws in the earth.
        void Scrape(float v)
        {
            float t = 0;
            for (int i = 0; i < 3; i++)
            {
                float l = Dice(0.16f, 0.24f);
                Air(t, l, 0.8f, new Line(0, 900 * v, l * 0.6f, 2100 * v, l, 700), 1, new Line(0, 0, l * 0.4f, 1, l, 0), 0.8f, 55);
                Ticks(t + 0.03f, l, 0.35f, new Line(0, 140, l, 40), 700, 2800, 0.004f, 0.6f);
                Thud(t + l * 0.8f, 0.25f, 120, 70, 0.04f, 0.5f);
                t += l + Dice(0.1f, 0.2f);
            }
            Finish(0.26f);
        }

        // ---------------------------------------------------------------- Zombie: lungs full of earth and water

        /// Something boils in its throat.
        void Gurgle(float start, float l, float loud, float v) =>
            Ticks(start, l, loud, new Line(0, 14, l * 0.4f, 46, l, 10), 240 * v, 900 * v, 0.011f, 0.25f);

        void ZombieCall(float v, int version)
        {
            float l = version == 1 ? Dice(1.1f, 1.4f) : Dice(1.8f, 2.5f), hz = version == 2 ? 118 : version == 3 ? 66 : 84;
            var dead = new Voice { Size = 0.86f * v, Rough = 0.17f, Breath = 0.45f, Drive = 2.4f, Growl = 0.3f, GrowlRate = 13, Double = 0.4f };
            Throat(0, l, 0.9f, dead, new Line(0, hz * 0.8f * v, l * 0.3f, hz * 1.2f * v, l * 0.7f, hz * v, l, hz * 0.6f), new Line(0, 0.05f, l * 0.35f, version == 1 ? 0.85f : 0.5f, l * 0.6f, 0.65f, l, 0.1f),
                new Line(0, 0, l * 0.2f, 0.8f, l * 0.5f, 1, l * 0.75f, 0.7f, l, 0));
            // A second note that does not fit the first.
            if (version != 1) Throat(l * 0.25f, l * 0.6f, 0.35f, new Voice { Size = 1.1f * v, Front = 0.2f, Rough = 0.1f, Breath = 0.8f, Drive = 1.6f, Shiver = 0.04f, ShiverRate = 4 },
                new Line(0, hz * 2.9f, l * 0.3f, hz * 3.4f, l * 0.6f, hz * 2.4f), new Line(0, 0.1f, l * 0.3f, 0.6f, l * 0.6f, 0.1f), new Line(0, 0, l * 0.3f, 1, l * 0.6f, 0));
            Gurgle(l * 0.1f, l * 0.75f, 0.3f, v);
            Dull(2600);
            Forest(0.22f, 0.5f, 0.3f);
            Finish(0.29f);
        }

        void ZombieAttack(float v, int version)
        {
            float l = Dice(0.75f, 1.05f), hz = version == 1 ? 175 : 128;
            Throat(0, l, 1, new Voice { Size = 0.84f * v, Edge = 0.45f, Rough = 0.2f, Breath = 0.45f, Drive = 2.8f, Growl = 0.5f, GrowlRate = 31, Double = 0.45f },
                new Line(0, hz * 0.6f * v, l * 0.35f, hz * 1.35f * v, l * 0.7f, hz * v, l, hz * 0.5f), new Line(0, 0.1f, l * 0.35f, 1, l * 0.75f, 0.7f, l * 0.85f, 0), new Line(0, 0, l * 0.15f, 0.7f, l * 0.45f, 1, l, 0));
            Air(0, l * 0.9f, 0.3f, new Line(0, 700, l * 0.4f, 1900, l, 700), 1.4f, new Line(0, 0, l * 0.3f, 1, l * 0.9f, 0), 0.5f, 26);
            Gurgle(0.05f, l * 0.6f, 0.3f, v);
            Tick(l * 0.72f, 0.5f, 1900 * v, 0.006f, 0.5f); // the teeth
            Tick(l * 0.72f + 0.012f, 0.35f, 1300 * v, 0.008f, 0.4f);
            Finish(0.36f);
        }

        void ZombieHurt(float v)
        {
            float l = Dice(0.35f, 0.5f);
            Throat(0, l, 1, new Voice { Size = 0.88f * v, Rough = 0.2f, Breath = 0.6f, Drive = 2.6f, Double = 0.4f },
                new Line(0, 125 * v, 0.06f, 165 * v, l, 70), new Line(0, 0.2f, 0.07f, 0.7f, l, 0.1f), new Line(0, 0, 0.03f, 1, l * 0.5f, 0.55f, l, 0));
            Ticks(0.01f, 0.22f, 0.45f, new Line(0, 130, 0.22f, 20), 380, 1700, 0.007f, 0.5f); // wet
            Air(0, 0.2f, 0.35f, new Line(0, 1300, 0.2f, 420), 1.1f, new Line(0, 0, 0.02f, 1, 0.2f, 0), 0.5f, 40);
            Finish(0.32f);
        }

        void ZombieDie(float v, int version)
        {
            float l = Dice(1.3f, 1.7f), down = l * Dice(0.62f, 0.7f);
            Throat(0, l, 0.9f, new Voice { Size = 0.84f * v, Rough = 0.24f, Breath = 0.6f, Drive = 2.6f, Growl = 0.4f, GrowlRate = 17, Double = 0.5f },
                new Line(0, 130 * v, 0.12f, 175 * v, l * 0.5f, 80, l, 22), new Line(0, 0.3f, 0.14f, 0.9f, l, 0.05f), new Line(0, 0, 0.05f, 1, l * 0.4f, 0.7f, l, 0));
            Gurgle(l * 0.25f, l * 0.7f, 0.4f, v);
            Thud(down, 0.9f, 105, 46, 0.09f, 0.7f);
            Thud(down + 0.13f, 0.5f, 125, 62, 0.06f, 0.6f);
            Ticks(down, 0.35f, 0.25f, new Line(0, 120, 0.35f, 10), 500, 2400, 0.006f, 0.75f);
            if (version == 1) Crack(down - 0.02f, 0.35f, 620 * v); // a bone
            Finish(0.31f);
        }

        // ---------------------------------------------------------------- Bows and powder

        void BowDraw(float v)
        {
            const float l = 0.6f;
            Creak(0, l, 0.7f, new Line(0, 26 * v, l * 0.7f, 85 * v, l, 48 * v), 2.1f * v, new Line(0, 0, 0.08f, 0.5f, l * 0.75f, 1, l, 0));
            Ticks(0.03f, l - 0.08f, 0.3f, new Line(0, 30, l * 0.7f, 75, l, 12), 1500, 4200, 0.003f, 0.4f); // the string stretches
            Air(0, l, 0.12f, new Line(0, 1700, l, 2600), 1.2f, new Line(0, 0, l * 0.3f, 1, l, 0), 0.5f, 18); // his sleeve
            Finish(0.2f);
        }

        void BowShot(float v)
        {
            Tick(0, 0.7f, 2300, 0.003f, 0.8f);
            Ring(0, 0.8f, 128 * v, 0.085f, new[] { 1, 2.02f, 3.05f, 4.1f, 5.2f }, 0.35f, 0.01f); // string
            Ring(0.002f, 0.4f, 310 * v, 0.04f, wood, 0.4f, 0.05f);
            Thud(0, 0.5f, 190, 95, 0.03f, 0.4f);
            Air(0.01f, 0.34f, 0.7f, new Line(0, 2800 * v, 0.12f, 1900 * v, 0.34f, 750), 2.4f, new Line(0, 0, 0.03f, 1, 0.34f, 0), 0.3f, 50);
            Finish(0.28f);
        }

        void ArrowHit(float v)
        {
            Tick(0, 0.6f, 2100, 0.003f, 0.8f);
            Thud(0, 1, 230 * v, 92, 0.035f, 0.8f);
            Ring(0.002f, 0.45f, 185 * v, 0.05f, wood, 0.5f, 0.04f);
            for (int i = 0; i < 5; i++) Tick(0.022f + i * 0.021f, 0.22f - i * 0.035f, 420 * v, 0.006f, 0.15f); // the shaft trembles
            Finish(0.3f);
        }

        void GunShot(float v)
        {
            // The powder in the pan, the crack, the boom, and the forest that throws it back.
            const float at = 0.05f;
            Air(0, 0.08f, 0.5f, new Line(0, 3800, 0.08f, 5200), 1, new Line(0, 0, 0.02f, 1, 0.08f, 0.6f), 0.4f, 60);
            Tick(at, 2.4f, 2600, 0.005f, 0.9f);
            Tick(at + 0.001f, 1.6f, 900, 0.012f, 0.9f);
            Thud(at, 2.6f, 190 * v, 44, 0.13f, 1);
            Air(at, 0.5f, 2.2f, new Line(0, 1500 * v, 0.1f, 620, 0.5f, 210), 0.7f, new Line(0, 1, 0.05f, 0.8f, 0.18f, 0.3f, 0.5f, 0));
            foreach (var (late, loud) in new[] { (0.24f, 0.5f), (0.43f, 0.32f), (0.71f, 0.2f) })
            {
                Thud(at + late * v, loud * 1.1f, 130, 48, 0.1f, 0.2f);
                Air(at + late * v, 0.35f, loud, new Line(0, 700, 0.35f, 230), 0.8f, new Line(0, 0, 0.03f, 1, 0.35f, 0));
            }
            Forest(0.35f, 1.3f, 0.3f, 1.25f);
            Finish(0.46f);
        }

        void GunLoad(float v)
        {
            // The ramrod goes down twice, scraping; then the cock clicks.
            for (int i = 0; i < 2; i++)
            {
                float t = i * 0.33f;
                Air(t, 0.24f, 0.4f, new Line(0, 1500 * v, 0.24f, 2900 * v), 3, new Line(0, 0, 0.16f, 1, 0.24f, 0), 0.6f, 60);
                Ticks(t, 0.22f, 0.2f, new Line(0, 90, 0.22f, 160), 1800, 4200, 0.003f, 0.5f);
                Thud(t + 0.24f, 0.5f, 210 * v, 130, 0.025f, 0.4f);
                Ring(t + 0.24f, 0.22f, 880 * v, 0.05f, steel, 0.4f, 0.04f);
            }
            foreach (float t in new[] { 0.79f, 0.92f }) { Tick(t, 0.9f, 3100 * v, 0.003f, 0.6f); Ring(t, 0.3f, 1950 * v, 0.035f, steel, 0.4f, 0.04f); Tick(t + 0.012f, 0.4f, 1500, 0.004f, 0.5f); }
            Finish(0.22f);
        }

        // ---------------------------------------------------------------- The horse and its cart

        /// Lips flap in the breath.
        void Snort(float t, float l, float loud, float v)
        {
            Air(t, l, loud, new Line(0, 1100 * v, l * 0.3f, 1500 * v, l, 520), 1, new Line(0, 0, 0.04f, 1, l * 0.5f, 0.6f, l, 0), 0.3f, 20);
            Throat(t, l, loud * 0.7f, new Voice { Size = 0.6f * v, Rough = 0.3f, Breath = 2.2f, Drive = 1.8f, Growl = 0.95f, GrowlRate = 27 }, new Line(0, 34, l, 22), new Line(0, 0.4f, l, 0.1f), new Line(0, 0, 0.05f, 1, l * 0.6f, 0.7f, l, 0));
        }

        void HorseCall(float v, int version)
        {
            if (version == 0) Snort(0, 0.75f, 1, v);
            else if (version == 1)
            {
                Snort(0, 0.38f, 0.9f, v * 1.05f); Snort(0.5f, 0.6f, 0.8f, v * 0.95f);
            }
            else
            {
                // A whinny: high at first, and it falls in trembles.
                float l = version == 2 ? 1.55f : 1.1f;
                Throat(0, l, 1, new Voice { Size = 0.8f * v, Front = 0.35f, Edge = 0.4f, Rough = 0.06f, Breath = 0.3f, Drive = 1.8f, Shiver = 0.11f, ShiverRate = 11.5f, Growl = 0.45f, GrowlRate = 11.5f, Double = 0.15f },
                    new Line(0, 620 * v, l * 0.12f, 1080 * v, l * 0.45f, 860 * v, l * 0.8f, 520 * v, l, 300 * v), new Line(0, 0.2f, l * 0.15f, 0.9f, l * 0.7f, 0.5f, l, 0.1f), new Line(0, 0, l * 0.07f, 1, l * 0.55f, 0.75f, l, 0));
                Snort(l * 0.93f, 0.45f, 0.45f, v);
            }
            Forest(0.18f, 0.45f, 0.35f);
            Finish(version < 2 ? 0.24f : 0.3f);
        }

        void Hoof(float v)
        {
            Thud(0, 1, 150 * v, 68, 0.03f, 0.55f);
            Ring(0, 0.3f, 330 * v, 0.018f, wood, 0.4f, 0.08f); // horn, hollow below
            Ticks(0.002f, 0.09f, 0.3f, new Line(0, 260, 0.09f, 30), 500, 2300 * v, 0.005f, 0.8f);
            Finish(0.24f);
        }

        void CartRoll(float v, int version)
        {
            float l = Dice(0.95f, 1.1f), at = version * 0.13f + 0.2f;
            Air(0, l, 0.7f, new Line(0, 110 * v, l * 0.5f, 170 * v, l, 105), 1, new Line(0, 0, l * 0.25f, 1, l * 0.7f, 0.8f, l, 0), 0.6f, 13);
            Creak(at * 0.6f, l * 0.55f, 0.4f, new Line(0, 34 * v, l * 0.25f, 78 * v, l * 0.55f, 40 * v), 1.35f * v, new Line(0, 0, l * 0.2f, 1, l * 0.55f, 0));
            Thud(at, 0.3f, 120, 62, 0.05f, 0.4f);
            Thud(at + 0.32f, 0.2f, 140, 70, 0.04f, 0.4f);
            Ticks(0, l, 0.14f, new Line(0, 25, l * 0.5f, 60, l, 20), 400, 1900, 0.005f, 0.7f); // gravel
            Dull(2600);
            Finish(0.17f);
        }

        // ---------------------------------------------------------------- The sky

        void Thunder(float v, int version)
        {
            float l = version == 0 ? 6 : version == 1 ? 7.5f : 5;
            Air(0, l, 1, new Line(0, 130 * v, l * 0.25f, 82 * v, l, 48), 0.7f, new Line(0, 0, 0.25f, 0.8f, l * 0.2f, 1, l * 0.4f, 0.5f, l * 0.55f, 0.75f, l, 0), 0.75f, 5);
            Air(0, l * 0.6f, 0.4f, new Line(0, 420 * v, l * 0.6f, 160), 0.8f, new Line(0, 0, 0.12f, 1, l * 0.3f, 0.35f, l * 0.6f, 0), 0.8f, 9);
            // It rolls from cloud to cloud.
            for (float t = Dice(0.05f, 0.3f); t < l * 0.75f; t += Dice(0.25f, 0.9f)) Thud(t, Dice(0.3f, 1) * (1 - t / l), Dice(75, 110), 34, Dice(0.14f, 0.32f), 0.1f);
            Dull(700);
            Forest(0.5f, 2.2f, 0.2f, 1.25f);
            Finish(0.34f);
        }
    }
}
