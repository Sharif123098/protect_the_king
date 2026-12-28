using UnityEngine;

namespace ProtectTheKing
{
    /// What people do at a feast. The hands are joined where Figure.Join says; everything keeps the beat that is given with it.
    public enum Revel { None, Ring, Swing, Twirl, Lead, Jig, Clap, Fiddle, Drum, Flute, Lute, Laugh, Drink, Dice, Cuddle, Listen,
        // At tables and at work, see FigureTable.cs
        Meal, Bread, Feast, Cards, Read, Write, Knit, Knead, Argue, Wrestle, Paint, Juggle, Rock, Shine, Grumble }

    public sealed partial class Figure
    {
        /// Call it every frame. beat: a rising number, whole on every beat of the music. effort: how much of it, or for dice 1 when it is his turn; for lovers the side of the other one.
        public void Revel(Revel kind, float beat, float effort = 1) { Ready(); if (motion != null) motion.Revels(kind, beat, effort); }
        /// Gives a hand to somebody: a place in the world that both hands meet at. Call it every frame; without a call he lets go.
        public void Join(bool right, Vector3 place) { if (motion != null) motion.Joins(right, place); }

        /// Fixes something to a bone for good: an instrument, a mug.
        internal Transform Fit(Mesh mesh, Material look, int bone, Vector3 at, Quaternion turn)
        {
            if (bones == null || bones.Length <= bone) return null;
            var part = new GameObject(mesh.name).transform;
            part.SetParent(bones[bone], false);
            part.SetLocalPositionAndRotation(at, turn);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = part.gameObject.AddComponent<MeshRenderer>();
            skin.sharedMaterial = look;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }
    }

    sealed partial class FigureMotion
    {
        Revel revel, reveling;
        float revelBeat, revelEffort, revelK, danceSoft, playK = 1, joinL, joinR;
        int danceStep = int.MinValue, askedL = -9, askedR = -9;
        Vector3 joinAtL, joinAtR;
        readonly float[] danceX = new float[2], danceZ = new float[2];

        internal void Revels(Revel kind, float beat, float effort) { revel = kind; revelBeat = beat; revelEffort = effort; }
        internal void Joins(bool right, Vector3 place) { if (right) { joinAtR = place; askedR = Time.frameCount; } else { joinAtL = place; askedL = Time.frameCount; } }

        /// Where instruments are, as seen from the chest. The builder of the feast puts them there, the hands find them here.
        internal static readonly Vector3 FiddleAt = new Vector3(-0.075f, 0.265f, 0.12f), FiddleWay = new Vector3(-0.62f, 0.02f, 0.78f).normalized, LuteAt = new Vector3(0.06f, -0.13f, 0.21f), LuteWay = new Vector3(-0.86f, 0.33f, 0.3f).normalized, DrumAt = new Vector3(0, -0.2f, 0.34f);

