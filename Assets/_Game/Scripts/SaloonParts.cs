using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// What moves on the long closed carriage, and its glass. The covered passage is stretched between the carriage and the engine, however the way bends.
    sealed class SaloonParts
    {
        readonly Transform body, engine, tail, sides, lid;
        readonly GameObject glass;
        readonly MeshRenderer[] painted;
        readonly GameObject all;
        readonly Mesh folds;
        readonly Vector3[] straight, bent;
        float tailOpen, sidesOpen, lidOpen;
        Vector3 leftWas, rightWas; // the two sides of the cab as the carriage saw them when the passage was last stretched

        internal SaloonParts(Transform body, Transform engine, EngineModels models, Func<string, Transform, Mesh, Transform> part)
        {
            this.body = body;
            this.engine = engine;
            all = new GameObject("Saloon") { hideFlags = HideFlags.DontSave, layer = body.gameObject.layer };
            all.transform.SetParent(body, false);
            tail = part("Saloon Tail Door", all.transform, models.tail);
            sides = part("Saloon Side Doors", all.transform, models.sides);
            lid = part("Saloon Hatch", all.transform, models.lid);
            lid.localPosition = SaloonShape.Lid;
            folds = UnityEngine.Object.Instantiate(models.bellows);
            folds.hideFlags = HideFlags.DontSave;
            folds.MarkDynamic();
            straight = folds.vertices;
            bent = new Vector3[straight.Length];
            var passage = part("Saloon Passage", all.transform, folds);
            painted = new[] { Of(tail), Of(sides), Of(lid), Of(passage) };
            glass = part("Saloon Glass", all.transform, models.windows).gameObject;
            glass.GetComponent<MeshRenderer>().sharedMaterial = WareModels.Now.glass;
        }
        static MeshRenderer Of(Transform one) => one.GetComponent<MeshRenderer>();

        internal void Show(bool on, Material paint)
        {
            all.SetActive(on);
            foreach (var one in painted) one.sharedMaterial = paint;
            if (on) { leftWas = Vector3.zero; Follow(true); }
        }

        /// Every frame. near: somebody is there to see it.
        internal void Follow(bool near)
        {
            if (glass.activeSelf != near) glass.SetActive(near);
            if (!near) return;
            var to = body.worldToLocalMatrix * engine.localToWorldMatrix;
            Vector3 left = to.MultiplyPoint3x4(new Vector3(-0.6f, 2.8f, EngineShape.Back)), right = to.MultiplyPoint3x4(new Vector3(0.6f, 1, EngineShape.Back));
            if ((left - leftWas).sqrMagnitude + (right - rightWas).sqrMagnitude < 0.00003f) return;
            leftWas = left;
            rightWas = right;
            for (int i = 0; i < straight.Length; i++)
            {
                Vector3 p = straight[i], a = new Vector3(p.x, p.y, SaloonShape.PassageFrom), b = to.MultiplyPoint3x4(new Vector3(p.x, p.y, EngineShape.Back - 0.02f));
                bent[i] = Vector3.LerpUnclamped(a, b, p.z / SaloonShape.Gap);
            }
            folds.SetVertices(bent);
            folds.RecalculateBounds();
        }

        internal bool Slide(bool tailTo, bool sidesTo, bool lidTo, float dt)
        {
            bool starts = false;
            void Move(ref float now, bool to, float pace) { float was = now; now = Mathf.MoveTowards(now, to ? 1 : 0, dt * pace); starts |= was != now && was == (to ? 0 : 1); }
            Move(ref tailOpen, tailTo, 2.2f);
            Move(ref sidesOpen, sidesTo, 2.2f);
            Move(ref lidOpen, lidTo, 3);
            tail.localPosition = new Vector3(-SaloonShape.TailSlides * Mathf.SmoothStep(0, 1, tailOpen), 0, 0);
            sides.localPosition = new Vector3(0, 0, -SaloonShape.SideSlides * Mathf.SmoothStep(0, 1, sidesOpen));
            lid.localRotation = Quaternion.Euler(0, 0, -105 * Mathf.SmoothStep(0, 1, lidOpen));
            return starts;
        }

        internal void Clear()
        {
            if (all != null) UnityEngine.Object.Destroy(all);
            UnityEngine.Object.Destroy(folds);
        }
    }
}
