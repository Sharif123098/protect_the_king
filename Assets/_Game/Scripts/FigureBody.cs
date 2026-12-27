using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// The numbers of the bones, their rest places (standing upright, arms hanging) and what they hang on.
    static class Bone
    {
        public const int Hips = 0, Waist = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10,
            ThighL = 11, ShinL = 12, FootL = 13, ThighR = 14, ShinR = 15, FootR = 16, Cloak = 17, Hem = 18, Weapon = 19, Extra = 20, Extra2 = 21;
        public const float ShoulderX = 0.2f, ThighX = 0.092f, Upper = 0.29f, Fore = 0.26f, Grip = 0.08f, Thigh = 0.415f, Shin = 0.42f, Ankle = 0.085f;
        public static readonly string[] Names =
        {
            "Hips", "Waist", "Chest", "Neck", "Head", "Left Arm", "Left Forearm", "Left Hand", "Right Arm", "Right Forearm", "Right Hand",
            "Left Thigh", "Left Shin", "Left Foot", "Right Thigh", "Right Shin", "Right Foot", "Cloak", "Cloak Hem", "Weapon", "Held", "Held End"
        };
        public static readonly int[] Parent = { -1, Hips, Waist, Chest, Neck, Chest, ArmL, ForeL, Chest, ArmR, ForeR, Hips, ThighL, ShinL, Hips, ThighR, ShinR, Chest, Cloak, HandR, HandL, Extra };
        public static readonly Vector3[] Rest =
        {
            new Vector3(0, 0.95f, 0), new Vector3(0, 1.07f, 0), new Vector3(0, 1.22f, 0), new Vector3(0, 1.49f, 0), new Vector3(0, 1.56f, 0.01f),
            new Vector3(-ShoulderX, 1.42f, 0), new Vector3(-ShoulderX, 1.13f, 0), new Vector3(-ShoulderX, 0.87f, 0),
            new Vector3(ShoulderX, 1.42f, 0), new Vector3(ShoulderX, 1.13f, 0), new Vector3(ShoulderX, 0.87f, 0),
            new Vector3(-ThighX, 0.92f, 0), new Vector3(-ThighX, 0.505f, 0), new Vector3(-ThighX, Ankle, 0),
            new Vector3(ThighX, 0.92f, 0), new Vector3(ThighX, 0.505f, 0), new Vector3(ThighX, Ankle, 0),
            new Vector3(0, 1.44f, -0.09f), new Vector3(0, 0.86f, -0.12f), GripR, GripL, GripL
        };
        public static Vector3 GripL => new Vector3(-ShoulderX, 0.79f, 0);
        public static Vector3 GripR => new Vector3(ShoulderX, 0.79f, 0);
        /// A blade in its sheath at the left hip.
        public static readonly Vector3 Sheath = new Vector3(-0.185f, 1.03f, 0.08f);
        public static readonly Quaternion SheathTurn = Quaternion.LookRotation(new Vector3(-0.22f, -0.93f, -0.2f), new Vector3(0, -0.2f, 0.98f));
        public const float PoleHead = 1.72f, LanternArm = 0.4f, FlagHalf = 0.45f;
    }

    /// Draws the people: which clothes, armour and faces each kind has.
    sealed partial class FigureBody
    {
        readonly Role role;
        readonly Duty duty;
        readonly int man;
        readonly Shape s;
        readonly bool guard, king, enemy, coachman;

        FigureBody(Role role, Duty duty, int man, bool fine)
        {
            this.role = role; this.duty = duty; castle = role == Role.Guard && man >= Own; this.man = castle ? man - Own : man;
            guard = role == Role.Guard; king = role == Role.King; enemy = role == Role.Enemy; coachman = role == Role.Coachman;
            s = new Shape(fine);
        }

        public static bool Sheathed(Role role, Duty duty) => role == Role.King || role == Role.Guard && (duty == Duty.Torch || duty == Duty.Scout || duty == Duty.Banner || duty == Duty.Archer || duty == Duty.Hound || duty == Duty.Monk || duty == Duty.Alchemist);
        public static bool HasShield(Role role, Duty duty) => role == Role.Guard && (duty == Duty.Shield || duty == Duty.Outer || duty == Duty.Rider);
        public static int Count(Role role, Duty duty) => role != Role.Guard || duty == Duty.Torch || duty == Duty.Archer || duty == Duty.Gunner || duty == Duty.Axeman || (int)duty >= ArmyPlan.FirstMore && duty != Duty.Monk ? 20 : duty == Duty.Banner || duty == Duty.Monk ? 22 : 21;

        /// Rest place and turn of a bone in the space of the figure.
        public static void Rest(Role role, Duty duty, int bone, out Vector3 place, out Quaternion turn)
        {
            place = Bone.Rest[bone];
            turn = Quaternion.identity;
            if (bone == Bone.Weapon && Sheathed(role, duty)) { place = Bone.Sheath; turn = Bone.SheathTurn; }
            if (bone >= Bone.Extra && role == Role.Guard && duty == Duty.Banner) place += new Vector3(0, bone == Bone.Extra2 ? -Bone.FlagHalf : 0, Bone.PoleHead);
            if (bone >= Bone.Extra && role == Role.Guard && duty == Duty.Monk) place += new Vector3(0, bone == Bone.Extra2 ? -0.4f : -0.2f, MonkHead - 0.02f);
            if (bone == Bone.Extra && role == Role.Guard && duty == Duty.Scout) place += new Vector3(0, 0, Bone.LanternArm);
        }

        public static Mesh Draw(string name, Role role, Duty duty, int man, bool fine)
        {
            var body = new FigureBody(role, duty, man, fine);
            if (role == Role.Dummy) { body.Dummy(); return body.s.Finish(name, null); }
            body.Person();
            var bind = new Matrix4x4[Count(role, duty)];
            for (int i = 0; i < bind.Length; i++)
            {
                Rest(role, duty, i, out var place, out var turn);
                bind[i] = Matrix4x4.TRS(place, turn, Vector3.one).inverse;
            }
            return body.s.Finish(name, bind);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Part(float from, float to, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

        // ---------------------------------------------------------------- Which bones carry what

        static (int, int, float) Trunk(Vector3 p) =>
            p.y < 1.11f ? (Bone.Hips, Bone.Waist, Part(0.96f, 1.1f, p.y)) : p.y < 1.4f ? (Bone.Waist, Bone.Chest, Part(1.12f, 1.27f, p.y)) :
            p.y < 1.525f ? (Bone.Chest, Bone.Neck, Part(1.46f, 1.52f, p.y)) : (Bone.Neck, Bone.Head, Part(1.53f, 1.59f, p.y));

        /// Skirts: the sides go along with the legs.
        static (int, int, float) Skirt(Vector3 p) =>
            (Bone.Hips, p.x > 0 ? Bone.ThighR : Bone.ThighL, Part(1.02f, 0.72f, p.y) * Mathf.Lerp(0.32f, 0.76f, Part(0, 0.09f, Mathf.Abs(p.x))));

        static (int, int, float) Mantle(Vector3 p) => (Bone.Chest, p.x > 0 ? Bone.ArmR : Bone.ArmL, Part(0.13f, 0.3f, Mathf.Abs(p.x)) * 0.55f);

        static (int, int, float) Hanging(Vector3 p) => p.y > 1.2f ? (Bone.Chest, Bone.Cloak, Part(1.46f, 1.3f, p.y)) : (Bone.Cloak, Bone.Hem, Part(1.02f, 0.72f, p.y));

        static System.Func<Vector3, (int, int, float)> Joint(int upper, int lower, float y, float half) => p => (upper, lower, Part(y + half, y - half, p.y));

        // ---------------------------------------------------------------- Whole people

        void Person()
        {
            if (role >= Role.Queen) { Folk(); return; }
            bool archer = guard && duty == Duty.Archer, gunner = guard && duty == Duty.Gunner, axeman = guard && duty == Duty.Axeman, rider = guard && duty == Duty.Rider;
            bool heavy = guard && duty == Duty.Shield || axeman || rider, scout = guard && duty == Duty.Scout, torch = guard && duty == Duty.Torch, outer = guard && duty == Duty.Outer, banner = guard && duty == Duty.Banner;
            Ink tunic = coachman ? Ink.Umber : king ? Ink.Violet : enemy ? Ink.Rag : scout ? Ink.Moss : archer ? (man % 2 == 0 ? Ink.Umber : Ink.DeepMoss) : gunner ? (man % 2 == 0 ? Ink.DeepRed : Ink.Umber) : axeman ? Ink.Hide : man % 2 == 0 ? Ink.Blue : Ink.DeepBlue;
            Ink trousers = king ? Ink.DeepRed : enemy ? Ink.DarkRag : axeman ? Ink.Cloth : heavy ? Ink.Mail : scout ? Ink.Umber : archer ? Ink.Moss : Ink.Cloth;
            Ink sleeve = coachman ? Ink.Umber : king ? Ink.Violet : enemy ? Ink.Rag : axeman ? Ink.Skin : archer ? Ink.Sack : gunner ? tunic : heavy || outer || banner ? Ink.Mail : scout ? Ink.Umber : torch ? Ink.Hide : Ink.Cloth;
            float stout = king ? 1.06f : enemy ? 0.96f : heavy ? 1.05f : scout || archer ? 0.92f : axeman ? 1.12f : 0.97f + man * 7 % 5 * 0.02f;

            if (More) { (tunic, trousers, sleeve, stout) = MoreInks(); gowned = duty == Duty.Monk; }

            for (int side = -1; side <= 1; side += 2)
            {
                Leg(side, trousers, enemy ? Ink.Hide : king ? Ink.Leather : Ink.Boot, heavy);
                Arm(side, sleeve, axeman ? Ink.Leather : heavy ? Ink.Steel : king ? Ink.Violet : enemy ? Ink.Hide : Ink.Leather, king ? Ink.Tan : enemy ? Ink.Bone : Ink.Boot, heavy);
            }
            Torso(tunic, stout);
            Head();
            if (king) DressKing(); else if (castle) DressCastle(stout); else if (More) DressMore(tunic, stout); else if (coachman) DressCoachman(stout); else if (enemy) DressEnemy(); else if (archer) DressArcher(tunic, stout); else if (gunner) DressGunner(tunic, stout); else if (axeman) DressAxeman(stout); else if (rider) DressRider(tunic); else if (heavy) DressShield(tunic); else if (outer) DressOuter(tunic, stout); else if (torch) DressTorch(tunic, stout); else if (scout) DressScout(tunic, stout); else DressBanner(tunic, stout);
        }

        void Leg(int side, Ink trousers, Ink boot, bool heavy)
        {
            int thigh = side < 0 ? Bone.ThighL : Bone.ThighR, shin = thigh + 1, foot = thigh + 2;
            s.Group = 1 + side; // each leg shades itself only
            s.At(V(side * Bone.ThighX, 0, 0));
            s.Bones = Joint(thigh, shin, 0.505f, 0.05f);
            // Under a gown the thighs are thin and end early, so that they never come through.
            if (gowned) s.Loft(7, trousers, new[] { new Ring(0.3f, 0.044f, 0.042f, 0.052f), new Ring(0.505f, 0.05f, 0.054f, 0.05f), new Ring(0.6f, 0.046f, 0.046f, 0.046f), new Ring(0.72f, 0.03f, 0.03f, 0.03f) });
            else s.Loft(9, trousers, new[] { new Ring(0.3f, 0.044f, 0.042f, 0.052f), new Ring(0.42f, 0.052f, 0.05f, 0.06f, 0, -0.05f), new Ring(0.47f, 0.053f, 0.056f, 0.054f), new Ring(0.505f, 0.056f, 0.062f, 0.052f, 0, 0.06f),
                new Ring(0.55f, 0.058f, 0.06f, 0.058f), new Ring(0.66f, 0.07f, 0.074f, 0.074f), new Ring(0.8f, 0.083f, 0.088f, 0.092f, 0, -0.08f), new Ring(0.95f, 0.086f, 0.09f, 0.1f, 0, -0.15f) });
            if (heavy) s.Ball(V(0, 0.505f, 0.018f), V(0.062f, 0.07f, 0.062f), Ink.Steel, -90, 8, 5);
            // Boots with a turned-down cuff.
            s.Bones = Joint(shin, foot, 0.1f, 0.035f);
            s.Loft(9, boot, new[] { new Ring(0.05f, 0.04f, 0.045f, 0.056f), new Ring(0.11f, 0.041f, 0.046f, 0.052f, 0, -0.06f), new Ring(0.18f, 0.045f, 0.045f, 0.052f, 0, 0.03f), new Ring(0.28f, 0.054f, 0.052f, 0.066f), new Ring(0.385f, 0.06f, 0.058f, 0.068f) });
            s.On(shin);
            if (heavy)
            {
                s.Loft(8, Ink.Steel, new[] { new Ring(0.13f, 0.047f, 0.054f, 0.02f), new Ring(0.3f, 0.058f, 0.064f, 0.02f), new Ring(0.44f, 0.056f, 0.074f, 0.02f, 0, 0.08f) });
                s.Loft(10, Ink.Leather, new[] { new Ring(0.36f, 0.064f, 0.062f, 0.073f), new Ring(0.395f, 0.064f, 0.062f, 0.073f) }, true);
            }
            else s.Loft(10, king ? Ink.Gold : enemy ? Ink.DarkRag : Ink.Leather, new[] { new Ring(0.325f, 0.069f, 0.067f, 0.078f), new Ring(0.41f, 0.067f, 0.064f, 0.075f, 0, 0.08f) }, true);
            if (s.Fine && !king) s.Loft(8, Ink.Leather, new[] { new Ring(0.115f, 0.046f, 0.052f, 0.058f), new Ring(0.14f, 0.047f, 0.052f, 0.058f) });
            // The foot lies along z.
            s.On(foot);
            s.At(V(side * Bone.ThighX, 0, 0), Quaternion.Euler(90, side * 5, 0));
            Ring Toe(float along, float half, float top) => new Ring(along, half, top * 0.5f, top * 0.5f, -top * 0.5f);
            s.Loft(8, heavy ? Ink.Iron : boot, new[] { new Ring(-0.084f, 0.003f, 0.003f, 0.003f, -0.028f), Toe(-0.08f, 0.024f, 0.055f), Toe(-0.066f, 0.037f, 0.085f), Toe(0, 0.042f, 0.108f), Toe(0.065f, 0.047f, 0.088f), Toe(0.13f, 0.049f, 0.062f), Toe(0.18f, 0.04f, 0.048f), Toe(0.203f, 0.02f, 0.034f), new Ring(0.21f, 0.004f, 0.004f, 0.004f, -0.016f) }, false, 0, 2.6f, p => new Vector4(0, 0, 0, p.z > -0.014f ? -0.35f : 0));
            s.AtFeet();
        }

        void Arm(int side, Ink sleeve, Ink guardInk, Ink hand, bool heavy)
        {
            int arm = side < 0 ? Bone.ArmL : Bone.ArmR, fore = arm + 1;
            float thick = king || heavy ? 1.08f : guard && duty == Duty.Scout ? 0.92f : enemy ? 0.9f : 1;
            s.Group = 6 + side;
            s.At(V(side * Bone.ShoulderX, 0, 0));
            s.Bones = Joint(arm, fore, 1.13f, 0.045f);
            Ring O(float y, float x, float front, float back, float shade = 0) => new Ring(y, x * thick, front * thick, back * thick, 0, shade);
            s.Loft(8, sleeve, new[] { O(0.86f, 0.03f, 0.029f, 0.029f), O(0.95f, 0.038f, 0.037f, 0.037f), O(1.05f, 0.046f, 0.046f, 0.044f), O(1.1f, 0.046f, 0.044f, 0.048f, -0.1f), O(1.13f, 0.046f, 0.043f, 0.052f), O(1.17f, 0.049f, 0.046f, 0.05f, -0.05f),
                O(1.27f, 0.055f, 0.057f, 0.054f), O(1.37f, 0.061f, 0.062f, 0.062f), O(1.43f, 0.058f, 0.06f, 0.06f), O(1.465f, 0.036f, 0.04f, 0.04f), O(1.478f, 0.008f, 0.008f, 0.008f) });
            s.On(fore);
            if (king)
            {
                s.Loft(12, Ink.Crimson, new[] { new Ring(0.875f, 0.09f, 0.075f, 0.1f, -0.01f, -0.05f), new Ring(1, 0.07f, 0.062f, 0.075f), new Ring(1.12f, 0.053f, 0.05f, 0.057f) }, true, 0, 2, null, Ink.Fur);
                s.Loft(12, Ink.Gold, new[] { new Ring(0.865f, 0.095f, 0.08f, 0.105f, -0.01f), new Ring(0.895f, 0.09f, 0.075f, 0.1f, -0.01f) }, true);
            }
            else
            {
                s.Loft(8, guardInk, new[] { O(0.875f, 0.037f, 0.037f, 0.037f), O(0.97f, 0.044f, 0.044f, 0.043f, 0.05f), O(1.085f, 0.053f, 0.053f, 0.052f) }, true);
                if (s.Fine) for (int i = 0; i < 2; i++) s.Loft(8, heavy ? Ink.Gold : enemy ? Ink.Rope : Ink.Boot, new[] { O(0.92f + i * 0.09f, 0.043f + i * 0.006f, 0.043f + i * 0.006f, 0.042f + i * 0.006f), O(0.937f + i * 0.09f, 0.044f + i * 0.006f, 0.044f + i * 0.006f, 0.043f + i * 0.006f) });
            }
            Hand(side, hand);
            s.AtFeet();
        }

        /// Hands: the grip runs along z through the fist, the thumb is in front and inside.
        void Hand(int side, Ink hand)
        {
            s.On(side < 0 ? Bone.HandL : Bone.HandR);
            bool folk = role >= Role.Queen;
            if (!king && !enemy && !folk) s.Loft(8, hand, new[] { new Ring(0.835f, 0.035f), new Ring(0.905f, 0.05f) }, true);
            bool open = king || folk || guard && (duty == Duty.Scout || duty == Duty.Banner || duty == Duty.Torch || duty == Duty.Archer || duty == Duty.Hound || duty == Duty.Monk || duty == Duty.Alchemist) && side > 0 || enemy && side < 0;
            s.Ball(V(0, 0.835f, 0), V(0.024f, 0.045f, 0.042f), hand, -90, 8, 4);
            float inner = -side;
            for (int i = 0; i < (s.Fine ? 4 : 1); i++)
            {
                float z = s.Fine ? -0.03f + i * 0.02f : 0, wide = s.Fine ? 0.0185f : 0.075f;
                if (open)
                {
                    float longer = enemy ? 1.5f : i == 0 || i == 3 ? 0.85f : 1;
                    s.Box(V(inner * 0.004f, 0.788f, z), V(0.019f, 0.045f, wide), hand, Quaternion.Euler(0, 0, inner * 12));
                    s.Box(V(inner * 0.017f, 0.752f - (longer - 1) * 0.02f, z), V(0.016f, 0.045f * longer, wide * 0.92f), hand, Quaternion.Euler(0, 0, inner * 30), -0.05f, 1);
                    if (enemy && s.Fine) s.Rod(V(inner * 0.028f, 0.728f, z), V(inner * 0.045f, 0.69f, z + 0.004f), 0.007f, 0.001f, Ink.Night, 4);
                }
                else
                {
                    s.Box(V(-inner * 0.01f, 0.783f, z), V(0.024f, 0.052f, wide), hand);
                    s.Box(V(inner * 0.018f, 0.776f, z), V(0.032f, 0.038f, wide), hand, null, -0.08f);
                }
            }
            if (s.Fine) s.Rod(V(inner * 0.016f, 0.845f, 0.034f), V(inner * (open ? 0.03f : 0.028f), open ? 0.79f : 0.798f, 0.05f), 0.014f, 0.011f, hand, 6);
        }

        void Torso(Ink ink, float stout)
        {
            s.Group = 10;
            s.Bones = Trunk;
            Vector4 Under(Vector3 p) => new Vector4(0, 0, 0, -0.18f * Part(0.12f, 0.17f, Mathf.Abs(p.x)) * Part(1.42f, 1.36f, p.y));
            s.Loft(14, ink, new[] { new Ring(0.86f, 0.12f, 0.09f, 0.1f), new Ring(0.94f, 0.15f * stout, 0.105f, 0.122f), new Ring(1.02f, 0.142f * stout, 0.106f, 0.106f), new Ring(1.09f, 0.133f * stout, 0.104f, 0.094f, 0, -0.06f), new Ring(1.18f, 0.147f * stout, 0.116f, 0.102f),
                new Ring(1.29f, 0.17f * stout, 0.128f, 0.118f, 0, 0.05f), new Ring(1.37f, 0.18f, 0.118f, 0.122f, 0, 0.04f), new Ring(1.42f, 0.166f, 0.1f, 0.115f), new Ring(1.46f, 0.12f, 0.08f, 0.092f), new Ring(1.485f, 0.07f, 0.066f, 0.07f) }, false, 0, 2.3f, Under);
            s.Loft(10, king ? Ink.Tan : role >= Role.Queen ? flesh : enemy ? Ink.DarkRag : guard && duty == Duty.Scout ? Ink.DeepMoss : guard && duty == Duty.Axeman ? Ink.Skin : guard && (duty == Duty.Torch || duty == Duty.Archer || duty == Duty.Gunner || More && duty != Duty.Halberd && duty != Duty.Crossbow) ? Ink.Cloth : Ink.Mail, new[] { new Ring(1.45f, 0.07f, 0.06f, 0.068f), new Ring(1.5f, 0.058f, 0.056f, 0.06f, 0, -0.12f), new Ring(1.6f, 0.056f, 0.052f, 0.06f, 0, -0.12f) });
        }

        void Belt(float stout, Ink strap = Ink.Leather, Ink buckle = Ink.Gold, bool pouch = true, float grow = 0)
        {
            s.Bones = Trunk;
            float x = 0.145f * stout + 0.012f + grow, front = 0.12f + grow, back = 0.118f + grow;
            s.Loft(14, strap, new[] { new Ring(1.025f, x, front, back), new Ring(1.032f, x + 0.006f, front + 0.006f, back + 0.006f), new Ring(1.066f, x + 0.005f, front + 0.006f, back + 0.006f, 0, 0.05f), new Ring(1.073f, x - 0.002f, front, back) });
            s.On(Bone.Hips);
            s.Box(V(0, 1.05f, front + 0.009f), V(0.058f, 0.05f, 0.012f), buckle);
            if (s.Fine) s.Box(V(0, 1.05f, front + 0.015f), V(0.03f, 0.026f, 0.006f), strap, null, -0.2f);
            if (!pouch) return;
            s.Box(V(0.135f * stout, 0.995f, 0.088f), V(0.075f, 0.09f, 0.045f), Ink.Hide, Quaternion.Euler(0, 48, 0), -0.05f, 0.9f);
            s.Box(V(0.138f * stout, 1.025f, 0.093f), V(0.08f, 0.035f, 0.052f), Ink.Leather, Quaternion.Euler(0, 48, 0), 0.05f);
        }

        void Tunic(Ink ink, Ink trim, float hem, float wide, float stout, int folds = 9, float fold = 0.07f)
        {
            s.Bones = Skirt;
            s.Loft(18, ink, new[] { new Ring(hem, wide, wide * 0.93f, wide * 0.98f, 0, -0.02f, fold), new Ring(Mathf.Lerp(hem, 1.05f, 0.45f), Mathf.Lerp(wide, 0.158f, 0.4f), Mathf.Lerp(wide, 0.13f, 0.42f), Mathf.Lerp(wide, 0.135f, 0.4f), 0, 0, fold * 0.6f), new Ring(1.05f, 0.15f * stout, 0.118f, 0.12f, 0, -0.12f, 0.01f) }, true, folds);
            s.Loft(18, trim, new[] { new Ring(hem - 0.012f, wide + 0.006f, wide * 0.93f + 0.006f, wide * 0.98f + 0.006f, 0, -0.04f, fold), new Ring(hem + 0.03f, wide, wide * 0.93f, wide * 0.98f, 0, 0.04f, fold * 0.95f) }, true, folds);
        }

        // ---------------------------------------------------------------- Heads

        void Head()
        {
            s.Group = 12;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            if (enemy) { Skull(); s.AtFeet(); return; }
            int man = role >= Role.Queen ? face : this.man;
            Ink skin = king ? Ink.Tan : man % 5 == 3 ? Ink.Brown : man % 3 == 1 ? Ink.Tan : Ink.Skin;
            float jaw = 1 + (man * 5 % 7 - 3) * 0.02f, lengthwise = 1 + (man * 3 % 5 - 2) * 0.012f;
            Vector4 Face(Vector3 p)
            {
                float x = Mathf.Abs(p.x);
                if (p.z < 0.03f) return Vector4.zero;
                float socket = Part(0.03f, 0, Mathf.Abs(p.y - 0.121f)) * Part(0.028f, 0, Mathf.Abs(x - 0.03f)), cheek = Part(0.05f, 0, Mathf.Abs(p.y - 0.085f)) * Part(0.03f, 0, Mathf.Abs(x - 0.045f));
                return new Vector4(0, 0, -0.012f * socket + 0.004f * cheek, -0.3f * socket + 0.05f * cheek);
            }
            s.Loft(14, skin, new[] { new Ring(-0.012f, 0.02f, 0.05f, 0.02f, 0, -0.2f), new Ring(0, 0.04f * jaw, 0.083f, 0.045f, 0, -0.08f), new Ring(0.022f, 0.054f * jaw, 0.092f, 0.06f), new Ring(0.052f, 0.064f * jaw, 0.093f, 0.078f), new Ring(0.085f * lengthwise, 0.071f, 0.094f, 0.09f), new Ring(0.121f, 0.073f, 0.093f, 0.1f),
                new Ring(0.15f, 0.075f, 0.099f, 0.104f, 0, 0.05f), new Ring(0.19f, 0.071f, 0.087f, 0.098f), new Ring(0.222f, 0.049f, 0.055f, 0.066f), new Ring(0.236f, 0.008f, 0.008f, 0.008f) }, false, 0, 2.25f, Face);
            // Nose, eyes, brows, mouth.
            float nose = 0.121f + man * 7 % 4 * 0.004f, broad = 0.014f + man % 3 * 0.002f;
            Vector3 bridge = V(0, 0.128f, 0.093f), tip = V(0, 0.08f, nose), under = V(0, 0.071f, 0.094f), l = V(-broad, 0.076f, 0.095f), r = V(broad, 0.076f, 0.095f), hump = V(0, 0.105f, 0.108f);
            s.Facet(V(-1, 0.3f, 0.6f), skin, 0.02f, V(-0.009f, 0.125f, 0.088f), bridge, hump, tip, l);
            s.Facet(V(1, 0.3f, 0.6f), skin, 0.02f, V(0.009f, 0.125f, 0.088f), bridge, hump, tip, r);
            s.Facet(V(0, -1, 0.4f), skin, -0.3f, l, tip, r, under);
            Ink hair = king ? Ink.Grey : HairOf(man);
            for (int side = -1; side <= 1; side += 2)
            {
                if (s.Fine) s.Ball(V(side * 0.03f, 0.12f, 0.081f), V(0.0135f, 0.0085f, 0.009f), Ink.White, -90, 6, 3, -0.1f);
                s.Box(V(side * 0.029f, 0.12f, 0.0885f), V(s.Fine ? 0.009f : 0.018f, 0.0115f, 0.005f), Ink.Night);
                s.Box(V(side * 0.031f, 0.139f, 0.0935f), V(0.036f, king ? 0.013f : 0.009f, 0.014f), hair, Quaternion.Euler(12, side * 14, side * (man % 2 == 0 ? -9 : 4)));
                s.Ball(V(side * 0.075f, 0.11f, -0.004f), V(0.01f, 0.026f, 0.016f), skin, -90, 5, 3, -0.05f);
            }
            s.Box(V(0, 0.047f, 0.0905f), V(0.036f, 0.0045f, 0.008f), Ink.DeepRed, null, -0.25f);
            s.Box(V(0, 0.04f, 0.0905f), V(0.028f, 0.008f, 0.008f), skin, null, -0.06f);

            int beard = king ? 5 : new[] { 0, 1, 2, 3, 4, 5, 1, 0, 3, 4, 2 }[man % 11];
            if (beard == 0 || beard == 5) // full, the old men's is long
            {
                float down = beard == 5 ? -0.1f : -0.035f;
                s.Loft(9, hair, new[] { new Ring(down, 0.012f, 0.012f, 0.012f, 0.085f, -0.1f), new Ring(down * 0.55f, 0.043f, 0.04f, 0.03f, 0.068f, -0.02f), new Ring(0.012f, 0.062f, 0.07f, 0.03f, 0.036f), new Ring(0.04f, 0.071f, 0.066f, 0.03f, 0.032f, 0.03f) }, false, 0, 2, p => new Vector4(0, 0, 0, 0.1f * Mathf.Sin(p.x * 260)));
                for (int side = -1; side <= 1; side += 2) s.Loft(5, hair, new[] { new Ring(0.02f, 0.012f, 0.04f, 0.035f, 0.035f, 0, 0, 0, side * 0.06f), new Ring(0.075f, 0.009f, 0.026f, 0.03f, 0.028f, 0, 0, 0, side * 0.068f), new Ring(0.13f, 0.006f, 0.012f, 0.02f, 0.01f, 0, 0, 0, side * 0.072f) });
            }
            if (beard == 3) s.Loft(7, hair, new[] { new Ring(-0.045f, 0.004f, 0.004f, 0.004f, 0.09f, -0.1f), new Ring(-0.01f, 0.02f, 0.02f, 0.02f, 0.078f), new Ring(0.032f, 0.026f, 0.022f, 0.02f, 0.076f) });
            if (beard == 4) s.Loft(9, hair, new[] { new Ring(-0.004f, 0.045f * jaw, 0.05f, 0.03f, 0.036f, -0.1f), new Ring(0.03f, 0.062f * jaw, 0.0605f, 0.03f, 0.034f, 0.05f) }, false, 0, 2.2f);
            if (beard != 2 && beard != 4)
                for (int side = -1; side <= 1; side += 2)
                    s.Rod(V(side * 0.002f, 0.063f, 0.099f), V(side * 0.036f, beard == 1 ? 0.04f : 0.05f, 0.083f), 0.0105f, 0.004f, hair, 5);
            // Hair that shows below helmets and hoods, and a full head of it for those without.
            if (king)
            {
                s.Loft(12, hair, new[] { new Ring(-0.085f, 0.09f, 0.05f, 0.1f, -0.03f, -0.1f, 0.05f, 92), new Ring(0.02f, 0.083f, 0.06f, 0.108f, -0.015f, 0, 0.05f, 76), new Ring(0.12f, 0.081f, 0.08f, 0.116f, 0, 0.03f, 0.03f, 56), new Ring(0.19f, 0.08f, 0.096f, 0.11f, 0, 0.03f, 0, 40), new Ring(0.245f, 0.045f, 0.05f, 0.06f, 0, 0, 0, 0) }, true, 7);
            }
            s.AtFeet();
        }

        /// A helmet's bowl over the skull. Drawn from the chin.
        void Bowl(Ink ink, float from, float high, bool pointed, int sides = 14)
        {
            float top = 0.247f + high;
            s.Loft(sides, ink, pointed
                ? new[] { new Ring(from, 0.09f, 0.112f, 0.118f), new Ring(0.18f, 0.088f, 0.108f, 0.114f), new Ring(0.215f, 0.073f, 0.09f, 0.095f), new Ring(0.25f, 0.047f, 0.058f, 0.06f), new Ring(top, 0.013f, 0.013f, 0.013f), new Ring(top + 0.012f, 0.003f, 0.003f, 0.003f) }
                : new[] { new Ring(from, 0.09f, 0.112f, 0.118f), new Ring(0.175f, 0.09f, 0.11f, 0.117f), new Ring(0.21f, 0.079f, 0.095f, 0.102f), new Ring(top - 0.014f, 0.052f, 0.062f, 0.068f), new Ring(top, 0.004f, 0.004f, 0.004f) });
        }

        /// The mail hood that hangs from a helmet over neck and shoulders.
        void MailHood()
        {
            s.AtFeet();
            s.Bones = Trunk;
            s.Loft(16, Ink.Mail, new[] { new Ring(1.4f, 0.205f, 0.142f, 0.15f, 0, -0.05f, 0.03f), new Ring(1.45f, 0.165f, 0.128f, 0.132f, 0, 0, 0.02f), new Ring(1.5f, 0.1f, 0.1f, 0.1f, 0, -0.06f), new Ring(1.535f, 0.087f, 0.1f, 0.098f, 0.004f) }, false, 8);
            s.Loft(14, Ink.Mail, new[] { new Ring(1.535f, 0.087f, 0.1f, 0.098f, 0.004f, 0, 0, 0.1f), new Ring(1.575f, 0.086f, 0.107f, 0.102f, 0.008f, 0, 0, 30), new Ring(1.64f, 0.085f, 0.107f, 0.112f, 0.01f, 0, 0, 43), new Ring(1.72f, 0.086f, 0.104f, 0.114f, 0.01f, 0, 0, 36) }, true);
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
        }

        /// A cloth hood with an open front, and the mantle it is sewn to.
        void Hood(Ink ink, float deep, bool ragged)
        {
            s.Group = 13;
            s.Bones = Trunk;
            s.At(V(0, 1.56f, 0.012f));
            s.Loft(14, ink, new[] { new Ring(-0.1f, 0.12f, 0.112f, 0.115f, 0, 0, 0.03f, 0.1f), new Ring(-0.055f, 0.097f, 0.106f, 0.108f, 0, -0.1f, 0.03f, 16), new Ring(0.01f, 0.1f, 0.114f + deep, 0.12f, 0, 0, 0.02f, 33), new Ring(0.09f, 0.102f, 0.122f + deep, 0.128f, 0, 0.02f, 0, 40), new Ring(0.15f, 0.099f, 0.128f + deep, 0.13f, 0, 0.03f, 0, 35), new Ring(0.186f, 0.093f, 0.131f + deep, 0.13f, 0, 0.03f, 0, 19),
                new Ring(0.206f, 0.086f, 0.128f + deep, 0.126f, 0, 0.04f), new Ring(0.242f, 0.058f, 0.09f + deep, 0.102f, -0.006f, 0.05f), new Ring(0.262f, 0.02f, 0.034f, 0.06f, -0.02f, 0.03f), new Ring(0.268f, 0.002f, 0.002f, 0.004f, -0.05f) }, true, 7, 2, null, enemy ? Ink.Night : null);
            s.AtFeet();
            s.Bones = Mantle;
            s.Loft(18, ink, new[] { new Ring(1.27f, 0.302f, 0.175f, 0.185f, 0, -0.04f, 0.05f), new Ring(1.36f, 0.298f, 0.17f, 0.178f, 0, 0, 0.035f), new Ring(1.42f, 0.29f, 0.157f, 0.164f, 0, 0.03f, 0.02f), new Ring(1.485f, 0.222f, 0.13f, 0.137f, 0, 0.05f), new Ring(1.505f, 0.115f, 0.108f, 0.11f, 0, -0.1f) }, true, ragged ? 7 : 9);
        }

        /// A cloak that hangs from the shoulders behind the body.
        void CloakOn(Ink ink, Ink trim, float hem, float wide, float open, Ink lining, float fold = 0.06f)
        {
            s.Group = 14;
            s.Bones = Hanging;
            float knee = Mathf.Lerp(hem, 1.3f, 0.4f);
            s.Loft(18, ink, new[] { new Ring(hem, wide, wide * 0.7f, wide * 0.86f, -0.05f, -0.06f, fold, open), new Ring(knee, Mathf.Lerp(wide, 0.25f, 0.35f), wide * 0.6f, Mathf.Lerp(wide, 0.2f, 0.4f) * 0.9f, -0.045f, 0, fold, open), new Ring(1.1f, 0.25f, 0.16f, 0.17f, -0.035f, 0.02f, fold * 0.8f, open), new Ring(1.3f, 0.25f, 0.15f, 0.155f, -0.02f, 0.02f, fold * 0.6f, open - 4),
                new Ring(1.41f, 0.232f, 0.14f, 0.15f, -0.008f, 0.05f, fold * 0.3f, open - 12), new Ring(1.465f, 0.14f, 0.11f, 0.118f, 0, 0, 0, open - 22), new Ring(1.495f, 0.095f, 0.095f, 0.1f, 0, -0.08f, 0, open - 25) }, true, 6, 2, null, lining);
            s.Loft(18, trim, new[] { new Ring(hem - 0.015f, wide + 0.008f, wide * 0.7f, wide * 0.86f + 0.008f, -0.05f, -0.03f, fold, open), new Ring(hem + 0.045f, wide * 0.99f + 0.004f, wide * 0.7f, wide * 0.855f + 0.004f, -0.05f, 0.05f, fold, open) }, true, 6);
        }

        void Pauldrons(Ink ink, Ink trim, float size, int plates)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int arm = side < 0 ? Bone.ArmL : Bone.ArmR;
                s.Group = 20 + side;
                for (int i = 0; i < (s.Fine ? plates : 1); i++)
                {
                    float part = i == 0 ? 0.45f : 0.75f + 0.25f * (i - 1);
                    s.Bones = _ => (Bone.Chest, arm, part);
                    float r = size * (1 - i * 0.05f), y = 1.415f - i * 0.045f;
                    var tilt = Quaternion.Euler(0, 0, side * -(14 - i * 6));
                    s.Ball(V(side * (0.2f + i * 0.008f), y, 0), V(r, r * 0.92f, r * 1.06f), ink, i == 0 ? 0 : -6, 10, 3, 0, tilt);
                    s.At(V(side * (0.2f + i * 0.008f), y, 0), tilt);
                    s.Loft(10, trim, new[] { new Ring(-0.012f, r * 1.03f, r * 1.09f, r * 1.09f), new Ring(0.008f, r * 1.02f, r * 1.08f, r * 1.08f) });
                    s.AtFeet();
                }
            }
        }

        // ---------------------------------------------------------------- Weapons

        /// Blade, guard and grip around the grip point, pointing along z.
        void Sword(float length, float width, Ink steel, Ink fittings)
        {
            s.Rod(V(0, 0, -0.055f), V(0, 0, 0.055f), 0.0135f, 0.0135f, Ink.Leather, 6);
            s.Ball(V(0, 0, -0.075f), V(0.021f, 0.025f, 0.021f), fittings, -90, 6, 4);
            s.Box(V(0, 0, 0.064f), V(0.022f, 0.17f, 0.018f), fittings);
            if (s.Fine) for (int side = -1; side <= 1; side += 2) s.Ball(V(0, side * 0.088f, 0.066f), V(0.013f, 0.013f, 0.013f), fittings, -90, 5, 3);
            s.Blade(0.072f, 0.072f + length * 0.86f, 0.072f + length, width, 0.0055f, steel);
        }

        void OnWeapon()
        {
            s.Group = 30;
            s.On(Bone.Weapon);
            Rest(role, duty, Bone.Weapon, out var place, out var turn);
            s.At(place, turn);
        }

        void Scabbard(float length, float width, Ink ink, Ink fittings)
        {
            s.Group = 31;
            s.On(Bone.Hips);
            s.At(Bone.Sheath, Bone.SheathTurn);
            s.Box(V(0, 0, 0.08f + length * 0.5f), V(0.02f, width * 2 + 0.014f, length), ink);
            s.Box(V(0, 0, 0.095f), V(0.026f, width * 2 + 0.022f, 0.035f), fittings);
            s.Box(V(0, 0, 0.07f + length), V(0.025f, width * 1.5f + 0.014f, 0.05f), fittings);
            s.AtFeet();
        }

        // ---------------------------------------------------------------- Kinds

        void DressKing()
        {
            s.Group = 10;
            Tunic(Ink.Violet, Ink.Gold, 0.45f, 0.235f, 1.06f, 9, 0.06f);
            Belt(1.06f, Ink.Leather, Ink.Gold, false);
            s.Bones = Trunk;
            // A gold band down the front with stones, and a chain with a medal.
            Band(0.017f, V(0, 1.07f, 0.112f), V(0, 1.18f, 0.123f), V(0, 1.29f, 0.135f), V(0, 1.4f, 0.12f));
            s.Bones = Skirt;
            Band(0.017f, V(0, 0.46f, 0.247f), V(0, 0.72f, 0.213f), V(0, 1.05f, 0.133f));
            s.On(Bone.Chest);
            if (s.Fine)
                for (int i = 0; i <= 14; i++)
                {
                    float a = Mathf.Lerp(-1, 1, i / 14f), x = a * 0.135f, y = 1.265f + 0.15f * a * a;
                    s.Ball(V(x, y, 0.142f - 0.042f * a * a - Mathf.Max(0, y - 1.33f) * 0.15f), V(0.012f, 0.012f, 0.009f), Ink.Gold, -90, 5, 3, 0.05f);
                }
            s.Loft(8, Ink.Gold, new[] { new Ring(1.2f, 0.004f, 0.004f, 0.01f, 0.142f), new Ring(1.228f, 0.034f, 0.012f, 0.01f, 0.142f), new Ring(1.256f, 0.006f, 0.004f, 0.01f, 0.142f) });
            s.Box(V(0, 1.228f, 0.156f), V(0.02f, 0.02f, 0.008f), Ink.Ruby, Quaternion.Euler(0, 0, 45), 0.2f);
            CloakOn(Ink.Crimson, Ink.Fur, 0.13f, 0.33f, 82, Ink.DeepRed, 0.07f);
            // Ermine collar.
            s.Bones = Mantle;
            s.Loft(16, Ink.Fur, new[] { new Ring(1.325f, 0.305f, 0.172f, 0.188f, 0, -0.14f, 0.045f), new Ring(1.375f, 0.31f, 0.178f, 0.195f, 0, 0, 0.035f), new Ring(1.43f, 0.29f, 0.165f, 0.175f, 0, 0.08f, 0.025f), new Ring(1.485f, 0.215f, 0.136f, 0.145f, 0, 0.08f, 0.02f), new Ring(1.51f, 0.105f, 0.1f, 0.112f, 0, -0.05f) }, true, 8);
            if (s.Fine)
                for (int i = 0; i < 14; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2 / 14, low = i % 2 == 0 ? 0 : 1, wide = Mathf.Lerp(0.308f, 0.27f, low), deep = Mathf.Lerp(0.184f, 0.163f, low);
                    s.Box(V(Mathf.Sin(a) * wide, Mathf.Lerp(1.388f, 1.446f, low), Mathf.Cos(a) * deep), V(0.012f, 0.032f, 0.012f), Ink.Night, Quaternion.Euler(-28, a * Mathf.Rad2Deg, 0));
                }
            Crown();
            Scabbard(0.68f, 0.022f, Ink.DeepRed, Ink.Gold);
            OnWeapon();
            Sword(0.7f, 0.023f, Ink.Steel, Ink.Gold);
            s.Ball(V(0, 0, -0.1f), V(0.012f, 0.012f, 0.012f), Ink.Ruby, -90, 5, 3, 0.2f);
            s.AtFeet();
        }

        /// A plain long coat with a cape over the shoulders, a scarf and a broad hat. The reins run out of both fists.
        void DressCoachman(float stout)
        {
            s.Group = 10;
            Tunic(Ink.Umber, Ink.Boot, 0.36f, 0.225f, stout, 8, 0.07f);
            Belt(stout, Ink.Boot, Ink.Iron, false);
            s.On(Bone.Chest);
            if (s.Fine) for (int i = 0; i < 6; i++) s.Ball(V(i % 2 == 0 ? -0.045f : 0.045f, 1.14f + i / 2 * 0.07f, 0.12f + i / 2 * 0.006f), V(0.01f, 0.01f, 0.007f), Ink.Gold, -90, 5, 3);
            s.Group = 13;
            s.Bones = Mantle;
            s.Loft(18, Ink.Umber, new[] { new Ring(1.2f, 0.305f, 0.18f, 0.195f, 0, -0.06f, 0.05f), new Ring(1.32f, 0.302f, 0.174f, 0.186f, 0, 0, 0.035f), new Ring(1.42f, 0.288f, 0.158f, 0.166f, 0, 0.03f, 0.02f), new Ring(1.485f, 0.215f, 0.13f, 0.138f, 0, 0.05f), new Ring(1.505f, 0.115f, 0.106f, 0.11f, 0, -0.1f) }, true, 8, 2, null, Ink.Boot);
            // The scarf, wound twice, one end over his chest.
            s.Bones = Trunk;
            s.Loft(12, Ink.DeepRed, new[] { new Ring(1.475f, 0.115f, 0.118f, 0.11f, 0.004f, -0.12f, 0.04f), new Ring(1.505f, 0.122f, 0.13f, 0.118f, 0.004f, 0.04f, 0.04f), new Ring(1.53f, 0.1f, 0.108f, 0.1f, 0.006f, -0.1f, 0.03f), new Ring(1.555f, 0.104f, 0.118f, 0.104f, 0.01f, 0.05f, 0.04f), new Ring(1.58f, 0.08f, 0.096f, 0.084f, 0.01f, -0.12f) }, false, 6);
            s.On(Bone.Chest);
            s.Box(V(0.06f, 1.39f, 0.168f), V(0.07f, 0.24f, 0.016f), Ink.DeepRed, Quaternion.Euler(-9, 0, 7), 0, 1.15f);
            s.Group = 14;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            Hair(Ink.Hair);
            // The hat: a brim wide enough for a night of rain, a little bent, and a low round crown.
            s.Loft(16, Ink.DarkRag, new[] { new Ring(0.176f, 0.215f, 0.225f, 0.225f, 0, -0.1f, 0.03f), new Ring(0.184f, 0.217f, 0.228f, 0.228f, 0, 0.1f, 0.03f), new Ring(0.194f, 0.1f, 0.118f, 0.122f, 0, -0.08f), new Ring(0.26f, 0.09f, 0.106f, 0.11f), new Ring(0.302f, 0.07f, 0.084f, 0.088f, 0, 0.05f), new Ring(0.314f, 0.004f, 0.004f, 0.004f) }, true, 5);
            s.Loft(14, Ink.Boot, new[] { new Ring(0.196f, 0.103f, 0.121f, 0.125f), new Ring(0.226f, 0.099f, 0.117f, 0.121f, 0, 0.05f) }, true);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Group = 33 + side;
                s.On(side < 0 ? Bone.HandL : Bone.HandR);
                s.At(side < 0 ? Bone.GripL : Bone.GripR);
                for (int i = -1; i <= 1; i += 2) { s.Rod(V(0, i * 0.014f, -0.07f), V(0, i * 0.014f, 0.12f), 0.006f, 0.006f, Ink.Leather, 4); s.Rod(V(0, i * 0.014f, 0.12f), V(0, i * 0.03f - 0.05f, 0.42f), 0.006f, 0.005f, Ink.Leather, 4); }
                s.Rod(V(0, 0.014f, -0.07f), V(0, -0.16f, -0.12f), 0.006f, 0.005f, Ink.Leather, 4);
            }
            s.AtFeet();
        }

        void Band(float half, params Vector3[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 a = points[i - 1], b = points[i], side = V(half, 0, 0), deep = V(0, 0, -0.012f);
                s.Facet(Vector3.forward, Ink.Gold, 0.05f, a - side, a + side, b + side, b - side);
                s.Facet(Vector3.right, Ink.Gold, -0.1f, a + side, b + side, b + side + deep, a + side + deep);
                s.Facet(Vector3.left, Ink.Gold, -0.1f, a - side, b - side, b - side + deep, a - side + deep);
            }
        }

        /// A comb of stiff feathers over a helmet, from the front to the back.
        void Crest(Ink one, Ink other)
        {
            int parts = s.Fine ? 9 : 5;
            for (int i = 0; i < parts; i++)
            {
                float a = Mathf.Lerp(-42, 118, i / (float)parts) * Mathf.Deg2Rad, b = Mathf.Lerp(-42, 118, (i + 1f) / parts) * Mathf.Deg2Rad;
                Vector3 On(float angle, float r) => V(0, 0.15f + Mathf.Cos(angle) * r * 0.96f, -Mathf.Sin(angle) * r);
                float High(float angle) => 0.168f + 0.03f * Mathf.Cos(angle - 0.4f);
                Vector3 p = On(a, 0.1f), q = On(b, 0.1f), r1 = On(a, High(a)), r2 = On(b, High(b) + 0.006f), wide = V(0.013f, 0, 0), thin = V(0.009f, 0, 0);
                Ink ink = i % 2 == 0 ? one : other;
                s.Facet(Vector3.right, ink, -0.05f, p + wide, q + wide, r2 + thin, r1 + thin);
                s.Facet(Vector3.left, ink, -0.05f, p - wide, q - wide, r2 - thin, r1 - thin);
                s.Facet(r1 + r2 - p - q, ink, 0.1f, r1 - thin, r1 + thin, r2 + thin, r2 - thin);
                if (i == 0) s.Facet(Vector3.forward, ink, 0, p - wide, p + wide, r1 + thin, r1 - thin);
                if (i == parts - 1) s.Facet(V(0, -1, -0.5f), ink, -0.1f, q - wide, q + wide, r2 + thin, r2 - thin);
            }
        }

        void Crown()
        {
            s.Group = 15;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            s.Loft(10, Ink.Crimson, new[] { new Ring(0.2f, 0.09f, 0.104f, 0.114f), new Ring(0.25f, 0.086f, 0.1f, 0.11f), new Ring(0.29f, 0.055f, 0.065f, 0.07f), new Ring(0.302f, 0.005f, 0.005f, 0.005f) });
            s.Loft(16, Ink.Gold, new[] { new Ring(0.183f, 0.096f, 0.113f, 0.122f, 0, -0.1f), new Ring(0.192f, 0.101f, 0.118f, 0.127f, 0, 0.05f), new Ring(0.203f, 0.097f, 0.114f, 0.123f), new Ring(0.238f, 0.101f, 0.118f, 0.127f, 0, 0.08f) }, true);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4, high = i % 2 == 0 ? 0.075f : 0.045f;
                Vector3 foot = V(Mathf.Sin(a) * 0.1f, 0.235f, Mathf.Cos(a) * (Mathf.Cos(a) > 0 ? 0.117f : 0.126f)), way = V(Mathf.Sin(a), 0, Mathf.Cos(a)), across = V(way.z, 0, -way.x) * 0.028f, tip = foot + V(0, high, 0) + way * 0.014f;
                s.Facet(way, Ink.Gold, 0.08f, foot - across, foot + way * 0.006f, tip);
                s.Facet(way, Ink.Gold, 0.02f, foot + across, foot + way * 0.006f, tip);
                s.Facet(-way, Ink.Gold, -0.15f, foot - across, foot + across, tip);
                s.Ball(tip, V(0.011f, 0.011f, 0.011f), i % 2 == 0 ? Ink.Fur : Ink.Gold, -90, 5, 3);
                if (s.Fine) s.Box(foot + way * 0.001f - V(0, 0.016f, 0), V(0.02f, 0.02f, 0.012f), i % 2 == 0 ? Ink.Ruby : Ink.Sapphire, Quaternion.Euler(0, i * 45, 45), 0.15f);
            }
            s.AtFeet();
        }

        void DressShield(Ink tunic)
        {
            s.Group = 10;
            s.Bones = Trunk;
            // Breastplate with a keel, layered plates over the hips, tabard below.
            s.Loft(14, Ink.Steel, new[] { new Ring(1.07f, 0.152f, 0.124f, 0.112f, 0, -0.08f), new Ring(1.13f, 0.152f, 0.132f, 0.112f), new Ring(1.24f, 0.172f, 0.156f, 0.128f, 0, 0.04f), new Ring(1.32f, 0.184f, 0.15f, 0.135f, 0, 0.06f), new Ring(1.39f, 0.176f, 0.122f, 0.13f), new Ring(1.43f, 0.12f, 0.096f, 0.11f, 0, -0.05f) }, false, 0, 2.2f, p => new Vector4(0, 0, p.z > 0 ? 0.014f * Part(0.04f, 0, Mathf.Abs(p.x)) : 0, -0.14f * Part(0.13f, 0.18f, Mathf.Abs(p.x))));
            s.Box(V(0, 1.265f, 0.168f), V(0.062f, 0.062f, 0.012f), Ink.Gold, Quaternion.Euler(4, 0, 45));
            Tunic(tunic, Ink.Pale, 0.56f, 0.222f, 1.06f, 8, 0.07f);
            s.Bones = Skirt;
            for (int i = 0; i < (s.Fine ? 3 : 1); i++)
                s.Loft(14, Ink.Steel, new[] { new Ring(0.955f - i * 0.05f, 0.196f + i * 0.015f, 0.176f + i * 0.015f, 0.178f + i * 0.015f, 0, -0.1f), new Ring(1.03f - i * 0.05f, 0.173f + i * 0.015f, 0.148f + i * 0.015f, 0.15f + i * 0.015f, 0, 0.06f) }, true);
            Belt(1.06f, Ink.Leather, Ink.Gold, true, 0.02f);
            Pauldrons(Ink.Steel, Ink.Gold, 0.098f, 3);
            s.Group = 13;
            MailHood();
            if (man % 2 == 0)
            {
                // Open-faced helmet with cheek plates and a crest of feathers.
                Bowl(Ink.Steel, 0.15f, 0.012f, false);
                s.Loft(14, Ink.Steel, new[] { new Ring(-0.012f, 0.094f, 0.116f, 0.114f, 0, -0.1f, 0, 33), new Ring(0.05f, 0.095f, 0.12f, 0.12f, 0, 0, 0, 27), new Ring(0.115f, 0.094f, 0.118f, 0.12f, 0, 0, 0, 42), new Ring(0.152f, 0.092f, 0.114f, 0.119f, 0, 0.04f, 0, 40) }, true);
                s.Loft(14, Ink.Gold, new[] { new Ring(0.145f, 0.094f, 0.117f, 0.121f), new Ring(0.165f, 0.094f, 0.116f, 0.121f, 0, 0.05f) });
                s.Box(V(0, 0.122f, 0.13f), V(0.016f, 0.07f, 0.012f), Ink.Gold);
                Crest(Ink.Pale, Ink.Blue);
            }
            else
            {
                // Pointed helmet with a nose guard.
                Bowl(Ink.Steel, 0.145f, 0.075f, true);
                s.Loft(14, Ink.Iron, new[] { new Ring(0.14f, 0.094f, 0.117f, 0.122f), new Ring(0.17f, 0.094f, 0.115f, 0.121f, 0, 0.06f) });
                s.Box(V(0, 0.115f, 0.127f), V(0.02f, 0.09f, 0.011f), Ink.Iron, null, 0.05f, 1);
            }
            s.AtFeet();
            OnWeapon();
            Sword(0.76f, 0.026f, Ink.Pale, Ink.Gold);
            // The big shield.
            s.Group = 32;
            s.On(Bone.Extra);
            s.At(Bone.GripL);
            var outline = new[] { new Vector2(-0.14f, 0.485f), new Vector2(0, 0.5f), new Vector2(0.14f, 0.485f), new Vector2(0.245f, 0.43f), new Vector2(0.29f, 0.3f), new Vector2(0.29f, 0.1f), new Vector2(0.245f, -0.12f), new Vector2(0.17f, -0.32f), new Vector2(0.08f, -0.47f), new Vector2(0, -0.55f),
                new Vector2(-0.08f, -0.47f), new Vector2(-0.17f, -0.32f), new Vector2(-0.245f, -0.12f), new Vector2(-0.29f, 0.1f), new Vector2(-0.29f, 0.3f), new Vector2(-0.245f, 0.43f) };
            var bulge = new Vector2(0.95f, 0.06f);
            s.Board(outline, bulge, Ink.Steel, tunic, 0.91f);
            s.Stripe(new Vector2(0, -0.47f), new Vector2(0, 0.445f), 0.06f, bulge, Ink.Pale, 4);
            s.Stripe(new Vector2(-0.258f, 0.14f), new Vector2(0.258f, 0.14f), 0.06f, bulge, Ink.Pale, 6);
            s.Ball(V(0, 0.14f, 0.005f), V(0.062f, 0.062f, 0.045f), Ink.Gold, 0, 10, 3, 0, Quaternion.Euler(90, 0, 0));
            s.AtFeet();
        }

        void DressOuter(Ink tunic, float stout)
        {
            s.Group = 10;
            s.Bones = Trunk;
            // A padded coat with a leather jerkin over it.
            s.Loft(14, Ink.Leather, new[] { new Ring(1.06f, 0.15f * stout, 0.12f, 0.112f, 0, -0.06f), new Ring(1.18f, 0.158f * stout, 0.128f, 0.114f), new Ring(1.3f, 0.182f * stout, 0.14f, 0.13f, 0, 0.05f), new Ring(1.38f, 0.186f, 0.126f, 0.13f), new Ring(1.42f, 0.15f, 0.108f, 0.12f) }, false, 0, 2.3f, p => new Vector4(0, 0, 0, -0.18f * Part(0.13f, 0.18f, Mathf.Abs(p.x))));
            if (s.Fine)
                for (int i = 0; i < 8; i++)
                    s.Ball(V(i % 2 == 0 ? -0.055f : 0.055f, 1.13f + i / 2 * 0.068f, 0.121f + (i / 2 > 0 ? 0.012f : 0)), V(0.009f, 0.009f, 0.009f), Ink.Steel, -90, 5, 3);
            Tunic(tunic, Ink.Pale, 0.6f, 0.215f, stout, 9, 0.08f);
            Belt(stout);
            CloakOn(Ink.DeepBlue, Ink.Mail, 0.5f, 0.27f, 100, Ink.Night, 0.08f);
            s.On(Bone.Chest);
            s.Ball(V(-0.1f, 1.425f, 0.115f), V(0.022f, 0.022f, 0.014f), Ink.Gold, -90, 6, 4);
            s.Ball(V(0.1f, 1.425f, 0.115f), V(0.022f, 0.022f, 0.014f), Ink.Gold, -90, 6, 4);
            Pauldrons(Ink.Iron, Ink.Leather, 0.088f, 2);
            s.Group = 13;
            MailHood();
            // The kettle helmet with its broad brim, each a little different.
            float brim = 0.175f + man % 3 * 0.01f;
            Bowl(man % 2 == 0 ? Ink.Steel : Ink.Iron, 0.15f, man % 2 * 0.02f, man % 2 == 1);
            s.Loft(16, man % 2 == 0 ? Ink.Steel : Ink.Iron, new[] { new Ring(0.118f, brim, brim + 0.018f, brim + 0.02f, 0, -0.05f), new Ring(0.124f, brim, brim + 0.018f, brim + 0.02f, 0, 0.12f), new Ring(0.152f, 0.115f, 0.137f, 0.143f), new Ring(0.166f, 0.091f, 0.113f, 0.119f, 0, -0.12f) }, true);
            if (s.Fine) for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.086f, 0.13f, 0.03f), V(side * 0.03f, -0.014f, 0.085f), 0.006f, 0.006f, Ink.Leather, 4);
            s.AtFeet();
            // Spear: the grip is 0.95 m above its butt.
            OnWeapon();
            s.Rod(V(0, 0, -0.95f), V(0, 0, 1.12f), 0.016f, 0.0145f, Ink.Wood, 6);
            s.Rod(V(0, 0, -0.96f), V(0, 0, -0.86f), 0.011f, 0.019f, Ink.Iron, 6);
            s.Rod(V(0, 0, 1.06f), V(0, 0, 1.2f), 0.021f, 0.013f, Ink.Iron, 6);
            s.Blade(1.18f, 1.27f, 1.47f, 0.042f, 0.009f, Ink.Pale, 1);
            s.Facet(V(1, 0, -0.3f), Ink.Pale, -0.1f, V(0.009f, 0, 1.18f), V(0, 0.042f, 1.18f), V(0, 0, 1.13f)); s.Facet(V(-1, 0, -0.3f), Ink.Pale, -0.1f, V(-0.009f, 0, 1.18f), V(0, 0.042f, 1.18f), V(0, 0, 1.13f));
            s.Facet(V(1, 0, -0.3f), Ink.Pale, -0.1f, V(0.009f, 0, 1.18f), V(0, -0.042f, 1.18f), V(0, 0, 1.13f)); s.Facet(V(-1, 0, -0.3f), Ink.Pale, -0.1f, V(-0.009f, 0, 1.18f), V(0, -0.042f, 1.18f), V(0, 0, 1.13f));
            // The round shield.
            s.Group = 32;
            s.On(Bone.Extra);
            s.At(Bone.GripL);
            var outline = new Vector2[s.Fine ? 18 : 10];
            for (int i = 0; i < outline.Length; i++) { float a = i * Mathf.PI * 2 / outline.Length; outline[i] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.3f; }
            var bulge = new Vector2(0.55f, 0.55f);
            s.Board(outline, bulge, Ink.Iron, tunic, 0.9f);
            if (man % 2 == 0) for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Mathf.PI / 2; s.Stripe(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.06f, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.265f, 0.05f, bulge, Ink.Pale, 2); }
            else { s.Stripe(new Vector2(0, -0.265f), new Vector2(0, 0.265f), 0.09f, bulge, Ink.Pale, 4); }
            s.Ball(V(0, 0, 0), V(0.075f, 0.075f, 0.06f), Ink.Steel, 0, 10, 3, 0, Quaternion.Euler(90, 0, 0));
            s.AtFeet();
        }

        void DressTorch(Ink tunic, float stout)
        {
            s.Group = 10;
            Tunic(tunic, Ink.Leather, 0.62f, 0.21f, stout, 8, 0.08f);
            Belt(stout);
            s.Bones = Trunk;
            // A leather apron coat, laced in front, and spare torches on the back.
            s.Loft(14, Ink.Hide, new[] { new Ring(1.06f, 0.15f * stout, 0.12f, 0.112f, 0, -0.06f), new Ring(1.2f, 0.16f * stout, 0.13f, 0.116f), new Ring(1.31f, 0.183f * stout, 0.139f, 0.13f, 0, 0.05f), new Ring(1.4f, 0.18f, 0.118f, 0.128f) }, false, 0, 2.3f, p => new Vector4(0, 0, 0, -0.18f * Part(0.13f, 0.18f, Mathf.Abs(p.x))));
            if (s.Fine) for (int i = 0; i < 5; i++) s.Box(V(0, 1.12f + i * 0.045f, 0.13f + Mathf.Sin(i * 0.7f) * 0.01f), V(0.055f, 0.007f, 0.012f), Ink.Rope, Quaternion.Euler(0, 0, i % 2 * 40 - 20));
            Hood(man % 2 == 0 ? Ink.DeepRed : Ink.Umber, 0.004f, false);
            s.Group = 16;
            s.On(Bone.Chest);
            for (int i = 0; i < 2; i++)
            {
                Vector3 low = V(0.1f + i * 0.05f, 1.02f, -0.17f), high = V(-0.12f + i * 0.05f, 1.53f, -0.215f);
                s.Rod(low, high, 0.013f, 0.015f, Ink.Wood, 5);
                s.Rod(Vector3.Lerp(low, high, 0.78f), high + (high - low) * 0.03f, 0.025f, 0.03f, Ink.Sack, 6);
            }
            // The burning torch in his left hand.
            s.Group = 33;
            s.On(Bone.HandL);
            s.At(Bone.GripL);
            s.Rod(V(0, 0, -0.16f), V(0, 0, 0.36f), 0.0135f, 0.019f, Ink.Wood, 6);
            s.At(Bone.GripL, Quaternion.Euler(90, 0, 0));
            s.Loft(8, Ink.Iron, new[] { new Ring(0.32f, 0.02f), new Ring(0.36f, 0.038f), new Ring(0.44f, 0.05f) }, true);
            s.Loft(8, Ink.Night, new[] { new Ring(0.34f, 0.03f), new Ring(0.42f, 0.042f), new Ring(0.46f, 0.02f), new Ring(0.47f, 0.004f) });
            if (s.Fine) for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; s.Rod(V(Mathf.Sin(a) * 0.049f, 0.42f, Mathf.Cos(a) * 0.049f), V(Mathf.Sin(a) * 0.056f, 0.5f, Mathf.Cos(a) * 0.056f), 0.006f, 0.004f, Ink.Iron, 4); }
            Scabbard(0.44f, 0.024f, Ink.Boot, Ink.Iron);
            OnWeapon();
            Sword(0.46f, 0.026f, Ink.Pale, Ink.Iron);
            s.AtFeet();
        }

        void DressScout(Ink tunic, float stout)
        {
            s.Group = 10;
            Tunic(tunic, Ink.Umber, 0.68f, 0.195f, stout, 8, 0.08f);
            Belt(stout, Ink.Leather, Ink.Iron);
            CloakOn(Ink.DeepMoss, Ink.DeepMoss, 0.44f, 0.25f, 92, Ink.Umber, 0.09f);
            Hood(Ink.DeepMoss, 0.012f, true);
            s.Group = 12;
            // A scarf over his mouth.
            if (man % 2 == 0)
            {
                s.On(Bone.Head);
                s.At(V(0, 1.56f, 0.012f));
                s.Loft(12, Ink.Umber, new[] { new Ring(-0.035f, 0.07f, 0.1f, 0.06f, 0, -0.1f), new Ring(0.01f, 0.078f, 0.108f, 0.08f, 0, 0.03f, 0.03f), new Ring(0.05f, 0.078f, 0.111f, 0.09f, 0, 0.06f, 0.02f), new Ring(0.074f, 0.077f, 0.108f, 0.09f, 0, -0.05f) }, false, 5);
                s.AtFeet();
            }
            // Quiver, arrows and bow across the back.
            s.Group = 16;
            s.Bones = _ => (Bone.Chest, Bone.Chest, 0);
            Vector3 low = V(-0.05f, 1.0f, -0.235f), high = V(0.17f, 1.42f, -0.215f), along = (high - low).normalized;
            s.Rod(low, high, 0.037f, 0.047f, Ink.Leather, 8);
            s.Rod(high - along * 0.04f, high + along * 0.004f, 0.05f, 0.05f, Ink.Hide, 8);
            for (int i = 0; i < (s.Fine ? 5 : 2); i++)
            {
                float a = i * 2.4f;
                Vector3 foot = high + V(Mathf.Sin(a) * 0.022f, 0, Mathf.Cos(a) * 0.022f), tip = foot + along * (0.13f + i % 3 * 0.015f);
                s.Rod(foot, tip, 0.004f, 0.004f, Ink.Wood, 3);
                var way = Quaternion.LookRotation(V(Mathf.Cos(a), 0, Mathf.Sin(a)), along);
                s.Box(tip - along * 0.03f, V(0.026f, 0.055f, 0.003f), i % 2 == 0 ? Ink.Pale : Ink.Crimson, way);
                if (s.Fine) s.Box(tip - along * 0.03f, V(0.003f, 0.055f, 0.026f), i % 2 == 0 ? Ink.Pale : Ink.Crimson, way);
            }
            int parts = s.Fine ? 8 : 4;
            Vector3 Bow(float t) // from one end to the other, across the other way
            {
                float k = t * 2 - 1, belly = 0.13f * (1 - k * k) + (Mathf.Abs(k) > 0.8f ? (Mathf.Abs(k) - 0.8f) * 0.18f : 0);
                var way = V(-0.42f, 0.9f, 0).normalized;
                return V(0.02f, 1.22f, -0.285f) + way * (k * 0.62f) + V(-way.y, way.x, 0) * (belly - 0.06f);
            }
            for (int i = 0; i < parts; i++)
            {
                float a = i / (float)parts, b = (i + 1f) / parts;
                float Thick(float t) => Mathf.Lerp(0.008f, 0.016f, 1 - Mathf.Abs(t * 2 - 1));
                s.Rod(Bow(a), Bow(b), Thick(a), Thick(b), i == parts / 2 || i == parts / 2 - 1 ? Ink.Leather : Ink.Wood, 5);
            }
            s.Rod(Bow(0), Bow(1), 0.003f, 0.003f, Ink.Fur, 3);
            // A small lantern that hangs from a short stick.
            s.Group = 33;
            s.On(Bone.HandL);
            s.At(Bone.GripL);
            s.Rod(V(0, 0, -0.12f), V(0, 0, Bone.LanternArm + 0.015f), 0.013f, 0.01f, Ink.Wood, 6);
            s.On(Bone.Extra);
            Rest(role, duty, Bone.Extra, out var hook, out _);
            s.At(hook);
            s.Rod(V(0, 0.004f, 0), V(0, -0.055f, 0), 0.004f, 0.004f, Ink.Iron, 4);
            s.Loft(6, Ink.Iron, new[] { new Ring(-0.092f, 0.058f, 0.058f, 0.058f, 0, -0.1f), new Ring(-0.083f, 0.052f), new Ring(-0.055f, 0.012f), new Ring(-0.048f, 0.003f) });
            s.Loft(6, Ink.Iron, new[] { new Ring(-0.222f, 0.044f), new Ring(-0.215f, 0.052f), new Ring(-0.198f, 0.05f), new Ring(-0.195f, 0.004f) });
            for (int i = 0; i < (s.Fine ? 6 : 3); i++) { float a = i * Mathf.PI / (s.Fine ? 3 : 1.5f); s.Rod(V(Mathf.Sin(a) * 0.046f, -0.2f, Mathf.Cos(a) * 0.046f), V(Mathf.Sin(a) * 0.046f, -0.085f, Mathf.Cos(a) * 0.046f), 0.005f, 0.005f, Ink.Iron, 4); }
            Scabbard(0.3f, 0.018f, Ink.Hide, Ink.Iron);
            OnWeapon();
            Sword(0.32f, 0.02f, Ink.Pale, Ink.Iron);
            s.AtFeet();
        }

        void DressBanner(Ink tunic, float stout)
        {
            s.Group = 10;
            Tunic(tunic, Ink.Gold, 0.58f, 0.215f, stout, 9, 0.07f);
            Belt(stout);
            // Half red, half blue: he wears the king's colours on a sash and shoulders.
            s.Bones = Trunk;
            s.At(V(0, 1.23f, 0), Quaternion.Euler(0, 0, 40));
            s.Loft(14, Ink.Crimson, new[] { new Ring(-0.035f, 0.206f, 0.163f, 0.15f, 0, -0.05f), new Ring(0.035f, 0.206f, 0.165f, 0.152f, 0, 0.05f) }, true);
            s.AtFeet();
            Pauldrons(Ink.Steel, Ink.Gold, 0.085f, 2);
            CloakOn(Ink.Crimson, Ink.Gold, 0.72f, 0.25f, 100, Ink.DeepRed, 0.08f);
            s.Group = 13;
            MailHood();
            // Round helmet with a red feather.
            Bowl(Ink.Steel, 0.14f, 0.01f, false);
            s.Loft(14, Ink.Gold, new[] { new Ring(0.138f, 0.094f, 0.117f, 0.123f), new Ring(0.158f, 0.094f, 0.116f, 0.122f, 0, 0.06f) });
            var plume = new[] { V(0.07f, 0.19f, 0), V(0.066f, 0.27f, -0.02f), V(0.062f, 0.335f, -0.065f), V(0.058f, 0.36f, -0.13f), V(0.054f, 0.335f, -0.195f), V(0.05f, 0.28f, -0.235f) };
            var thick = new[] { 0.009f, 0.022f, 0.031f, 0.031f, 0.022f, 0.003f };
            for (int i = 0; i < 5; i++) s.Rod(plume[i], plume[i + 1], thick[i], thick[i + 1], Ink.Crimson, 6, 0.1f - i % 2 * 0.06f);
            s.AtFeet();
            // Pole in the left hand, crossbar and cloth.
            s.Group = 33;
            s.On(Bone.HandL);
            s.At(Bone.GripL);
            const float top = Bone.PoleHead;
            s.Rod(V(0, 0, -1.08f), V(0, 0, top + 0.05f), 0.0175f, 0.015f, Ink.Wood, 7);
            s.Rod(V(0, 0, -1.09f), V(0, 0, -1), 0.012f, 0.021f, Ink.Iron, 6);
            s.Ball(V(0, 0, top + 0.07f), V(0.034f, 0.034f, 0.034f), Ink.Gold, -90, 8, 5);
            s.Blade(top + 0.09f, top + 0.14f, top + 0.24f, 0.034f, 0.01f, Ink.Gold, 1);
            s.On(Bone.Extra);
            Rest(role, duty, Bone.Extra, out var bar, out _);
            s.At(bar);
            const float wide = 0.62f, length = 1.02f, outside = 0.035f;
            s.Rod(V(-wide * 0.5f - 0.04f, 0, outside), V(wide * 0.5f + 0.04f, 0, outside), 0.012f, 0.012f, Ink.Wood, 6);
            for (int side = -1; side <= 1; side += 2) s.Ball(V(side * (wide * 0.5f + 0.05f), 0, outside), V(0.022f, 0.022f, 0.022f), Ink.Gold, -90, 6, 4);
            s.Bones = p => (Bone.Extra, Bone.Extra2, Part(bar.y - 0.15f, bar.y - 0.75f, p.y));
            Vector2 Bend(float u, float v) => new Vector2(v * v * 0.2f * (Mathf.Abs(u - 0.5f) * 2 - 1), Mathf.Sin(u * 9.4f + 0.6f) * 0.02f * (0.3f + v));
            float Fold(float u) => Mathf.Cos(u * 9.4f + 0.6f) * 0.12f;
            float hang = length;
            s.Cloth(V(0, 0, outside), wide, hang, 12, 8, Bend, (u, v) => (Ink.Crimson, Fold(u) + 0.04f - v * 0.1f));
            // Gold borders, and a crown on both sides, laid just above the cloth.
            for (int side = -1; side <= 1; side += 2)
            {
                float lift = side * 0.012f;
                Vector2 Over(float u, float v) { var b = Bend(u, v); return new Vector2(b.x, b.y + lift); }
                foreach (float edge in new[] { 0.045f, 0.955f }) s.Cloth(V((edge - 0.5f) * wide, 0, outside), 0.045f, hang, 1, 8, (u, v) => Over(edge, v), (u, v) => (Ink.Gold, Fold(edge) - v * 0.1f));
                Vector3 On(float x, float y) { float u = x / wide + 0.5f, v = -y / hang; return V(x, y, outside + Bend(u, v).y + side * 0.013f); }
                Vector3 face = V(0, 0, side);
                s.Facet(face, Ink.Gold, 0, On(-0.13f, -0.46f), On(0, -0.46f), On(0, -0.39f), On(-0.13f, -0.39f));
                s.Facet(face, Ink.Gold, 0, On(0, -0.46f), On(0.13f, -0.46f), On(0.13f, -0.39f), On(0, -0.39f));
                for (int i = -1; i <= 1; i++) s.Facet(face, Ink.Gold, 0.05f, On(i * 0.092f - 0.04f, -0.39f), On(i * 0.092f + 0.04f, -0.39f), On(i * 0.11f, i == 0 ? -0.22f : -0.26f));
                s.Facet(face, Ink.Gold, 0.05f, On(-0.13f, -0.53f), On(0, -0.53f), On(0, -0.495f), On(-0.13f, -0.495f));
                s.Facet(face, Ink.Gold, 0.05f, On(0, -0.53f), On(0.13f, -0.53f), On(0.13f, -0.495f), On(0, -0.495f));
            }
            Scabbard(0.58f, 0.022f, Ink.Boot, Ink.Gold);
            OnWeapon();
            Sword(0.6f, 0.023f, Ink.Pale, Ink.Gold);
            s.AtFeet();
        }

        /// The hair of those without a helmet that covers it. Drawn from the chin.
        void Hair(Ink hair, float low = 0.03f)
        {
            s.Loft(12, hair, new[] { new Ring(low, 0.08f, 0.05f, 0.1f, -0.01f, -0.05f, 0.05f, 76), new Ring(0.11f, 0.08f, 0.08f, 0.112f, 0, 0.02f, 0.03f, 58), new Ring(0.185f, 0.079f, 0.097f, 0.108f, 0, 0.03f, 0, 36), new Ring(0.235f, 0.05f, 0.058f, 0.066f), new Ring(0.25f, 0.004f, 0.004f, 0.004f) }, true, 7);
        }

        void Quiver(Vector3 low, Vector3 high, int arrows)
        {
            Vector3 along = (high - low).normalized;
            s.Rod(low, high, 0.04f, 0.052f, Ink.Leather, 8);
            s.Rod(high - along * 0.04f, high + along * 0.004f, 0.056f, 0.056f, Ink.Gold, 8);
            for (int i = 0; i < (s.Fine ? arrows : 3); i++)
            {
                float a = i * 2.4f;
                Vector3 foot = high + V(Mathf.Sin(a) * 0.026f, 0, Mathf.Cos(a) * 0.026f), tip = foot + along * (0.13f + i % 3 * 0.018f);
                s.Rod(foot, tip, 0.004f, 0.004f, Ink.Wood, 3);
                s.Box(tip - along * 0.03f, V(0.028f, 0.055f, 0.003f), i % 2 == 0 ? Ink.Pale : Ink.Crimson, Quaternion.LookRotation(V(Mathf.Cos(a), 0, Mathf.Sin(a)), along));
            }
        }

        /// A tall war bow around the left fist: its limbs along z, the string towards the arm.
        void DressArcher(Ink tunic, float stout)
        {
            s.Group = 10;
            Tunic(tunic, Ink.Leather, 0.62f, 0.205f, stout, 8, 0.08f);
            Belt(stout);
            s.Bones = Trunk;
            // A padded jerkin with a strap across, bracers, and a short cloak with a hood thrown back.
            s.Loft(14, Ink.Leather, new[] { new Ring(1.06f, 0.15f * stout, 0.12f, 0.112f, 0, -0.06f), new Ring(1.2f, 0.158f * stout, 0.129f, 0.115f), new Ring(1.32f, 0.182f * stout, 0.139f, 0.13f, 0, 0.05f), new Ring(1.41f, 0.17f, 0.112f, 0.124f) }, false, 0, 2.3f);
            s.At(V(0, 1.23f, 0), Quaternion.Euler(0, 0, -40));
            s.Loft(14, Ink.Hide, new[] { new Ring(-0.02f, 0.2f, 0.158f, 0.145f, 0, -0.05f), new Ring(0.02f, 0.2f, 0.16f, 0.147f, 0, 0.05f) }, true);
            s.AtFeet();
            CloakOn(man % 2 == 0 ? Ink.DeepMoss : Ink.Moss, Ink.Umber, 0.66f, 0.24f, 104, Ink.Umber, 0.08f);
            s.Loft(14, man % 2 == 0 ? Ink.DeepMoss : Ink.Moss, new[] { new Ring(1.44f, 0.17f, 0.1f, 0.2f, -0.02f, 0, 0.05f), new Ring(1.5f, 0.15f, 0.08f, 0.2f, -0.03f, 0.05f, 0.05f), new Ring(1.55f, 0.1f, 0.06f, 0.14f, -0.05f, -0.1f, 0.04f) }, true, 7);
            s.Group = 13;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            Hair(man % 2 == 0 ? Ink.Hair : Ink.Blond);
            // A pointed felt hat with a long feather.
            Ink felt = man % 2 == 0 ? Ink.DeepRed : Ink.DeepMoss;
            s.Loft(12, felt, new[] { new Ring(0.172f, 0.112f, 0.175f, 0.132f, 0, -0.1f), new Ring(0.18f, 0.114f, 0.18f, 0.134f, 0, 0.06f), new Ring(0.2f, 0.09f, 0.11f, 0.112f), new Ring(0.25f, 0.07f, 0.084f, 0.088f), new Ring(0.29f, 0.03f, 0.04f, 0.05f), new Ring(0.3f, 0.003f, 0.003f, 0.003f) });
            s.Rod(V(0.088f, 0.2f, 0.02f), V(0.11f, 0.3f, -0.07f), 0.012f, 0.02f, Ink.Pale, 5); s.Rod(V(0.11f, 0.3f, -0.07f), V(0.1f, 0.33f, -0.2f), 0.02f, 0.002f, Ink.Pale, 5, 0.06f);
            s.AtFeet();
            s.Group = 16;
            s.On(Bone.Chest);
            Quiver(V(-0.08f, 1.02f, -0.225f), V(0.16f, 1.44f, -0.205f), 9);
            s.Group = 33;
            s.On(Bone.HandL);
            s.At(Bone.GripL);
            int parts = s.Fine ? 12 : 6;
            Vector3 Bow(float t) { float k = t * 2 - 1; return V(0, 0.2f * k * k - (Mathf.Abs(k) > 0.86f ? (Mathf.Abs(k) - 0.86f) * 0.55f : 0), k * 0.74f); }
            for (int i = 0; i < parts; i++) { float a = i / (float)parts, b = (i + 1f) / parts; s.Rod(Bow(a), Bow(b), Mathf.Lerp(0.018f, 0.008f, Mathf.Abs(a * 2 - 1)), Mathf.Lerp(0.018f, 0.008f, Mathf.Abs(b * 2 - 1)), Mathf.Abs(a + b - 1) < 0.18f ? Ink.Leather : Ink.Wood, 6); }
            s.Rod(Bow(0.02f), Bow(0.98f), 0.0035f, 0.0035f, Ink.Fur, 3);
            s.AtFeet();
            Scabbard(0.36f, 0.02f, Ink.Hide, Ink.Iron);
            OnWeapon();
            Sword(0.38f, 0.022f, Ink.Pale, Ink.Iron);
            s.AtFeet();
        }

        void DressGunner(Ink tunic, float stout)
        {
            s.Group = 10;
            // A long buttoned coat, crossed belts with powder flasks, and a broad hat.
            Tunic(tunic, Ink.Gold, 0.5f, 0.225f, stout, 9, 0.07f);
            Belt(stout);
            s.Bones = Trunk;
            foreach (int way in new[] { -1, 1 })
            {
                s.At(V(0, 1.23f, 0), Quaternion.Euler(0, 0, way * 40));
                s.Loft(14, Ink.Leather, new[] { new Ring(-0.022f, 0.203f, 0.153f, 0.146f, 0, -0.05f), new Ring(0.022f, 0.203f, 0.155f, 0.148f, 0, 0.05f) }, true);
            }
            s.AtFeet();
            s.On(Bone.Chest);
            for (int i = 0; i < (s.Fine ? 5 : 3); i++) { float k = i / 4f; var at = V(Mathf.Lerp(-0.115f, 0.1f, k), Mathf.Lerp(1.36f, 1.13f, k), 0.152f + 0.012f * Mathf.Sin(k * Mathf.PI)); s.Rod(at + V(0, 0.02f, 0), at - V(0, 0.045f, -0.004f), 0.012f, 0.015f, i % 2 == 0 ? Ink.Wood : Ink.Hide, 6); }
            s.On(Bone.Hips);
            s.Rod(V(0.19f, 1.03f, 0.03f), V(0.21f, 0.86f, 0.09f), 0.045f, 0.012f, Ink.Bone, 8); // the powder horn
            Pauldrons(Ink.Iron, Ink.Leather, 0.08f, 1);
            s.Group = 13;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f), Quaternion.Euler(-4, 0, man % 2 == 0 ? 5 : -5));
            Hair(man % 2 == 0 ? Ink.Black : Ink.Red);
            float wide = 0.2f + man % 2 * 0.02f;
            s.Loft(16, Ink.Boot, new[] { new Ring(0.17f, wide, wide + 0.02f, wide + 0.02f, 0, -0.05f, 0.05f), new Ring(0.178f, wide, wide + 0.02f, wide + 0.02f, 0, 0.1f, 0.05f), new Ring(0.176f, 0.1f, 0.125f, 0.13f, 0, -0.1f), new Ring(0.27f, 0.082f, 0.1f, 0.105f), new Ring(0.3f, 0.05f, 0.06f, 0.065f, 0, 0.05f), new Ring(0.305f, 0.003f, 0.003f, 0.003f) }, true, 4);
            s.Loft(14, Ink.Gold, new[] { new Ring(0.184f, 0.1f, 0.123f, 0.128f), new Ring(0.208f, 0.096f, 0.117f, 0.123f, 0, 0.05f) }, true);
            var plume = new[] { V(-0.09f, 0.2f, -0.03f), V(-0.115f, 0.28f, -0.09f), V(-0.12f, 0.31f, -0.19f), V(-0.11f, 0.27f, -0.28f) };
            for (int i = 0; i < 3; i++) s.Rod(plume[i], plume[i + 1], 0.016f + i % 2 * 0.012f, i == 2 ? 0.003f : 0.028f, Ink.Crimson, 6, i * 0.04f);
            s.AtFeet();
            OnWeapon();
            Musket(s, 1.02f);
            s.AtFeet();
        }

        /// A long gun around the grip point behind the lock, pointing along z, its upper side along y.
        public static void Musket(Shape s, float barrel)
        {
            // Butt, neck and fore-end of dark wood.
            s.Box(V(0, -0.075f, -0.31f), V(0.046f, 0.135f, 0.2f), Ink.Umber, Quaternion.Euler(-9, 0, 0));
            s.Box(V(0, -0.078f, -0.415f), V(0.05f, 0.145f, 0.018f), Ink.Iron, Quaternion.Euler(-9, 0, 0));
            s.Rod(V(0, -0.05f, -0.23f), V(0, -0.004f, 0.02f), 0.04f, 0.026f, Ink.Umber, 7);
            s.Box(V(0, 0.01f, 0.12f), V(0.05f, 0.056f, 0.24f), Ink.Umber);
            s.Rod(V(0, 0.008f, 0.22f), V(0, 0.018f, barrel * 0.86f), 0.024f, 0.018f, Ink.Umber, 7);
            s.Rod(V(0, 0.045f, 0.03f), V(0, 0.045f, barrel), 0.021f, 0.0155f, Ink.Iron, 8);
            s.Rod(V(0, 0.045f, barrel - 0.03f), V(0, 0.045f, barrel + 0.004f), 0.021f, 0.022f, Ink.Gold, 8);
            foreach (float z in new[] { 0.34f, 0.62f }) s.Rod(V(0, 0.032f, z), V(0, 0.032f, z + 0.025f), 0.034f, 0.033f, Ink.Gold, 8);
            s.Rod(V(0, -0.008f, 0.3f), V(0, 0.0f, barrel * 0.95f), 0.005f, 0.005f, Ink.Wood, 4); // the ramrod
            // Lock, cock and trigger guard.
            s.Box(V(0.028f, 0.02f, 0.08f), V(0.01f, 0.036f, 0.13f), Ink.Steel);
            s.Rod(V(0.034f, 0.03f, 0.05f), V(0.034f, 0.085f, 0.03f), 0.01f, 0.007f, Ink.Steel, 5); s.Box(V(0.034f, 0.088f, 0.045f), V(0.014f, 0.016f, 0.03f), Ink.Iron);
            s.Rod(V(0, -0.02f, 0.02f), V(0, -0.052f, 0.06f), 0.006f, 0.006f, Ink.Gold, 4); s.Rod(V(0, -0.052f, 0.06f), V(0, -0.016f, 0.13f), 0.006f, 0.006f, Ink.Gold, 4);
        }

        void DressAxeman(float stout)
        {
            s.Group = 10;
            Tunic(Ink.Umber, Ink.Leather, 0.6f, 0.23f, stout, 8, 0.09f);
            Belt(stout, Ink.Leather, Ink.Iron, true, 0.012f);
            s.Bones = Trunk;
            // A scarred iron plate on straps over a hide, and the pelt of a wolf.
            s.Loft(14, Ink.Hide, new[] { new Ring(1.06f, 0.152f * stout, 0.124f, 0.114f, 0, -0.06f), new Ring(1.2f, 0.16f * stout, 0.134f, 0.118f), new Ring(1.32f, 0.186f * stout, 0.144f, 0.134f, 0, 0.04f), new Ring(1.41f, 0.178f, 0.116f, 0.126f) }, false, 0, 2.3f);
            s.On(Bone.Chest);
            s.Ball(V(0, 1.27f, 0.12f), V(0.115f, 0.125f, 0.05f), Ink.Iron, -90, 10, 6, 0.04f);
            s.Ball(V(0, 1.27f, 0.168f), V(0.03f, 0.03f, 0.018f), Ink.Gold, -90, 7, 4);
            s.Bones = Mantle;
            s.Loft(16, Ink.MattedFur, new[] { new Ring(1.27f, 0.325f, 0.17f, 0.21f, 0, -0.1f, 0.12f), new Ring(1.36f, 0.33f, 0.185f, 0.215f, 0, 0, 0.09f), new Ring(1.44f, 0.29f, 0.165f, 0.19f, 0, 0.06f, 0.08f), new Ring(1.5f, 0.2f, 0.13f, 0.15f, 0, 0.05f, 0.05f), new Ring(1.53f, 0.1f, 0.095f, 0.11f, 0, -0.1f) }, true, 9);
            CloakOn(Ink.MattedFur, Ink.Hide, 0.7f, 0.27f, 100, Ink.Umber, 0.11f);
            s.Group = 13;
            s.On(Bone.Head);
            s.At(V(0, 1.56f, 0.012f));
            Hair(man % 2 == 0 ? Ink.Red : Ink.Grey, -0.06f);
            // Iron cap with a nose guard and two short horns.
            Bowl(Ink.Iron, 0.15f, 0.02f, false);
            s.Loft(14, Ink.Gold, new[] { new Ring(0.14f, 0.095f, 0.118f, 0.123f), new Ring(0.166f, 0.094f, 0.116f, 0.122f, 0, 0.05f) });
            s.Box(V(0, 0.112f, 0.127f), V(0.022f, 0.09f, 0.011f), Ink.Gold, null, 0.02f, 1);
            for (int side = -1; side <= 1; side += 2) { s.Rod(V(side * 0.08f, 0.2f, 0), V(side * 0.15f, 0.235f, 0.01f), 0.028f, 0.022f, Ink.OldBone, 7); s.Rod(V(side * 0.15f, 0.235f, 0.01f), V(side * 0.175f, 0.32f, 0.02f), 0.022f, 0.002f, Ink.OldBone, 7, 0.06f); }
            s.AtFeet();
            // The long axe: both hands on the haft.
            OnWeapon();
            s.Rod(V(0, 0, -0.52f), V(0, 0, 0.62f), 0.0165f, 0.019f, Ink.Wood, 7);
            s.Rod(V(0, 0, -0.55f), V(0, 0, -0.5f), 0.024f, 0.02f, Ink.Iron, 7);
            foreach (float z in new[] { -0.34f, -0.05f }) s.Rod(V(0, 0, z), V(0, 0, z + 0.14f), 0.0205f, 0.0205f, Ink.Leather, 7);
            s.Box(V(0, 0, 0.53f), V(0.045f, 0.07f, 0.13f), Ink.Iron);
            foreach (int way in new[] { -1, 1 })
            {
                var edge = new[] { V(0, way * 0.2f, 0.36f), V(0, way * 0.245f, 0.45f), V(0, way * 0.255f, 0.53f), V(0, way * 0.245f, 0.61f), V(0, way * 0.2f, 0.7f) };
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 a = V(side * 0.018f, way * 0.03f, 0.49f + i * 0.02f), b = V(side * 0.018f, way * 0.03f, 0.51f + i * 0.02f), c = Vector3.Lerp(a, edge[i], 0.76f), d = Vector3.Lerp(b, edge[i + 1], 0.76f);
                        c.x = d.x = side * 0.01f;
                        s.Facet(V(side, 0, 0), Ink.Iron, i % 2 * 0.05f, a, b, d, c); s.Facet(V(side, 0, 0), Ink.Pale, 0.05f, c, d, edge[i + 1], edge[i]);
                    }
            }
            s.Blade(0.6f, 0.66f, 0.78f, 0.018f, 0.008f, Ink.Pale, 1);
            s.AtFeet();
        }

        void DressRider(Ink tunic)
        {
            s.Group = 10;
            s.Bones = Trunk;
            s.Loft(14, Ink.Steel, new[] { new Ring(1.07f, 0.15f, 0.122f, 0.11f, 0, -0.08f), new Ring(1.15f, 0.155f, 0.134f, 0.114f), new Ring(1.26f, 0.174f, 0.154f, 0.128f, 0, 0.05f), new Ring(1.35f, 0.184f, 0.14f, 0.134f, 0, 0.05f), new Ring(1.42f, 0.14f, 0.1f, 0.115f, 0, -0.05f) }, false, 0, 2.2f, p => new Vector4(0, 0, p.z > 0 ? 0.012f * Part(0.04f, 0, Mathf.Abs(p.x)) : 0, 0));
            s.Bones = _ => (Bone.Chest, Bone.Chest, 0);
            s.At(V(0, 1.23f, 0), Quaternion.Euler(0, 0, 40));
            s.Loft(14, Ink.Crimson, new[] { new Ring(-0.035f, 0.203f, 0.168f, 0.15f, 0, -0.05f), new Ring(0.035f, 0.203f, 0.17f, 0.152f, 0, 0.05f) }, true);
            s.AtFeet();
            Tunic(tunic, Ink.Gold, 0.66f, 0.23f, 1.04f, 8, 0.07f);
            Belt(1.04f, Ink.Leather, Ink.Gold, true, 0.015f);
            Pauldrons(Ink.Steel, Ink.Gold, 0.094f, 2);
            CloakOn(Ink.Crimson, Ink.Gold, 0.4f, 0.32f, 96, Ink.DeepRed, 0.08f);
            s.Group = 13;
            MailHood();
            // A closed helmet with a slit and a horse's tail on top.
            Bowl(Ink.Steel, 0.15f, 0.02f, true);
            s.Loft(14, Ink.Steel, new[] { new Ring(-0.02f, 0.085f, 0.128f, 0.11f, 0.004f, -0.1f), new Ring(0.04f, 0.092f, 0.142f, 0.12f, 0.004f, 0.03f), new Ring(0.098f, 0.092f, 0.13f, 0.12f, 0.002f) }, true);
            s.Loft(14, Ink.Night, new[] { new Ring(0.098f, 0.085f, 0.118f, 0.114f), new Ring(0.132f, 0.085f, 0.115f, 0.114f) });
            s.Loft(14, Ink.Gold, new[] { new Ring(0.13f, 0.095f, 0.121f, 0.123f), new Ring(0.158f, 0.094f, 0.118f, 0.122f, 0, 0.05f) });
            s.Rod(V(0, 0.26f, 0), V(0, 0.31f, -0.01f), 0.014f, 0.02f, Ink.Gold, 6);
            var tail = new[] { V(0, 0.31f, -0.01f), V(0, 0.34f, -0.08f), V(0, 0.29f, -0.18f), V(0, 0.16f, -0.235f), V(0, 0.02f, -0.24f) };
            for (int i = 0; i < 4; i++) s.Rod(tail[i], tail[i + 1], i == 0 ? 0.018f : 0.034f, i == 3 ? 0.004f : 0.036f, man % 2 == 0 ? Ink.Crimson : Ink.Pale, 6, i % 2 * 0.05f);
            s.AtFeet();
            // A lance with a pennant, longer than any spear.
            OnWeapon();
            s.Rod(V(0, 0, -0.75f), V(0, 0, 1.75f), 0.02f, 0.0145f, Ink.Wood, 7);
            s.Rod(V(0, 0, 0.1f), V(0, 0, 0.17f), 0.06f, 0.024f, Ink.Iron, 10);
            s.Rod(V(0, 0, 1.68f), V(0, 0, 1.8f), 0.022f, 0.013f, Ink.Iron, 6);
            s.Blade(1.79f, 1.87f, 2.08f, 0.034f, 0.009f, Ink.Pale, 1);
            foreach (int side in new[] { 1, -1 }) { s.Facet(V(side, 0, 0), Ink.Crimson, side * 0.05f, V(0, -0.015f, 1.66f), V(0, -0.02f, 1.3f), V(0.02f, -0.34f, 1.42f), V(0, -0.2f, 1.48f)); s.Facet(V(side, 0, 0), Ink.Gold, side * 0.05f, V(0, -0.015f, 1.66f), V(0, -0.2f, 1.48f), V(-0.02f, -0.36f, 1.6f)); }
            // A small round shield.
            s.Group = 32;
            s.On(Bone.Extra);
            s.At(Bone.GripL);
            var outline = new Vector2[s.Fine ? 16 : 9];
            for (int i = 0; i < outline.Length; i++) { float a = i * Mathf.PI * 2 / outline.Length; outline[i] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 0.25f; }
            var bulge = new Vector2(0.6f, 0.6f);
            s.Board(outline, bulge, Ink.Gold, Ink.Crimson, 0.9f);
            s.Stripe(new Vector2(-0.22f, 0), new Vector2(0.22f, 0), 0.05f, bulge, Ink.Gold, 4);
            s.Ball(V(0, 0, 0), V(0.06f, 0.06f, 0.05f), Ink.Steel, 0, 10, 3, 0, Quaternion.Euler(90, 0, 0));
            s.AtFeet();
        }

        // ---------------------------------------------------------------- Enemies

        void Skull()
        {
            Vector4 Hollow(Vector3 p)
            {
                float x = Mathf.Abs(p.x);
                if (p.z < 0.03f) return Vector4.zero;
                float socket = Part(0.034f, 0, Mathf.Abs(p.y - 0.118f)) * Part(0.03f, 0, Mathf.Abs(x - 0.032f)), cheek = Part(0.04f, 0, Mathf.Abs(p.y - 0.05f)) * Part(0.035f, 0, Mathf.Abs(x - 0.058f));
                return new Vector4(0, 0, -0.03f * socket - 0.015f * cheek, -0.75f * socket - 0.4f * cheek);
            }
            s.Loft(14, Ink.Bone, new[] { new Ring(-0.03f, 0.022f, 0.07f, 0.02f, 0, -0.3f), new Ring(-0.012f, 0.036f, 0.092f, 0.04f, 0, -0.15f), new Ring(0.02f, 0.045f, 0.094f, 0.06f, 0, -0.1f), new Ring(0.052f, 0.056f, 0.095f, 0.078f), new Ring(0.085f, 0.073f, 0.097f, 0.09f, 0, 0.04f), new Ring(0.118f, 0.074f, 0.093f, 0.1f),
                new Ring(0.15f, 0.077f, 0.106f, 0.104f, 0, 0.08f), new Ring(0.19f, 0.071f, 0.09f, 0.098f), new Ring(0.236f, 0.008f, 0.008f, 0.008f) }, false, 0, 2.25f, Hollow);
            s.Facet(V(0, 0, 1), Ink.Night, -0.5f, V(-0.012f, 0.07f, 0.102f), V(0.012f, 0.07f, 0.102f), V(0, 0.098f, 0.101f));
            s.Box(V(0, 0.027f, 0.09f), V(0.05f, 0.012f, 0.014f), Ink.Night, null, -0.5f);
            if (s.Fine) for (int i = 0; i < 6; i++) s.Box(V(-0.022f + i * 0.0088f, 0.029f + i % 2 * 0.002f, 0.0955f), V(0.006f, 0.017f + i % 3 * 0.003f, 0.008f), Ink.Bone, null, 0.05f, 0.7f);
            for (int side = -1; side <= 1; side += 2) s.Box(V(side * 0.034f, 0.144f, 0.094f), V(0.048f, 0.014f, 0.022f), Ink.Bone, Quaternion.Euler(10, side * 20, side * 14), 0);
        }

        void DressEnemy()
        {
            s.Group = 10;
            s.Bones = Trunk;
            s.Loft(14, Ink.DarkRag, new[] { new Ring(1.06f, 0.148f, 0.118f, 0.11f, 0, -0.1f), new Ring(1.2f, 0.155f, 0.128f, 0.114f), new Ring(1.33f, 0.182f, 0.135f, 0.13f), new Ring(1.42f, 0.16f, 0.108f, 0.12f) }, false, 0, 2.3f);
            // Bones and straps over the chest.
            s.On(Bone.Chest);
            s.At(V(0, 1.24f, 0), Quaternion.Euler(0, 0, 40));
            s.Loft(14, Ink.Hide, new[] { new Ring(-0.018f, 0.198f, 0.147f, 0.138f, 0, -0.05f), new Ring(0.018f, 0.198f, 0.148f, 0.139f, 0, 0.05f) }, true);
            s.At(V(0, 0, 0.014f));
            if (s.Fine) for (int i = 0; i < 4; i++) for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.012f, 1.17f + i * 0.045f, 0.14f), V(side * (0.085f + i * 0.007f), 1.185f + i * 0.045f, 0.122f), 0.008f, 0.005f, Ink.Bone, 4, -0.05f);
            s.AtFeet();
            Belt(1, Ink.Hide, Ink.Rust, false);
            Tatters(Ink.Rag, 0.5f, 0.98f, 0.19f, 0.13f, 14, 0, Skirt, 0.13f);
            Tatters(Ink.DarkRag, 0.4f, 0.98f, 0.225f, 0.12f, 11, 14, Skirt, 0.14f);
            CloakOn(Ink.DarkRag, Ink.DarkRag, 0.52f, 0.29f, 96, Ink.Night, 0.12f);
            Tatters(Ink.DarkRag, 0.2f, 0.62f, 0.285f, 0.27f, 9, 100, Hanging, 0.1f, -0.05f);
            Hood(Ink.DarkRag, 0.02f, true);
            // Fur and spikes on the shoulders.
            for (int side = -1; side <= 1; side += 2)
            {
                int arm = side < 0 ? Bone.ArmL : Bone.ArmR;
                s.Group = 20 + side;
                s.Bones = _ => (Bone.Chest, arm, 0.4f);
                for (int i = 0; i < (s.Fine ? 12 : 6); i++)
                {
                    float a = i * 2.4f, k = i / 12f;
                    Vector3 way = V(side * (0.5f + 0.5f * Mathf.Sin(a)), 0.25f - k * 0.9f, Mathf.Cos(a)).normalized, foot = V(side * 0.215f, 1.42f, 0) + Vector3.Scale(way, V(0.085f, 0.06f, 0.1f));
                    s.Rod(foot, foot + way * 0.07f - V(0, 0.05f, 0), 0.034f, 0.002f, i % 3 == 0 ? Ink.Hide : Ink.Umber, 4, -0.05f);
                }
                if (man % 2 == 0 || side > 0) for (int i = 0; i < 2; i++) s.Rod(V(side * (0.18f + i * 0.055f), 1.47f - i * 0.02f, 0), V(side * (0.23f + i * 0.1f), 1.6f - i * 0.045f, -0.02f), 0.016f, 0.001f, Ink.Bone, 5);
            }
            OnWeapon();
            if (man % 2 == 0)
            {
                // A long axe with a jagged head.
                s.Rod(V(0, 0, -0.28f), V(0, 0, 0.66f), 0.015f, 0.018f, Ink.Wood, 6);
                s.Rod(V(0, 0, 0.5f), V(0, 0, 0.62f), 0.025f, 0.025f, Ink.Rope, 6);
                var edge = new[] { V(0, -0.235f, 0.42f), V(0, -0.2f, 0.48f), V(0, -0.225f, 0.53f), V(0, -0.205f, 0.6f), V(0, -0.215f, 0.7f) };
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 a = V(side * 0.013f, -0.02f, 0.52f + i * 0.02f), b = V(side * 0.013f, -0.02f, 0.54f + i * 0.02f);
                        Vector3 c = Vector3.Lerp(a, edge[i], 0.78f), d = Vector3.Lerp(b, edge[i + 1], 0.78f);
                        c.x = d.x = side * 0.008f;
                        s.Facet(V(side, 0, 0), Ink.Rust, -0.05f * i, a, b, d, c);
                        s.Facet(V(side, 0, 0), Ink.Steel, 0.05f, c, d, edge[i + 1], edge[i]);
                    }
                s.Rod(V(0, 0.02f, 0.56f), V(0, 0.13f, 0.59f), 0.02f, 0.001f, Ink.Rust, 4);
            }
            else
            {
                // A crude notched blade.
                s.Rod(V(0, 0, -0.1f), V(0, 0, 0.07f), 0.016f, 0.016f, Ink.Rope, 6);
                var back = new[] { V(0, 0.022f, 0.07f), V(0, 0.03f, 0.3f), V(0, 0.035f, 0.5f), V(0, 0.01f, 0.72f) };
                var edge = new[] { V(0, -0.03f, 0.07f), V(0, -0.058f, 0.27f), V(0, -0.075f, 0.52f), V(0, -0.02f, 0.72f) };
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 a = back[i] + V(side * 0.007f, 0, 0), b = back[i + 1] + V(side * 0.007f, 0, 0), c = Vector3.Lerp(back[i], edge[i], 0.65f) + V(side * 0.007f, 0, 0), d = Vector3.Lerp(back[i + 1], edge[i + 1], 0.65f) + V(side * 0.007f, 0, 0);
                        s.Facet(V(side, 0, 0), Ink.Rust, -0.04f * i, a, b, d, c);
                        s.Facet(V(side, 0, 0), Ink.Steel, 0, c, d, edge[i + 1], edge[i]);
                    }
            }
            s.AtFeet();
        }

        /// Strips of torn cloth around the body.
        void Tatters(Ink ink, float low, float high, float wide, float deep, int count, float open, System.Func<Vector3, (int, int, float)> bones, float strip, float back = 0)
        {
            s.Bones = bones;
            if (!s.Fine) { count = count * 2 / 3; strip *= 1.4f; }
            for (int i = 0; i < count; i++)
            {
                float a = Mathf.Lerp(open, 360 - open, (i + 0.5f) / count) * Mathf.Deg2Rad, end = low + i * 7 % 5 * 0.035f, half = strip * 0.5f;
                Vector3 way = V(Mathf.Sin(a), 0, Mathf.Cos(a)), across = V(way.z, 0, -way.x);
                Vector3 On(float k, float y) => V(way.x * wide * k, y, way.z * Mathf.Max(deep, wide * 0.75f) * k + back);
                Vector3 top = On(0.78f, high), mid = On(1, Mathf.Lerp(end, high, 0.4f)), tip = On(1.04f, end) + across * (i % 3 - 1) * 0.03f;
                float shade = i % 3 * 0.05f - 0.1f;
                foreach (int side in new[] { 1, -1 })
                {
                    Vector3 off = way * side * 0.003f;
                    s.Facet(way * side, ink, shade - (side < 0 ? 0.2f : 0), top - across * half * 0.8f + off, top + across * half * 0.8f + off, mid + across * half + off, mid - across * half + off);
                    s.Facet(way * side, ink, shade - 0.08f - (side < 0 ? 0.2f : 0), mid - across * half + off, mid + across * half + off, tip + off);
                }
            }
        }

        // ---------------------------------------------------------------- The straw man

        void Dummy()
        {
            s.Group = 1;
            s.Box(V(0, 0.04f, 0), V(0.86f, 0.08f, 0.1f), Ink.Wood);
            s.Box(V(0, 0.05f, 0), V(0.1f, 0.08f, 0.86f), Ink.Wood, null, 0.05f);
            for (int i = 0; i < 4; i++) { var way = Quaternion.Euler(0, i * 90, 0); s.Rod(way * V(0, 0.07f, 0.3f), way * V(0, 0.36f, 0.03f), 0.022f, 0.022f, Ink.Wood, 5); }
            s.Rod(V(0, 0, 0), V(0, 1.6f, 0), 0.045f, 0.038f, Ink.Wood, 8);
            s.Rod(V(-0.62f, 1.33f, 0), V(0.62f, 1.33f, 0), 0.028f, 0.028f, Ink.Wood, 6);
            Vector4 Straws(Vector3 p) => new Vector4(0, 0, 0, 0.12f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 23) * 0.8f);
            s.Loft(16, Ink.Straw, new[] { new Ring(0.6f, 0.25f, 0.21f, 0.21f, 0, -0.2f, 0.1f), new Ring(0.72f, 0.2f, 0.17f, 0.17f, 0, -0.05f, 0.06f), new Ring(0.86f, 0.155f, 0.13f, 0.13f, 0, -0.1f, 0.03f) }, true, 11, 2, Straws);
            s.Loft(16, Ink.Sack, new[] { new Ring(0.8f, 0.15f, 0.125f, 0.125f, 0, -0.1f), new Ring(0.92f, 0.18f, 0.155f, 0.15f), new Ring(1.12f, 0.215f, 0.175f, 0.165f), new Ring(1.3f, 0.2f, 0.155f, 0.15f, 0, 0.04f), new Ring(1.41f, 0.12f, 0.1f, 0.1f), new Ring(1.46f, 0.06f, 0.055f, 0.055f, 0, -0.1f) }, false, 9, 2.2f);
            foreach (float y in new[] { 0.86f, 1.23f }) s.Loft(14, Ink.Rope, new[] { new Ring(y - 0.014f, y < 1 ? 0.172f : 0.215f, y < 1 ? 0.147f : 0.172f, y < 1 ? 0.143f : 0.165f), new Ring(y, y < 1 ? 0.178f : 0.22f, y < 1 ? 0.153f : 0.177f, y < 1 ? 0.149f : 0.17f, 0, 0.1f), new Ring(y + 0.014f, y < 1 ? 0.174f : 0.215f, y < 1 ? 0.149f : 0.172f, y < 1 ? 0.145f : 0.165f) });
            for (int side = -1; side <= 1; side += 2)
            {
                s.Rod(V(side * 0.13f, 1.335f, 0), V(side * 0.45f, 1.33f, 0), 0.082f, 0.058f, Ink.Sack, 9);
                s.Rod(V(side * 0.43f, 1.33f, 0), V(side * 0.455f, 1.33f, 0), 0.064f, 0.064f, Ink.Rope, 8);
                for (int i = 0; i < (s.Fine ? 9 : 4); i++) { float a = i * 2.4f, r = 0.02f + i % 3 * 0.015f; s.Rod(V(side * 0.44f, 1.33f + Mathf.Sin(a) * r, Mathf.Cos(a) * r), V(side * (0.54f + i % 4 * 0.015f), 1.32f + Mathf.Sin(a) * r * 2.4f, Mathf.Cos(a) * r * 2.4f), 0.013f, 0.003f, Ink.Straw, 4, i % 3 * 0.08f - 0.08f); }
            }
            s.Group = 2;
            s.Loft(12, Ink.Sack, new[] { new Ring(1.45f, 0.055f, 0.055f, 0.055f, 0, -0.15f), new Ring(1.5f, 0.095f, 0.1f, 0.1f, 0, 0, 0.04f), new Ring(1.6f, 0.122f, 0.13f, 0.125f), new Ring(1.7f, 0.108f, 0.112f, 0.112f), new Ring(1.77f, 0.05f, 0.05f, 0.05f, 0, 0.05f), new Ring(1.78f, 0.005f, 0.005f, 0.005f) }, false, 5);
            s.Loft(10, Ink.Rope, new[] { new Ring(1.455f, 0.072f), new Ring(1.485f, 0.075f) });
            // Stitched face and an old helmet.
            for (int side = -1; side <= 1; side += 2) for (int i = -1; i <= 1; i += 2) s.Box(V(side * 0.045f, 1.625f, 0.121f), V(0.04f, 0.009f, 0.012f), Ink.Night, Quaternion.Euler(0, side * 18, 45 * i));
            s.Box(V(0, 1.555f, 0.126f), V(0.09f, 0.007f, 0.012f), Ink.Night);
            if (s.Fine) for (int i = -2; i <= 2; i++) s.Box(V(i * 0.02f, 1.555f, 0.126f), V(0.006f, 0.026f, 0.014f), Ink.Night);
            s.At(V(0.004f, 1.51f, 0), Quaternion.Euler(-6, 0, 7));
            Bowl2();
            s.AtFeet();
            // The target on its chest.
            s.Group = 3;
            Ink[] colours = { Ink.Wood, Ink.Fur, Ink.Crimson, Ink.Fur, Ink.Crimson };
            float[] sizes = { 0.165f, 0.15f, 0.115f, 0.076f, 0.036f };
            for (int i = 0; i < 5; i++) s.Rod(V(0, 1.08f, i == 0 ? 0.16f : 0.186f), V(0, 1.08f, 0.19f + i * 0.004f), sizes[i], sizes[i], colours[i], 14, 0.05f);
            if (s.Fine) { s.Rod(V(0.06f, 1.12f, 0.18f), V(0.13f, 1.2f, 0.52f), 0.006f, 0.005f, Ink.Wood, 4); s.Box(V(0.122f, 1.191f, 0.48f), V(0.036f, 0.003f, 0.07f), Ink.Pale, Quaternion.Euler(-13, 11, 0)); s.Box(V(0.122f, 1.191f, 0.48f), V(0.003f, 0.036f, 0.07f), Ink.Pale, Quaternion.Euler(-13, 11, 0)); }
        }

        void Bowl2()
        {
            s.Loft(12, Ink.Iron, new[] { new Ring(0.17f, 0.126f, 0.132f, 0.13f), new Ring(0.23f, 0.112f, 0.118f, 0.118f), new Ring(0.29f, 0.062f, 0.066f, 0.066f), new Ring(0.305f, 0.004f, 0.004f, 0.004f) });
            s.Loft(14, Ink.Iron, new[] { new Ring(0.158f, 0.19f, 0.2f, 0.2f, 0, 0.05f), new Ring(0.185f, 0.124f, 0.13f, 0.128f, 0, -0.08f) }, true);
        }

        // ---------------------------------------------------------------- Fire: unlit, seen through, drawn with the glow material

        /// A flame that stands on its foot, or the two eyes of an enemy.
        public static Mesh Glow(string name, bool eyes, bool small, Vector3 foot = default)
        {
            var spots = new List<Vector3>();
            var tints = new List<Color32>();
            var tris = new List<int>();
            void Drop(Vector3 at, float r, float high, Color low, Color top, int sides)
            {
                float[] y = { 0, 0.18f, 0.42f, 0.7f, 1 }, w = { 0.35f, 0.95f, 0.8f, 0.36f, 0 };
                int first = spots.Count, row = sides + 1;
                for (int j = 0; j < 5; j++)
                    for (int i = 0; i <= sides; i++)
                    {
                        float a = i * Mathf.PI * 2 / sides + j * 0.35f;
                        spots.Add(at + foot + new Vector3(Mathf.Sin(a) * w[j] * r, y[j] * high, Mathf.Cos(a) * w[j] * r));
                        tints.Add(Color.Lerp(low, top, y[j]));
                        if (i == 0 || j == 0) continue;
                        int v = first + j * row + i;
                        tris.Add(v - row - 1); tris.Add(v - 1); tris.Add(v - row); tris.Add(v - row); tris.Add(v - 1); tris.Add(v);
                    }
            }
            if (eyes)
            {
                foreach (float x in new[] { -0.033f, 0.033f })
                {
                    Drop(V(x, 0.104f, 0.086f), 0.017f, 0.032f, new Color(1, 0.12f, 0.05f, 0.5f), new Color(1, 0.1f, 0.05f, 0.35f), 6);
                    Drop(V(x, 0.111f, 0.09f), 0.008f, 0.016f, new Color(1, 0.75f, 0.5f, 1), new Color(1, 0.5f, 0.3f, 1), 5);
                }
            }
            else
            {
                float k = small ? 0.42f : 1;
                Drop(V(0, 0.02f * k, 0), 0.034f * k, 0.15f * k, new Color(1, 1, 0.95f, 1), new Color(1, 0.95f, 0.7f, 0.7f), 7);
                Drop(Vector3.zero, 0.058f * k, 0.25f * k, new Color(1, 0.8f, 0.4f, 0.75f), new Color(1, 0.6f, 0.2f, 0.25f), 8);
                Drop(V(0, -0.015f * k, 0), 0.085f * k, 0.36f * k, new Color(1, 0.5f, 0.15f, 0.45f), new Color(1, 0.3f, 0.05f, 0), 8);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(spots);
            mesh.SetColors(tints);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
