using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// How the carriage wears what the player has bought for it, on the road as in the menu. Everything that stands still becomes one mesh, and wheels and hubs are joined, so that a carriage full of fittings costs two draws more than a bare one. Joined only when something else is chosen.
    sealed class CartFittings : MonoBehaviour
    {
        internal static readonly Vector3 BellAt = new Vector3(0.8f, 3.5f, 1.17f);
        static readonly Shelf[] fixedOnes = { Shelf.Springs, Shelf.Front, Shelf.Roof, Shelf.Aboard };

        readonly Transform[] wheels = new Transform[4];
        readonly Mesh[] usual = new Mesh[4], joined = new Mesh[4];
        MeshFilter still, moves;
        Mesh whole;
        string worn = "";
        Goods roof;
        float swing, swings;

        internal static CartFittings On(Transform body) => body.TryGetComponent<CartFittings>(out var one) ? one : body.gameObject.AddComponent<CartFittings>();

        /// The crossbow on the roof, or null.
        internal Transform Bow => roof != null && roof.Bolt > 0 && moves != null ? moves.transform : null;

        internal void Dress()
        {
            string wears = "";
            for (var shelf = Shelf.Wheels; shelf <= Shelf.Aboard; shelf++) wears += Purse.Worn(shelf).Number;
            if (still != null) still.GetComponent<MeshRenderer>().sharedMaterial = Paints.Lacquer(WareModels.Now.figure);
            if (moves != null) moves.GetComponent<MeshRenderer>().sharedMaterial = Paints.Lacquer(WareModels.Now.figure);
            if (wears == worn || worn == "" && wears.Trim('0') == "") return;
            var models = WareModels.Now;
            if (models == null || models.fittings == null || models.fittings.Length == 0) return;
            worn = wears;
            roof = Purse.Worn(Shelf.Roof);
            Wheels(Purse.Worn(Shelf.Wheels), Purse.Worn(Shelf.Hubs));

            int many = 0;
            var parts = new CombineInstance[fixedOnes.Length];
            foreach (var shelf in fixedOnes) { var mesh = models.Fitting(shelf, Purse.Worn(shelf).Number); if (mesh != null) parts[many++] = new CombineInstance { mesh = mesh, transform = Matrix4x4.identity }; }
            if (many > 0)
            {
                System.Array.Resize(ref parts, many);
                if (still == null) still = Part("Fittings");
                if (whole == null) whole = new Mesh { name = "Fittings", hideFlags = HideFlags.DontSave };
                whole.Clear();
                whole.CombineMeshes(parts, true, true);
                still.sharedMesh = whole;
            }
            if (still != null) still.gameObject.SetActive(many > 0);

            var turning = models.Fitting(Shelf.Roof, roof.Number, true);
            if (turning != null)
            {
                if (moves == null) moves = Part("Fitting that moves");
                moves.sharedMesh = turning;
                moves.transform.localPosition = CartShape.RoofPivot(roof.Number);
                moves.transform.localRotation = Quaternion.identity;
            }
            if (moves != null) moves.gameObject.SetActive(turning != null);
            enabled = roof.Heart > 0;
        }

        /// Front left, front right, rear left, rear right. The hubs of the left side are turned round.
        void Wheels(Goods wheel, Goods hub)
        {
            var models = WareModels.Now;
            if (wheels[0] == null)
            {
                int n = 0;
                foreach (Transform part in transform) if (part.name == "Wheel" && n < 4) { usual[n] = part.GetComponent<MeshFilter>().sharedMesh; wheels[n++] = part; }
                if (n < 4) { wheels[0] = null; return; }
            }
            var spikes = models.Fitting(Shelf.Hubs, hub.Number);
            for (int i = 0; i < 4; i++)
            {
                bool rear = wheels[i].localPosition.z < 0, left = wheels[i].localPosition.x < 0;
                var bare = wheel.Number == 0 && spikes == null ? usual[i] : models.Fitting(Shelf.Wheels, wheel.Number, rear);
                if (spikes != null)
                {
                    if (joined[i] == null) joined[i] = new Mesh { name = "Wheel and Hub", hideFlags = HideFlags.DontSave };
                    joined[i].Clear();
                    joined[i].CombineMeshes(new[] { new CombineInstance { mesh = bare, transform = Matrix4x4.identity }, new CombineInstance { mesh = spikes, transform = Matrix4x4.Rotate(Quaternion.Euler(0, left ? 180 : 0, 0)) } }, true, true);
                    bare = joined[i];
                }
                wheels[i].GetComponent<MeshFilter>().sharedMesh = bare;
            }
        }

        MeshFilter Part(string name)
        {
            var part = new GameObject(name) { hideFlags = HideFlags.DontSave };
            part.transform.SetParent(transform, false);
            part.layer = gameObject.layer;
            var drawn = part.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = Paints.Lacquer(WareModels.Now.figure);
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part.AddComponent<MeshFilter>();
        }

        /// The banners hang from their bars and swing in the wind.
        void LateUpdate()
        {
            if (moves == null || roof == null || roof.Heart <= 0) { enabled = false; return; }
            float t = Time.time, to = -5 - 9 * FogWeather.Gust + 5 * Mathf.Sin(t * 1.3f) * Mathf.PerlinNoise(t * 0.4f, 2) + 2 * Mathf.Sin(t * 2.9f + 1);
            swings += ((to - swing) * 14 - swings * 3) * Mathf.Min(Time.deltaTime, 0.05f);
            swing += swings * Mathf.Min(Time.deltaTime, 0.05f);
            moves.transform.localRotation = Quaternion.Euler(-swing, 0, 0);
        }

        void OnDestroy() { if (whole != null) Destroy(whole); foreach (var one in joined) if (one != null) Destroy(one); }

        /// For pictures in the editor: with these numbers, one of each shelf from Wheels on.
        internal static void Rehearse(Transform body, string numbers)
        {
            var one = On(body);
            one.worn = "x";
            var before = new Goods[numbers.Length];
            for (int i = 0; i < numbers.Length; i++)
            {
                before[i] = Purse.Worn(Shelf.Wheels + i);
                Purse.Try(Goods.Of(Shelf.Wheels + i, numbers[i] - '0'));
            }
            one.Dress();
            foreach (var ware in before) Purse.Try(ware);
        }
    }
}
