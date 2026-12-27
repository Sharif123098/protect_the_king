using UnityEngine;

namespace ProtectTheKing
{
    /// The hound beside its keeper in the menu.
    [RequireComponent(typeof(Animal))]
    public sealed class MenuHound : MonoBehaviour
    {
        Animal body;
        Vector3 was;
        float stillSince;

        void OnEnable() { body = GetComponent<Animal>(); was = transform.position; stillSince = Time.time; }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f), made = Mathf.Min(Vector3.Distance(transform.position, was), 0.4f);
            if (dt <= 0) return;
            was = transform.position;
            if (made > 0.2f * dt) stillSince = Time.time;
            body.Tag(dt, made, Time.time > stillSince + 1.5f);
        }
    }
}
