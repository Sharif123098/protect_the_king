using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    enum LampKind { Post, Stump, Brazier, Street, Crooked, Tall, Candles, Pumpkin, Pumpkins, Torch, Bowl, Hook, Double, Cage, Wisp }

    /// All the things that burn beside the road, each built once for every colour it is needed in.
    static class RoadLights
    {
        const string Halloween = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Halloween/", Lanterns = "Assets/EmaceArt/NecroPOLY Dark Corners/Prefabs/Assets/Props/";
        const string Temple = "Assets/(P&W)Temple_Edition/Prefabs/High_Detailed/Small_Objects/", Old = "Assets/Laterns and candles/Prefabs/";

        struct Model { public GameObject Prefab; public Vector3 Flame; public float Reach, Strength, Room; public LampHabit? Habit; }
        static readonly Dictionary<(LampKind, Tone), Model> Made = new Dictionary<(LampKind, Tone), Model>();
        static Material wood, bone;

        public static void Reset()
        {
            Made.Clear();
            wood = Kit.Load("Fences/big_fence").GetComponentInChildren<MeshRenderer>().sharedMaterial;
            bone = null;
        }

        /// Room a lamp needs, in metres.
        public static float Room(LampKind kind) => kind == LampKind.Cage || kind == LampKind.Pumpkins ? 1.1f : 0.8f;

        /// Places a lamp with its light. Power 1 = usual, more for a beacon after a dark stretch.
        public static Transform Place(LampKind kind, Tone tone, Transform parent, Vector3 foot, float yaw, float power)
        {
            var m = Get(kind, tone);
            float scale = Random.Range(0.88f, 1.16f);
            var t = Kit.Place(m.Prefab, parent, foot, yaw, scale);
            if (kind != LampKind.Wisp) t.Rotate(Random.Range(-5, 5f), 0, Random.Range(-6, 4f)); // nothing stands straight here
            Tone? own = tone == Tone.Amber ? (Tone?)null : tone;
            Kit.PointLight(t, t.TransformPoint(m.Flame), m.Reach * Mathf.Sqrt(power), m.Strength * power, own, m.Habit);
            return t;
        }

        static Model Get(LampKind kind, Tone tone)
        {
            if (Made.TryGetValue((kind, tone), out var model)) return model;
            return Made[(kind, tone)] = Make(kind, tone, "Road_" + kind + "_" + tone);
        }

        static Model Make(LampKind kind, Tone tone, string name)
        {
            GameObject Module(System.Action<Transform> build, bool solid = true) => Kit.Module(name, build, solid, 0.02f);
            void Box(Transform root, Vector3 at, Vector3 size, Quaternion turn = default, Material material = null)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                Object.DestroyImmediate(box.GetComponent<Collider>());
                box.SetParent(root, false);
                box.localPosition = at;
                box.localRotation = turn.w == 0 && turn.x == 0 && turn.y == 0 && turn.z == 0 ? Quaternion.identity : turn;
                box.localScale = size;
                box.GetComponent<MeshRenderer>().sharedMaterial = material != null ? material : wood;
            }
            Transform Glowing(Transform root, string path, Vector3 at, float yaw, float scale)
            {
                var t = Kit.Piece(path, root, at, Quaternion.Euler(0, yaw, 0), scale);
                Kit.Tint(t, tone);
                return t;
            }
            switch (kind)
            {
                case LampKind.Post:
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            Box(root, new Vector3(0, 1.5f, 0), new Vector3(0.16f, 3.2f, 0.16f));
                            Box(root, new Vector3(0.32f, 2.95f, 0), new Vector3(0.8f, 0.1f, 0.1f));
                            Box(root, new Vector3(0.24f, 2.7f, 0), new Vector3(0.55f, 0.07f, 0.07f), Quaternion.Euler(0, 0, 45));
                            Cased(root, new Vector3(0.62f, 2.2f, 0));
                        }, false), Flame = new Vector3(0.62f, 2.3f, 0), Reach = 19, Strength = 22
                    };
                case LampKind.Stump:
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            Kit.Put("Miscellaneous/trunk", root, Vector3.down * 0.15f);
                            Cased(root, new Vector3(0.05f, 0.74f, 0));
                        }), Flame = new Vector3(0.05f, 1.3f, 0), Reach = 13, Strength = 12
                    };
                case LampKind.Brazier:
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                var turn = Quaternion.Euler(0, i * 120 + 20, 0);
                                Box(root, turn * new Vector3(0, 0.62f, 0.16f), new Vector3(0.09f, 1.5f, 0.09f), turn * Quaternion.Euler(-14, 0, 0));
                                Box(root, turn * new Vector3(0, 1.22f, 0.24f), new Vector3(0.5f, 0.22f, 0.05f), turn * Quaternion.Euler(18, 0, 0));
                            }
                            Kit.Flame(root, new Vector3(0, 1.42f, 0), 0.34f, tone);
                        }), Flame = Vector3.up * 1.8f, Reach = 19, Strength = 27, Habit = LampHabit.Gusty
                    };
                // Iron street lamps of a road that was once grand: upright, bent, and very tall.
                case LampKind.Street: return new Model { Prefab = Module(root => Glowing(root, Lanterns + "EA_Exterior_Lantern_Solid_01a_PRE", Vector3.down * 0.15f, 0, 0.42f)), Flame = new Vector3(0, 3.1f, 0), Reach = 21, Strength = 27 };
                case LampKind.Crooked: return new Model { Prefab = Module(root => Glowing(root, Lanterns + "EA_Exterior_Lantern_Solid_01b_PRE", Vector3.down * 0.15f, 0, 0.4f)), Flame = new Vector3(0, 3, 0.7f), Reach = 18, Strength = 19, Habit = LampHabit.Dying };
                case LampKind.Tall: return new Model { Prefab = Module(root => Glowing(root, Lanterns + "EA_Exterior_Lantern_Solid_01c_PRE", Vector3.down * 0.15f, 0, 0.44f)), Flame = new Vector3(0, 4, 0), Reach = 24, Strength = 34 };
                case LampKind.Candles:
                    return new Model
                    {
                        // Somebody lit them, and not long ago.
                        Prefab = Module(root =>
                        {
                            foreach (var c in new[] { (x: 0f, z: 0f, s: 0.26f, k: "c", top: 3.56f), (x: 0.42f, z: 0.12f, s: 0.2f, k: "b", top: 2.4f), (x: -0.3f, z: 0.33f, s: 0.17f, k: "a", top: 2.1f), (x: 0.12f, z: -0.42f, s: 0.13f, k: "a", top: 2.1f) })
                            {
                                Glowing(root, Halloween + "EA_Candle_01" + c.k + "_PRE", new Vector3(c.x, -0.02f, c.z), c.x * 300 + c.z * 170, c.s);
                                Kit.Flame(root, new Vector3(c.x, c.top * c.s + 0.06f, c.z), 0.075f, tone);
                            }
                        }, false), Flame = new Vector3(0, 1.15f, 0), Reach = 9.5f, Strength = 8
                    };
                case LampKind.Pumpkin: return new Model { Prefab = Module(root => Glowing(root, Halloween + "EA_Pumpkin_01c_PRE", Vector3.zero, 90, 0.36f)), Flame = new Vector3(0.5f, 0.75f, 0), Reach = 10, Strength = 9 };
                case LampKind.Pumpkins:
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            Glowing(root, Halloween + "EA_Pumpkin_01c_PRE", new Vector3(-0.35f, -0.03f, 0.1f), 75, 0.42f);
                            Glowing(root, Halloween + "EA_Pumpkin_01c_PRE", new Vector3(0.62f, -0.03f, 0.35f), 118, 0.25f);
                            Glowing(root, Halloween + "EA_Pumpkin_Candle_02b_PRE", new Vector3(0.45f, -0.02f, -0.55f), 40, 0.24f);
                            Kit.Flame(root, new Vector3(0.42f, 0.6f, -0.5f), 0.08f, tone);
                        }), Flame = new Vector3(0.6f, 0.95f, 0), Reach = 12, Strength = 13
                    };
                // Stone bowls on posts, from the time of the temple.
                case LampKind.Torch:
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            Kit.Piece(Temple + "Torch_Post_1A", root, Vector3.up * 1.4f, Quaternion.identity, 0.75f);
                            Kit.Flame(root, new Vector3(0, 2.4f, 0), 0.5f, tone);
                        }), Flame = Vector3.up * 2.9f, Reach = 21, Strength = 28
                    };
                case LampKind.Bowl:
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            Kit.Piece(Temple + "Bowl_1A", root, Vector3.up * 0.3f, Quaternion.Euler(6, 0, 4), 0.6f);
                            Kit.Flame(root, new Vector3(0, 0.72f, 0), 0.38f, tone);
                        }), Flame = Vector3.up * 1.2f, Reach = 14, Strength = 16
                    };
                case LampKind.Hook:
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            Box(root, new Vector3(0, 1.1f, 0), new Vector3(0.09f, 2.4f, 0.09f), Quaternion.Euler(0, 0, -5));
                            Box(root, new Vector3(0.25f, 2.3f, 0), new Vector3(0.6f, 0.06f, 0.06f), Quaternion.Euler(0, 0, 14));
                            Kit.Piece(Old + "Latern1", root, new Vector3(0.48f, 1.7f, 0), Quaternion.identity, 1.25f);
                            Kit.Flame(root, new Vector3(0.48f, 1.88f, 0), 0.1f, tone);
                        }, false), Flame = new Vector3(0.48f, 1.75f, 0.1f), Reach = 14, Strength = 13
                    };
                case LampKind.Double:
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            Kit.Piece(Old + "LampPost_double", root, Vector3.up * 0.8f, Quaternion.identity, 1.08f);
                            Kit.Flame(root, new Vector3(0, 2.55f, 0.88f), 0.1f, tone);
                            Kit.Flame(root, new Vector3(0, 2.55f, -0.88f), 0.1f, tone);
                        }, false), Flame = new Vector3(0, 2.4f, 0), Reach = 19, Strength = 21
                    };
                case LampKind.Cage:
                    return new Model
                    {
                        // A gibbet: what is left of someone, with a candle for company.
                        Prefab = Module(root =>
                        {
                            Box(root, new Vector3(0, 1.9f, 0), new Vector3(0.2f, 4.2f, 0.2f), Quaternion.Euler(0, 0, 3));
                            Box(root, new Vector3(0.65f, 3.75f, 0), new Vector3(1.7f, 0.14f, 0.14f), Quaternion.Euler(0, 0, -4));
                            Box(root, new Vector3(0.3f, 3.4f, 0), new Vector3(0.95f, 0.1f, 0.1f), Quaternion.Euler(0, 0, 45));
                            Kit.Piece(Halloween + "EA_Decor_Chain_01b.001_PRE", root, new Vector3(1.25f, 3.66f, 0), Quaternion.identity, 0.7f);
                            Kit.Piece("Miscellaneous/cage", root, new Vector3(1.25f, 1.72f, 0), Quaternion.Euler(0, 24, 5), 0.72f);
                            Box(root, new Vector3(1.32f, 1.95f, 0.05f), new Vector3(0.2f, 0.19f, 0.24f), Quaternion.Euler(10, 40, 12), Bone);
                            Box(root, new Vector3(1.15f, 1.82f, -0.1f), new Vector3(0.5f, 0.06f, 0.06f), Quaternion.Euler(0, 30, 6), Bone);
                            Box(root, new Vector3(1.2f, 1.84f, 0.18f), new Vector3(0.44f, 0.05f, 0.05f), Quaternion.Euler(0, -35, 3), Bone);
                            Kit.Flame(root, new Vector3(1.05f, 2.02f, 0.1f), 0.09f, tone);
                        }), Flame = new Vector3(1.25f, 1.6f, 0), Reach = 14, Strength = 13, Habit = LampHabit.Nervous
                    };
                default:
                    // No lamp at all: a light that hangs in the air and waits.
                    return new Model
                    {
                        Prefab = Module(root =>
                        {
                            Kit.Flame(root, new Vector3(0, 1.3f, 0), 0.13f, tone);
                            Kit.Flame(root, new Vector3(0.5f, 0.75f, 0.3f), 0.06f, tone);
                            Kit.Flame(root, new Vector3(-0.42f, 1.7f, 0.5f), 0.045f, tone);
                        }, false), Flame = new Vector3(0, 1.3f, 0), Reach = 13, Strength = 12, Habit = LampHabit.Ghost
                    };
            }

            // The wooden case of a simple lantern, standing on at.
            void Cased(Transform root, Vector3 at)
            {
                Box(root, at, new Vector3(0.3f, 0.05f, 0.3f));
                Box(root, at + Vector3.up * 0.42f, new Vector3(0.32f, 0.06f, 0.32f));
                foreach (float x in new[] { -0.12f, 0.12f })
                    foreach (float z in new[] { -0.12f, 0.12f }) Box(root, at + new Vector3(x, 0.21f, z), new Vector3(0.03f, 0.4f, 0.03f));
                Kit.Flame(root, at + Vector3.up * 0.2f, 0.16f, tone);
            }
        }

        static Material Bone
        {
            get
            {
                if (bone != null) return bone;
                bone = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
                bone.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.4f));
                bone.SetFloat("_Smoothness", 0.05f);
                UnityEditor.AssetDatabase.CreateAsset(bone, Kit.Generated + "/Materials/RoadLights_Bone.mat");
                return bone;
            }
        }
    }
}
