using UnityEngine;

namespace ProtectTheKing
{
    /// What flies off a body when it is struck. One small particle system for each matter; they cost nothing while nothing flies.
    static class Bursts
    {
        public enum Matter { Flesh, Bone, Bark, Ghost }

        const int Most = 48;
        static readonly ParticleSystem[] all = new ParticleSystem[4];

        /// way: where the blow goes. Most of it sprays on that way, some comes back. strong: about 0.5 to 2.
        public static void At(Vector3 place, Vector3 way, Matter matter, float strong)
        {
            var volley = Volley.Instance;
            if (volley == null) return;
            var system = all[(int)matter];
            if (system == null) all[(int)matter] = system = Make(matter, Ambushes.Stuff);
            int many = Mathf.RoundToInt(Random.Range(4f, 7f) * strong) + 2;
            float spread = Random.Range(0.35f, 0.8f), quick = Random.Range(1.6f, 3f) * (0.7f + 0.4f * strong);
            var one = new ParticleSystem.EmitParams();
            for (int i = 0; i < many; i++)
            {
                Vector3 to = (way * (i % 4 == 0 ? -0.6f : 1) + Random.insideUnitSphere * spread + Vector3.up * Random.Range(0.05f, matter == Matter.Ghost ? 0.9f : 0.5f)).normalized;
                one.position = place + Random.insideUnitSphere * 0.06f;
                one.velocity = to * (quick * Random.Range(0.4f, 1.2f));
                float size = Random.Range(0.012f, 0.042f) * (matter == Matter.Bark ? 1.7f : 1);
                one.startSize3D = new Vector3(size, size, size * (matter == Matter.Bark || matter == Matter.Bone ? Random.Range(1.5f, 3.5f) : 1));
                one.startLifetime = Random.Range(0.35f, 0.75f) * (matter == Matter.Ghost ? 1.6f : 1);
                one.rotation3D = Random.insideUnitSphere * 180;
                one.angularVelocity3D = Random.insideUnitSphere * 500;
                system.Emit(one, 1);
            }
            Color mist = matter == Matter.Flesh ? new Color(0.17f, 0.035f, 0.03f, 0.34f) : matter == Matter.Bone ? new Color(0.5f, 0.45f, 0.36f, 0.28f) : matter == Matter.Bark ? new Color(0.3f, 0.23f, 0.16f, 0.34f) : new Color(0.55f, 0.75f, 0.85f, 0.3f);
            for (int i = strong > 1.2f ? 2 : 1; i > 0; i--) volley.Smoke(place, way * Random.Range(0.2f, 1.1f) + Random.insideUnitSphere * 0.3f, Random.Range(0.4f, 0.8f), Random.Range(0.1f, 0.17f) * (0.8f + 0.4f * strong), mist);
        }

        static ParticleSystem Make(Matter matter, Material material)
        {
            var ink = matter == Matter.Flesh ? Ink.Gore : matter == Matter.Bone ? Ink.OldBone : matter == Matter.Bark ? Ink.DeadBark : Ink.GhostGlow;
            var made = GraveEarth.Make(material, ink, Most, "Burst " + matter);
            var main = made.main;
            main.startSize3D = main.startRotation3D = true;
            main.gravityModifier = matter == Matter.Ghost ? -0.12f : 1;
            return made;
        }
    }
}
