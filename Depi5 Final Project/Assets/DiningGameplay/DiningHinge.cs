using System.Collections;
using UnityEngine;

namespace HoursBetween
{
    public sealed class DiningHinge : MonoBehaviour
    {
        public Transform[] movingParts;
        [Range(-120, 120)] public float openAngle = 85;
        [Min(.1f)] public float duration = .65f;

        public void AttachParts()
        {
            foreach (var part in movingParts) part.SetParent(transform, true);
        }

        public IEnumerator Open()
        {
            var start = transform.rotation;
            var end = Quaternion.AngleAxis(openAngle, Vector3.up) * start;
            for (float t = 0; t < 1; t += Time.deltaTime / duration)
            {
                transform.rotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            transform.rotation = end;
        }
    }
}
