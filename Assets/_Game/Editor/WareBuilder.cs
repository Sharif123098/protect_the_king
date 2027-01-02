using UnityEditor;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Makes the goods of the shop and the marks on the carriage: Assets/_Game/Resources/Wares.asset. Needed again only when WareShape has changed or "characters" was run.
    static class WareBuilder
    {
        const string Folder = "Assets/_Game/Resources", Path = Folder + "/" + WareModels.At + ".asset";

        [BridgeCommand("wares")]
        public static string Build()
        {
            const string looks = "Assets/_Game/Characters/Figures/";
            var figure = AssetDatabase.LoadAssetAtPath<Material>(looks + "Figure.mat");
            if (figure == null) return "ERROR no " + looks + "Figure.mat, run characters first";
            Kit.EnsureFolder(Folder);
            var all = AssetDatabase.LoadAssetAtPath<WareModels>(Path);
            bool fresh = all == null;
            if (fresh) { all = ScriptableObject.CreateInstance<WareModels>(); AssetDatabase.CreateAsset(all, Path); }
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(Path)) if (old != all && old != null) Object.DestroyImmediate(old, true);

            int points = 0;
            Mesh Add(Mesh mesh)
            {
                points += mesh.vertexCount;
                mesh.UploadMeshData(false);
                AssetDatabase.AddObjectToAsset(mesh, all);
                return mesh;
            }
            all.blades = new[] { null, Add(WareShape.Blade(1)), Add(WareShape.Blade(2)), Add(WareShape.Blade(3)), Add(WareShape.Blade(4)) };
            all.bows = new[] { null, Add(WareShape.Bow(1)), Add(WareShape.Bow(2)), Add(WareShape.Bow(3)) };
            all.guns = new[] { null, Add(WareShape.Gun(1)), Add(WareShape.Gun(2)), Add(WareShape.Gun(3)) };
            all.irons = new[] { null, Add(WareShape.Iron(1)), Add(WareShape.Iron(2)) };
            all.panes = new[] { Add(WareShape.Pane(0)), Add(WareShape.Pane(1)), Add(WareShape.Pane(2)) };
            all.scars = new[] { Add(WareShape.Scar(0, false)), Add(WareShape.Scar(1, false)), Add(WareShape.Scar(2, false)), Add(WareShape.Scar(0, true)), Add(WareShape.Scar(1, true)), Add(WareShape.Scar(2, true)) };
            all.fittings = new Mesh[WareModels.Places];
            for (var shelf = Shelf.Wheels; shelf <= Shelf.Aboard; shelf++)
                foreach (var ware in Goods.All)
                    if (ware.Shelf == shelf) foreach (bool second in new[] { false, true }) { var mesh = CartShape.Of(shelf, ware.Number, second); if (mesh != null) all.fittings[WareModels.PlaceOf(shelf, ware.Number, second)] = Add(mesh); }
            all.shoe = Add(EngineShape.Shoe());
            all.potion = Add(WareShape.Potion());
            all.sword = Add(SwordShape.Hand()); all.sword.name = "Ware Blade 0";
            all.bow = Add(ArmsShape.Bow()); all.bow.name = "Ware Bow 0";
            all.gun = Add(ArmsShape.Gun()); all.gun.name = "Ware Gun 0";
            all.figure = figure;
            Material Own(string name, Material made) { made.name = name; AssetDatabase.AddObjectToAsset(made, all); return made; }
            all.glass = Own("Glass", OrderMarker.GlowMaterial(Color.white));
            all.glass.renderQueue = 3010;
            all.hand = Own("Hand", new Material(Shader.Find("ProtectTheKing/Sword")));
            all.hand.SetTexture("_BaseMap", figure.GetTexture("_BaseMap"));
            all.hand.SetTexture("_GrainMap", Grain.Map);
            EditorUtility.SetDirty(all);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(Path);
            return "saved " + Path + ", " + points + " points; " + Engine();
        }

        static string Engine()
        {
            const string path = Folder + "/" + EngineModels.At + ".asset";
            var all = AssetDatabase.LoadAssetAtPath<EngineModels>(path);
            if (all == null) { all = ScriptableObject.CreateInstance<EngineModels>(); AssetDatabase.CreateAsset(all, path); }
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(path)) if (old != all && old != null) Object.DestroyImmediate(old, true);
            int points = 0;
            Mesh Add(Mesh mesh) { points += mesh.vertexCount; mesh.UploadMeshData(false); AssetDatabase.AddObjectToAsset(mesh, all); return mesh; }
            all.body = Add(CartBody.Body("Cart behind the Engine", true, true));
            all.hull = Add(EngineShape.Hull("Engine Hull"));
            all.closed = Add(EngineShape.ClosedHull("Engine Closed Hull"));
            all.glass = Add(EngineShape.Glass("Engine Glass"));
            all.saloon = Add(SaloonShape.Body("Saloon"));
            all.windows = Add(SaloonShape.Glass("Saloon Glass"));
            all.tail = Add(SaloonShape.TailDoor("Saloon Tail Door"));
            all.sides = Add(SaloonShape.SideDoors("Saloon Side Doors"));
            all.lid = Add(SaloonShape.LidMesh("Saloon Hatch"));
            all.bellows = Add(SaloonShape.Bellows("Saloon Passage"));
            all.great = Add(EngineShape.Wheels("Engine Driving Wheels", true));
            all.small = Add(EngineShape.Wheels("Engine Small Wheels", false));
            all.rod = Add(EngineShape.Rod("Engine Rod"));
            EditorUtility.SetDirty(all);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);
            return "saved " + path + ", " + points + " points";
        }

        /// Pictures of all weapons, as they are held and from the side, and of the carriage with glass, iron and wounds.
        [BridgeCommand("wareshots")]
        static string Shots() => FigureShots.Render("Temp/ptk_wares.png", 24, 34, (i, put, eye, palette) =>
        {
            if (i < 11)
            {
                var go = put("Weapon");
                Mesh mesh = i < 4 ? WareShape.Blade(i + 1) : i < 7 ? WareShape.Bow(i - 3) : i < 10 ? WareShape.Gun(i - 6) : WareShape.Potion();
                Show(go, mesh, palette[0]);
                go.transform.rotation = i < 4 ? Quaternion.LookRotation(new Vector3(0.75f, 0.66f, 0), new Vector3(-0.66f, 0.75f, 0)) : i < 7 ? Quaternion.Euler(0, 75, 0) : i < 10 ? Quaternion.Euler(-14, 90, 0) : Quaternion.identity;
                FigureShots.Aim(eye, go.transform.TransformPoint(mesh.bounds.center), mesh.bounds.extents.magnitude * (i == 10 ? 4.5f : 3.5f), 0.05f);
                return null;
            }
            var cart = put("Cart").AddComponent<Cart>();
            cart.Build(palette, 0);
            int k = i - 11;
            cart.Rehearse(k < 2 ? 0 : k < 5 ? 1 : 2, k % 4 == 0 ? 1 : k % 4 == 1 ? 0.7f : k % 4 == 2 ? 0.4f : 0.05f);
            float turn = new[] { 250f, 290, 90, 60, 215, 130 }[k % 6];
            var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
            var at = new Vector3(0, 1.75f, 0);
            eye.fieldOfView = 40;
            eye.transform.position = at - way * 6.2f + Vector3.up * (k % 5 == 3 ? 3 : 0.9f);
            eye.transform.LookAt(at);
            return null;
        });

        /// The carriage with everything that can be fixed to it, from all sides. Run "wares" first.
        [BridgeCommand("fittingshots")]
        static string Fittings() => FigureShots.Render("Temp/ptk_fittings.png", 18, 34, (i, put, eye, palette) =>
        {
            var (numbers, turn, up, far, at) = shots[i];
            var cart = put("Cart").AddComponent<Cart>();
            cart.Build(palette, 0);
            CartFittings.Rehearse(cart.Hull, numbers);
            var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
            eye.transform.position = at - way * far + Vector3.up * up;
            eye.transform.LookAt(at);
            return null;
        });
        static readonly Vector3 whole = new Vector3(0, 1.9f, 0.6f), wheel = new Vector3(1.1f, 0.6f, -1.72f), nose = new Vector3(0, 1.8f, 2.6f), top = new Vector3(0, 3.5f, 1), tail = new Vector3(0, 3, -1.8f);
        static readonly (string numbers, float turn, float up, float far, Vector3 at)[] shots =
        {
            ("112111", 215, 1.4f, 11, whole), ("211122", 125, 1.4f, 11, whole), ("112122", 270, 0.5f, 11, whole), ("212121", 90, 0.5f, 11, whole), ("112111", 180, 0.6f, 9, whole), ("112111", 0, 0.8f, 9, whole),
            ("112111", 300, 0.5f, 3, wheel), ("211111", 300, 0.5f, 3, wheel), ("001111", 240, 0.5f, 3, wheel), ("112111", 235, 0.4f, 4.5f, nose), ("112111", 180, 0.4f, 4.5f, nose), ("112121", 200, 1, 4, top),
            ("112121", 140, 1.5f, 4, top), ("112111", 20, 0.4f, 5, tail), ("112111", 330, 1, 5, tail), ("110002", 270, 0.1f, 5, new Vector3(1, 0.7f, 0.1f)), ("112122", 235, 0.2f, 5, new Vector3(1, 0.8f, 1)), ("112121", 180, 6, 7, whole)
        };

        /// The steam engine before the carriage, from all sides and from every place where one can stand on it, with the wheels always a little further. Run "wares" first.
        [BridgeCommand("engineshots")]
        static string Engines() => Engines(1, "Temp/ptk_engine.png", engines);
        /// The same for the closed one.
        [BridgeCommand("closedshots")]
        static string Closed() => Engines(2, "Temp/ptk_closed.png", engines);

        /// The long carriage behind it: from outside, its three rooms, the ladder, and what one sees from the roof.
        [BridgeCommand("saloonshots")]
        static string Saloon() => Engines(2, "Temp/ptk_saloon.png", rooms);

        static string Engines(int number, string file, (Vector3 from, Vector3 to, float hitch)[] views) => FigureShots.Render(file, views.Length, 34, (i, put, eye, palette) =>
        {
            var (from, to, hitch) = views[i];
            var cart = put("Cart").AddComponent<Cart>();
            cart.Build(palette, 0);
            var man = put("Coachman").AddComponent<Figure>();
            man.Setup(Role.Coachman, Duty.Shield, 0);
            man.Build(palette);
            cart.Seat(man);
            cart.Rehearse(hitch, i * 0.23f, number);
            for (float t = 0; t < 1; t += 0.05f) man.Rehearse(0.05f);
            eye.fieldOfView = from.y > 2.2f && from.magnitude < 5 || views == rooms && i > 3 ? 68 : 40;
            eye.transform.position = from;
            eye.transform.LookAt(to);
            return null;
        });
        static readonly (Vector3 from, Vector3 to, float hitch)[] rooms =
        {
            (new Vector3(6, 3, -9), new Vector3(0, 1.9f, 0), 0), (new Vector3(-10, 3.4f, 1), new Vector3(0, 2, 1), 0), (new Vector3(0.5f, 1.8f, -6), new Vector3(0.3f, 2, 0), 0), (new Vector3(8, 6, 7), new Vector3(0, 2, 1), 18),
            (new Vector3(-0.4f, 2.6f, -2.4f), new Vector3(0.9f, 1.9f, -1.9f), 0), (new Vector3(0.42f, 2.6f, -1.1f), new Vector3(-0.3f, 1.7f, 1), 0), (new Vector3(0.1f, 2.6f, 0.85f), new Vector3(0.3f, 1.8f, -1.2f), 0), (new Vector3(0.4f, 2.6f, 1.4f), new Vector3(0, 2, 3.3f), 0),
            (new Vector3(0, 4.85f, -2), new Vector3(0, 4, 3), 0), (new Vector3(0, 4.85f, 2), new Vector3(0, 4.2f, 8), 0), (new Vector3(0, 4.85f, 1), new Vector3(0.4f, 3.2f, -2.2f), 0), (new Vector3(0.56f, 2.6f, -2.1f), new Vector3(0.8f, 4, -2.05f), 0)
        };
        static readonly Vector3 middle = new Vector3(0, 1.5f, 2.6f);
        static readonly (Vector3 from, Vector3 to, float hitch)[] engines =
        {
            (new Vector3(9, 3, 7), middle, 0), (new Vector3(-9, 2.5f, 8), middle, 0), (new Vector3(9.5f, 1.8f, 2.5f), middle, 0), (new Vector3(-7, 4.5f, -5), middle, 0), (new Vector3(0.5f, 2, 13), middle, 0), (new Vector3(0, 11, 2.5f), middle, 24),
            (new Vector3(4.2f, 2, 6.8f), new Vector3(0.6f, 1.2f, 4.9f), 0), (new Vector3(4, 2.4f, 0.8f), new Vector3(0, 1.3f, 3.2f), -24), (new Vector3(-3.8f, 2, 3.4f), new Vector3(0, 1.7f, 3.8f), 0), (new Vector3(0.4f, 2.65f, 1.6f), new Vector3(0, 1.9f, 4.4f), 0), (new Vector3(0.36f, 2.62f, 3.85f), new Vector3(0.3f, 1.9f, 9), 0), (new Vector3(0.1f, 2.6f, 3.2f), new Vector3(0, 1.5f, 4.4f), 0)
        };

        static void Show(GameObject on, Mesh mesh, Material material)
        {
            on.AddComponent<MeshFilter>().sharedMesh = mesh;
            on.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