        /// Laid over everything the body does otherwise, softly in and out.
        void Reveling(ref Pose p, float dt)
        {
            int frame_ = Time.frameCount;
            joinL = Mathf.MoveTowards(joinL, frame_ - askedL < 3 && fallen <= 0 ? 1 : 0, dt * 3.2f);
            joinR = Mathf.MoveTowards(joinR, frame_ - askedR < 3 && fallen <= 0 ? 1 : 0, dt * 3.2f);
            bool wants = revel != Revel.None && revel == reveling && fallen <= 0;
            revelK = Mathf.MoveTowards(revelK, wants ? 1 : 0, dt * 2.4f);
            if (revelK <= 0) { reveling = revel; danceStep = int.MinValue; }
            float k = Ease(0, 1, revelK);
            // A wave or a word between: the arms are free for it, the rest goes on.
            playK = Mathf.MoveTowards(playK, act == None ? 1 : 0, dt * 4);
            float arms = k * Ease(0, 1, playK);
            bool steps_ = reveling == Revel.Jig;
            danceSoft = steps_ && !sits ? k : 0;
            if (k <= 0) return;

            float b = revelBeat, f = b - Mathf.Floor(b), hop = Mathf.Abs(Mathf.Sin(b * Mathf.PI)), sway = Mathf.Sin(b * Mathf.PI), slow_ = Mathf.Sin(b * Mathf.PI * 0.5f), e = revelEffort;
            int whole = Mathf.FloorToInt(b);
            switch (reveling)
            {
                case Revel.Ring:
                    p.drop += 0.032f * (1 - hop) * k; p.spine.z += 2.5f * sway * k; p.spine.x -= 2 * k; p.neck.x -= 5 * k; p.neck.z += 3 * slow_ * k;
                    break;
                case Revel.Swing: // round each other, one hand joined, the other high
                {
                    float up = 0.5f + 0.5f * Mathf.Sin(b * Mathf.PI * 0.25f);
                    p.drop += 0.034f * (1 - hop) * k; p.spine.z += (joinR > joinL ? 5 : -5) * k; p.neck.x -= 6 * k;
                    var free = new Arm(0.5f, 0.2f + 0.24f * up, 0.02f, 0.3f, -1, -0.3f, 0.45f, 0.9f, 0.1f);
                    if (joinR > joinL) { free.hand.x = -free.hand.x; free.elbow.x = -1; free.aim.x = -0.2f; p.left.To(free, arms); } else p.right.To(free, arms);
                    break;
                }
                case Revel.Twirl: // one hand high in that of the other, one at the skirt
                    p.drop += 0.02f * (1 - hop) * k; p.spine.x -= 4 * k; p.neck.z -= 5 * k; p.neck.x -= 4 * k;
                    p.left.To(new Arm(-0.33f, -0.3f + 0.03f * sway, 0.08f, -1, -0.1f, -0.5f, -0.3f, -0.3f, 0.7f), arms);
                    break;
                case Revel.Lead:
                    p.drop += 0.03f * (1 - hop) * k; p.spine.z += 2 * sway * k; p.neck.x -= 5 * k;
                    p.left.To(new Arm(-0.25f, -0.27f, 0.04f, -1, 0.1f, -0.7f, 0.5f, -0.2f, 0.8f), arms);
                    break;
                case Revel.Jig: // heel out on every other beat, and a hop with it
                {
                    if (whole != danceStep && !walking && !sits)
                    {
                        danceStep = whole;
                        int n = ((whole % 8) + 8) % 8, foot = n < 4 ? n / 2 % 2 : 1 - n / 2 % 2;
                        bool out_ = n % 2 == 0;
                        for (int i = 0; i < 2; i++) { float side = i * 2 - 1; bool his = i == foot && out_; danceX[i] = side * (his ? n >= 4 ? 0.24f : 0.13f : 0.095f); danceZ[i] = his ? n >= 4 ? 0.1f : 0.27f : 0; }
                        ref var one = ref feet[foot];
                        if (!one.up && !feet[1 - foot].up) Lift(ref one, 0.27f);
                    }
                    p.drop += (0.05f * (1 - hop) + 0.01f) * k; p.spine.z += 3 * slow_ * k; p.spine.x -= 2 * k; p.neck.x -= 4 * k;
                    // By turns: both hands at the hips, one high, the other high.
                    int part = ((whole / 8) % 3 + 3) % 3;
                    raisedR = Mathf.MoveTowards(raisedR, part == 1 ? 1 : 0, dt * 2.4f); raisedL = Mathf.MoveTowards(raisedL, part == 2 ? 1 : 0, dt * 2.4f);
                    var hip = new Arm(0.25f, -0.27f, 0.04f, 1, 0.1f, -0.7f, -0.5f, -0.2f, 0.8f); var high = new Arm(0.33f, 0.58f + 0.03f * hop, 0.05f, 1, 0.1f, 0, 0.15f, 0.9f, 0.3f);
                    hip.To(high, Ease(0, 1, raisedR)); p.right.To(hip, arms);
                    hip = new Arm(-0.25f, -0.27f, 0.04f, -1, 0.1f, -0.7f, 0.5f, -0.2f, 0.8f); high = new Arm(-0.33f, 0.58f + 0.03f * hop, 0.05f, -1, 0.1f, 0, -0.15f, 0.9f, 0.3f);
                    hip.To(high, Ease(0, 1, raisedL)); p.left.To(hip, arms);
                    break;
                }
                case Revel.Clap: // the palms meet on the beat
                {
                    float s = Mathf.Pow(hop, 0.8f), y = 0.05f + 0.05f * slow_;
                    p.right.To(new Arm(0.028f + 0.14f * s, y, 0.31f, 1, -0.9f, 0, 0, 0.9f, 0.4f), arms);
                    p.left.To(new Arm(-0.028f - 0.14f * s, y - 0.01f, 0.31f, -1, -0.9f, 0, 0, 0.9f, 0.4f), arms);
                    p.drop += 0.016f * (1 - hop) * k; p.spine.z += 2.5f * slow_ * k; p.neck.x += (-5 + 5 * (1 - hop)) * k; p.heel = Mathf.Max(p.heel, 0.3f * hop * k);
                    break;
                }
                case Revel.Fiddle:
                {
                    float u = 0.5f + 0.5f * Mathf.Sin(b * Mathf.PI * (whole % 4 == 3 ? 1 : 2)); // long and short strokes
                    bowed = Mathf.Lerp(bowed, u, Follow(22, dt));
                    Vector3 strings = FiddleAt + FiddleWay * 0.24f + new Vector3(0, 0.045f, 0), bow = new Vector3(0.8f, -0.1f, 0.6f).normalized, hand = strings + bow * (0.13f + 0.24f * bowed), neck = FiddleAt + FiddleWay * 0.5f;
                    p.right.To(new Arm(hand.x, hand.y, hand.z, 1, -0.6f, -0.1f, -bow.x, -bow.y, -bow.z), arms);
                    p.left.To(new Arm(neck.x, neck.y - 0.015f, neck.z, -0.25f, -1, 0.1f, FiddleWay.x, FiddleWay.y, FiddleWay.z), arms);
                    p.look = Vector2.Lerp(p.look, new Vector2(-24, 14), k); p.looking = Mathf.Max(p.looking, 0.8f * k); p.neck.z += 9 * k;
                    p.drop += 0.018f * (1 - hop) * k; p.spine.z += 3 * slow_ * k; p.heel = Mathf.Max(p.heel, 0.35f * hop * k);
                    break;
                }
                case Revel.Drum: // the right hand on the beat, the left between
                {
                    float r = Mathf.Pow(hop, 0.75f), off = Mathf.Abs(Mathf.Sin((b + 0.5f) * Mathf.PI)), l = Mathf.Pow(off, 0.75f) * (whole % 4 == 3 ? 1 : 0.6f);
                    p.right.To(new Arm(0.17f, -0.05f + 0.15f * r, 0.21f, 1, -0.7f, -0.4f, -0.36f, -0.3f + 0.75f * r, 0.88f), arms);
                    p.left.To(new Arm(-0.17f, -0.05f + 0.15f * l, 0.21f, -1, -0.7f, -0.4f, 0.36f, -0.3f + 0.75f * l, 0.88f), arms);
                    p.drop += 0.02f * (1 - hop) * k; p.neck.x += 5 * (1 - hop) * k; p.spine.x += 3 * k; p.heel = Mathf.Max(p.heel, 0.3f * off * k);
                    break;
                }
                case Revel.Flute:
                {
                    Vector3 mouth = new Vector3(0, 0.405f, 0.175f), way = new Vector3(0, -0.6f, 0.8f), r = mouth + way * 0.33f, l = mouth + way * 0.18f;
                    p.right.To(new Arm(0.012f, r.y - 0.015f, r.z, 1, -0.9f, 0, way.x, way.y, way.z), arms);
                    p.left.To(new Arm(-0.012f, l.y - 0.015f, l.z, -1, -0.9f, 0, way.x, way.y, way.z), arms);
                    p.look = Vector2.Lerp(p.look, new Vector2(0, 4), k); p.looking = Mathf.Max(p.looking, k);
                    p.drop += 0.022f * (1 - hop) * k; p.spine.z += 3.5f * slow_ * k; p.heel = Mathf.Max(p.heel, 0.3f * hop * k);
                    break;
                }
                case Revel.Lute:
                {
                    Vector3 neck = LuteAt + LuteWay * (0.42f + 0.05f * Mathf.Sin(Mathf.Floor(b * 0.5f) * 2.3f));
                    lutes = Vector3.Lerp(lutes == Vector3.zero ? neck : lutes, neck, Follow(9, dt));
                    float strum = Mathf.Sin(b * Mathf.PI * 2);
                    p.right.To(new Arm(LuteAt.x + 0.05f, LuteAt.y - 0.005f + 0.05f * strum, LuteAt.z + 0.1f, 1, -0.4f, -0.5f, -0.8f, 0.2f, 0.5f), arms);
                    p.left.To(new Arm(lutes.x, lutes.y - 0.01f, lutes.z + 0.02f, -0.6f, -1, 0, LuteWay.x, LuteWay.y, LuteWay.z), arms);
                    p.look = Vector2.Lerp(p.look, new Vector2(-14 + 20 * slow_, 8), k * 0.6f); p.looking = Mathf.Max(p.looking, 0.6f * k);
                    p.spine.z += 2.5f * slow_ * k; p.drop += 0.012f * (1 - hop) * k; p.heel = Mathf.Max(p.heel, 0.3f * hop * k);
                    break;
                }
                case Revel.Laugh: // bends back, then holds his belly; it comes in waves
                {
                    float t = clock * 0.23f + seed, wave = Ease(0.15f, 0.5f, 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2)) * e, bent = 0.5f + 0.5f * Mathf.Sin(t * 4.1f), shake = Mathf.Sin(clock * 27) * wave;
                    p.spine.x += (Mathf.Lerp(-9, 17, bent) + shake * 1.3f) * wave * k; p.neck.x += Mathf.Lerp(-17, 4, bent) * wave * k; p.shrug += (0.012f + 0.01f * shake) * wave * k; p.drop += 0.05f * bent * wave * k;
                    p.right.To(new Arm(0.05f, -0.15f, 0.19f + 0.006f * shake, 1, -0.6f, -0.1f, -0.9f, 0.1f, 0.3f), arms * wave);
                    p.left.To(new Arm(-0.21f, -0.36f + 0.05f * Mathf.Abs(Mathf.Sin(clock * 6)) * bent, 0.15f, -1, -0.2f, -0.4f, 0.2f, -0.6f, 0.7f), arms * wave * 0.9f);
                    break;
                }
                case Revel.Drink: // the mug before the chest, now and then to the mouth; effort above 1: a toast
                {
                    float c = Mathf.Repeat(clock * 0.075f + seed * 0.37f, 1), sip = Ease(0, 0.09f, c) * (1 - Ease(0.2f, 0.29f, c));
                    toast = Mathf.MoveTowards(toast, e > 1.5f ? 1 : 0, dt * 2.2f);
                    float up = Ease(0, 1, toast);
                    sip *= 1 - up;
                    var mug = new Arm(0.17f, -0.05f + 0.01f * slow_, 0.28f, 0.8f, -1, -0.3f, 0.02f, 1, 0.08f);
                    mug.To(new Arm(0.045f, 0.27f, 0.27f, 1, -0.5f, 0.1f, -0.03f, 0.72f, -0.7f), sip);
                    mug.To(new Arm(0.27f, 0.5f, 0.27f, 0.9f, -0.5f, 0, 0.06f, 1, 0.12f), up);
                    p.right.To(mug, arms);
                    p.neck.x -= (15 * sip + 7 * up) * k; p.spine.x -= 3 * sip * k; p.spine.z += 2 * slow_ * k; p.touching *= 1 - arms;
                    p.look = Vector2.Lerp(p.look, Vector2.zero, sip * k); p.looking = Mathf.Max(p.looking, sip * k);
                    break;
                }
                case Revel.Dice: // sits; shakes them in the hollow of the hand and throws
                {
                    turnK = Mathf.MoveTowards(turnK, e > 0.5f ? 1 : 0, dt * 2.5f);
                    float c = Mathf.Repeat(b / 8, 1), shakes = turnK * (1 - Ease(0.62f, 0.68f, c)), thrown = turnK * Ease(0.62f, 0.7f, c) * (1 - Ease(0.86f, 0.98f, c));
                    var rests = new Arm(0.15f, -0.22f, 0.3f, 1, -0.4f, -0.2f, -0.5f, 0.1f, 0.8f);
                    rests.To(new Arm(0.13f + 0.02f * Mathf.Sin(clock * 24), 0.0f + 0.03f * Mathf.Cos(clock * 24), 0.27f, 1, -0.7f, -0.2f, -0.4f, 0.4f, 0.7f), shakes);
                    rests.To(new Arm(0.06f, -0.1f, 0.47f, 1, -0.3f, 0, -0.1f, -0.2f, 1), thrown);
                    p.right.To(rests, arms); p.left.To(new Arm(-0.16f, -0.25f, 0.28f, -1, -0.4f, -0.2f, 0.5f, 0.1f, 0.8f), arms);
                    p.spine.x += (8 + 8 * thrown) * k; p.neck.x += 7 * k;
                    break;
                }
                case Revel.Cuddle: // sits, head to head
                    p.spine.z -= 6 * e * k; p.neck.z -= 13 * e * k; p.neck.y += 14 * e * k; p.neck.x += (3 + 2 * Mathf.Sin(clock * 0.5f)) * k; p.look = Vector2.Lerp(p.look, new Vector2(12 * e, 3), k); p.looking = Mathf.Max(p.looking, 0.8f * k);
                    p.right.To(new Arm(0.12f, -0.28f, 0.27f, 1, -0.4f, -0.3f, -0.6f, 0.1f, 0.6f), arms); p.left.To(new Arm(-0.12f, -0.28f, 0.27f, -1, -0.4f, -0.3f, 0.6f, 0.1f, 0.6f), arms);
                    break;
                case Revel.Listen: // sits, bent forward, the hands between the knees
                    p.spine.x += (11 + 2 * Mathf.Sin(clock * 0.4f + seed)) * k; p.neck.x -= 9 * k;
                    p.right.To(new Arm(0.05f, -0.27f, 0.3f, 1, -0.4f, -0.3f, -0.6f, 0.1f, 0.7f), arms); p.left.To(new Arm(-0.05f, -0.26f, 0.31f, -1, -0.4f, -0.3f, 0.6f, 0.1f, 0.7f), arms);
                    break;
                default: Tabling(ref p, k, arms, dt); break;
            }
        }

        float bowed, raisedL, raisedR, toast, turnK;
        Vector3 lutes;

        /// Hands that hold each other meet at one place in the world.
        void Joined(ref Vector3 handR, ref Vector3 aimR, ref Arm right, ref Vector3 handL, ref Vector3 aimL, ref Arm left)
        {
            if (joinR > 0) { float k = Ease(0, 1, joinR); Vector3 to = ToBody(joinAtR - last); handR = Vector3.Lerp(handR, to, k); aimR = Vector3.Lerp(aimR, new Vector3(0.1f, 0.25f, 0.9f), k); right.elbow = Vector3.Lerp(right.elbow, new Vector3(0.5f, -1, -0.3f), k); }
            if (joinL > 0) { float k = Ease(0, 1, joinL); Vector3 to = ToBody(joinAtL - last); handL = Vector3.Lerp(handL, to, k); aimL = Vector3.Lerp(aimL, new Vector3(-0.1f, 0.25f, 0.9f), k); left.elbow = Vector3.Lerp(left.elbow, new Vector3(-0.5f, -1, -0.3f), k); }
        }
    }
}
