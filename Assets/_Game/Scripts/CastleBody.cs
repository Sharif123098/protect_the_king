using UnityEngine;

namespace ProtectTheKing
{
    /// Draws those who live in the castle and look like nobody else: the men of its own guard, the messenger on the road, and the priest.
    sealed partial class FigureBody
    {
        /// Whoever is counted from here on is one of these.
        public const int Own = 100;

        readonly bool castle;

        /// The castle's own guards: a long tabard of grey cloth with a blue tower, a kettle helmet, no cloak.
        void DressCastle(float stout)
        {
            s.Group = 10;
            Tunic(Ink.Pale, Ink.DeepBlue, 0.5f, 0.222f, stout, 8, 0.05f);
            s.Bones = Trunk;
            s.Loft(14, Ink.Pale, new[] { new Ring(1.06f, 0.153f * stout, 0.123f, 0.115f, 0, -0.06f), new Ring(1.18f, 0.161f * stout, 0.131f, 0.117f), new Ring(1.3f, 0.184f * stout, 0.143f, 0.133f, 0, 0.05f), new Ring(1.39f, 0.187f, 0.127f, 0.131f), new Ring(1.43f, 0.15f, 0.108f, 0.12f) }, false, 0, 2.3f);
            // The tower on the breast, and one side of the skirt in blue.
            s.Box(V(0, 1.25f, 0.138f), V(0.075f, 0.13f, 0.016f), Ink.DeepBlue);
            for (int i = -1; i <= 1; i++) s.Box(V(i * 0.035f, 1.327f, 0.139f), V(0.022f, 0.032f, 0.016f), Ink.DeepBlue);
            s.Box(V(0, 1.205f, 0.147f), V(0.024f, 0.045f, 0.004f), Ink.Pale);
            Belt(stout);
            if (duty == Duty.Torch) { s.Group = 10; Shawl(Ink.DeepBlue, 1.3f, 0.32f); }
            Pauldrons(Ink.Steel, Ink.Leather, 0.082f, 2);
            s.Group = 13;
            MailHood();
            float brim = 0.185f + man % 3 * 0.008f;
            Bowl(Ink.Steel, 0.15f, man % 2 * 0.02f, man % 2 == 1);
            s.Loft(16, Ink.Steel, new[] { new Ring(0.105f, brim, brim + 0.018f, brim + 0.02f, 0, -0.05f), new Ring(0.111f, brim, brim + 0.018f, brim + 0.02f, 0, 0.12f), new Ring(0.15f, 0.115f, 0.137f, 0.143f), new Ring(0.166f, 0.091f, 0.113f, 0.119f, 0, -0.12f) }, true);
            s.AtFeet();
            if (duty != Duty.Outer) return;
            // A halberd: the grip is 0.95 m above its butt.
            OnWeapon();
            s.Rod(V(0, 0, -0.95f), V(0, 0, 1.12f), 0.017f, 0.0155f, Ink.Wood, 6);
            s.Rod(V(0, 0, -0.96f), V(0, 0, -0.86f), 0.011f, 0.019f, Ink.Iron, 6);
            s.Rod(V(0, 0, 0.8f), V(0, 0, 1.2f), 0.022f, 0.015f, Ink.Iron, 6);
            s.Blade(1.18f, 1.25f, 1.52f, 0.026f, 0.01f, Ink.Pale, 1);
            var across = Quaternion.Euler(0, -90, 0);
            s.Plate(new[] { new Vector2(0.9f, 0.01f), new Vector2(0.85f, 0.17f), new Vector2(0.98f, 0.2f), new Vector2(1.13f, 0.17f), new Vector2(1.08f, 0.01f) }, Vector3.zero, across, 0.012f, Ink.Pale);
            s.Plate(new[] { new Vector2(1.04f, -0.01f), new Vector2(0.95f, -0.15f), new Vector2(0.95f, -0.01f) }, Vector3.zero, across, 0.012f, Ink.Steel);
            // A shield with a straight top and a point below.
            s.Group = 32;
            s.On(Bone.Extra);
            s.At(Bone.GripL);
            var outline = new[] { new Vector2(-0.21f, 0.3f), new Vector2(0, 0.315f), new Vector2(0.21f, 0.3f), new Vector2(0.215f, 0.08f), new Vector2(0.17f, -0.13f), new Vector2(0.09f, -0.28f), new Vector2(0, -0.36f), new Vector2(-0.09f, -0.28f), new Vector2(-0.17f, -0.13f), new Vector2(-0.215f, 0.08f) };
            var bulge = new Vector2(0.55f, 0.25f);
            s.Board(outline, bulge, Ink.Steel, Ink.Pale, 0.92f);
            s.Stripe(new Vector2(0, -0.22f), new Vector2(0, 0.14f), 0.15f, bulge, Ink.DeepBlue, 4);
            for (int i = -1; i <= 1; i++) s.Stripe(new Vector2(i * 0.066f, 0.14f), new Vector2(i * 0.066f, 0.2f), 0.036f, bulge, Ink.DeepBlue, 1);
        }

