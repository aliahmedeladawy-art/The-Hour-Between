using UnityEngine;

namespace Elnemr
{
    // Both sets and the puzzle variants are on display in the editor. Restore the
    // starting state before XR or interaction components can register for play.
    [DefaultExecutionOrder(-31990), DisallowMultipleComponent]
    public sealed class StudyLayout : MonoBehaviour
    {
        public FiveCenturies game;
        public GameObject[] inactiveAtStart;

        void Awake()
        {
            foreach (var item in inactiveAtStart)
                if (item) item.SetActive(false);

            var past = game.past;
            past.SetActive(false);
            var translation = game.present.floor.position - past.floor.position;
            past.root.position += translation;
            past.lighting.position += translation;
            game.present.SetActive(true);
        }
    }
}
