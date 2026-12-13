using System.Collections;
using UnityEngine;

namespace HoursBetween
{
    public sealed class MemoryBox : MonoBehaviour
    {
        [Header("Future: portrait, window, candle")]
        public BoxCollider[] areas;
        public MeshFilter[] numerals;
        public Mesh[] roman;
        public bool shuffle = true;
        [Header("Past: Moon, Sun, Hourglass, Star, Crown, Gear")]
        public Mesh[] symbols;
        public MeshFilter[] faces;
        public Transform[] wheels;
        public Transform lid;
        public DiningTarget[] controls;
        [Min(1)] public int attempts = 3;
        public AudioClip opening, failure;
        [TextArea] public string explore = "Explore the room carefully. Remember what you see.";
        [TextArea] public string boxGoal = "Find the box beside the fireplace. Recall the marks in the ruined room.";
        [TextArea] public string retry = "Your memory has failed you. Return and look again.";
        [TextArea] public string locked = "The box by the fireplace holds the keeper's note.";
        [TextArea] public string dialHelp = "Set the symbols from left to right, then press the brass seal.";

        readonly int[] order = {0,1,2};
        readonly int[] selected = new int[3];
        readonly bool[] visited = new bool[3];
        int mistakes, count;
        public bool Explored => count == 3;
        public bool Solved { get; private set; }
        public string Progress => explore + "  " + count + "/3";
        public int Remaining => attempts - mistakes;

        void Awake()
        {
            if (shuffle)
                for (int i=2; i>0; i--)
                {
                    int j = Random.Range(0,i+1);
                    (order[i],order[j]) = (order[j],order[i]);
                }
            for (int i=0; i<3; i++) numerals[order[i]].sharedMesh = roman[i];
            ResetVisit();
        }

        public void ResetVisit()
        {
            count = mistakes = 0;
            for (int i=0;i<3;i++)
            {
                visited[i] = false;
                selected[i] = 3;
                faces[i].sharedMesh = symbols[3];
                wheels[i].localRotation = Quaternion.identity;
            }
        }

        // The tracked head and desktop camera both work, including teleport arrivals.
        public void Explore(Vector3 eye)
        {
            for (int i=0;i<3;i++)
                if (!visited[i] && areas[i].bounds.Contains(eye))
                {
                    visited[i] = true;
                    count++;
                }
        }

        public void Turn(int index)
        {
            selected[index] = (selected[index]+1)%symbols.Length;
            faces[index].sharedMesh = symbols[selected[index]];
            wheels[index].Rotate(0,0,60);
        }

        public bool Check()
        {
            for (int i=0;i<3;i++)
                if (selected[i]!=order[i]) { mistakes++; return false; }
            return true;
        }

        public IEnumerator Open()
        {
            foreach (var control in controls)
            {
                control.ray.enabled = false;
                control.hit.enabled = false;
                control.enabled = false;
            }
            for (float time=0;time<.7f;time+=Time.deltaTime)
            {
                lid.localRotation = Quaternion.Euler(Mathf.SmoothStep(0,92,time/.7f),0,0);
                yield return null;
            }
            lid.localRotation = Quaternion.Euler(92,0,0);
            Solved = true;
        }
    }
}
