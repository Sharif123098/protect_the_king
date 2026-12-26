using System.Collections;
using UnityEngine;

namespace ProtectTheKing
{
    /// A straw man to try the attack order on. Gets up again after a while.
    [RequireComponent(typeof(Threat), typeof(Figure))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] float backUpAfter = 12;
        Threat threat;
        Figure figure;

        void Awake()
        {
            threat = GetComponent<Threat>();
            figure = GetComponent<Figure>();
            threat.Struck += from => { if (threat.Alive) figure.Play(Gesture.Hit); };
            threat.Fell += () => StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            figure.Play(Gesture.Die);
            yield return new WaitForSeconds(backUpAfter);
            threat.Restore();
            figure.Rise();
        }
    }
}
