using UnityEngine;
namespace Nour.Bedroom
{
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class WindowAtmosphere : MonoBehaviour
    {
        public Transform window;
        [Range(.2f,2)] public float width=.89f, height=1.78f;
        public Vector3 direction=new Vector3(-.93f,-.39f,-.16f);
        [Range(1,5)] public float depth=4;
        [Range(1,600)] public int count=95;
        public int seed=198;
        [Range(.002f,.03f)] public float minSize=.006f, maxSize=.019f;
        [Range(3,5)] public int rays=4;
        public float floorY;
    }
}