        /// People with a special errand.
        void Special()
        {
            if (man == Own) Messenger(); else Priest();
        }

        /// He has ridden the whole night: mud to the knees, a grey cloak, a hood pushed half back, and a satchel with a seal.
        void Messenger()
        {
            face = 8;
            for (int side = -1; side <= 1; side += 2) { Leg(side, Ink.Hide, Ink.Umber, false); Sleeve(side, Ink.DeepRed, Ink.Leather, Ink.Tan, 0.96f, false); }
            flesh = Ink.Tan;
            Torso(Ink.DeepRed, 0.94f);
            Tunic(Ink.DeepRed, Ink.Umber, 0.64f, 0.2f, 0.95f, 8, 0.06f);
            Belt(0.95f, Ink.Leather, Ink.Gold);
            CloakOn(Ink.Hide, Ink.Umber, 0.36f, 0.27f, 96, Ink.Umber, 0.1f);
            s.On(Bone.Chest);
            s.Ball(V(0.07f, 1.43f, 0.115f), V(0.026f, 0.026f, 0.014f), Ink.Gold, -90, 7, 4);
            // The strap of the satchel, across the breast.
            s.Bones = Trunk;
            s.At(V(0, 1.23f, 0), Quaternion.Euler(0, 0, 38));
            s.Loft(14, Ink.Leather, new[] { new Ring(-0.02f, 0.2f, 0.152f, 0.14f, 0, -0.05f), new Ring(0.02f, 0.2f, 0.154f, 0.142f, 0, 0.05f) }, true);
            s.AtFeet();
            s.On(Bone.Hips);
            var hang = Quaternion.Euler(0, 78, 6);
            s.Box(V(0.215f, 0.86f, 0.02f), V(0.28f, 0.21f, 0.075f), Ink.Leather, hang, 0, 0.94f);
            s.Box(V(0.235f, 0.9f, 0.022f), V(0.29f, 0.12f, 0.065f), Ink.Hide, hang);
            s.Ball(V(0.27f, 0.855f, 0.03f), V(0.014f, 0.024f, 0.024f), Ink.Crimson, -90, 7, 4);
            // A roll of letters looks out of it.
            s.Rod(V(0.21f, 0.93f, -0.06f), V(0.215f, 1.03f, -0.075f), 0.017f, 0.017f, Ink.Bone, 7);
            Head();
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            Hair(Ink.Hair);
            s.AtFeet();
            Hood(Ink.Hide, -0.012f, false);
        }

        /// A black robe to the ground, a white collar, and a cross of silver.
        void Priest()
        {
            face = 5;
            for (int side = -1; side <= 1; side += 2) { Leg(side, Ink.Rag, Ink.Boot, false); Sleeve(side, Ink.Night, Ink.Night, Ink.Skin, 0.98f, false, 0.06f); }
            flesh = Ink.Skin;
            Torso(Ink.Night, 1.06f);
            Skirts(Ink.Night, Ink.Umber, 0.08f, 0.25f, 0.158f, 0.05f, 0, 10);
            Belt(1.08f, Ink.Rope, Ink.Rope);
            Shawl(Ink.Bone, 1.4f, 0.27f);
            s.On(Bone.Chest);
            s.Box(V(0, 1.2f, 0.152f), V(0.014f, 0.11f, 0.01f), Ink.Pale);
            s.Box(V(0, 1.225f, 0.152f), V(0.062f, 0.014f, 0.01f), Ink.Pale);
            Head();
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            Hair(Ink.Grey, 0.03f);
        }
    }
}
