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
            return "saved " + Path + ", " + points + " points";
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

        static void Show(GameObject on, Mesh mesh, Material material)
        {
            on.AddComponent<MeshFilter>().sharedMesh = mesh;
            on.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
