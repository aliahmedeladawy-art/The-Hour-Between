using Oculus.Interaction;
using UnityEngine;

namespace Nour.Bedroom
{
    // Both controller rays and direct grabs drive the same Meta Grabbable.
    // Keep the authored upright pose while held, leaving the animated children alone.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Grabbable))]
    public sealed class BomanderUpright : MonoBehaviour, ITransformer
    {
        IGrabbable item;
        Quaternion upright;
        internal Transform KeyViewer { get; set; }

        public void Initialize(IGrabbable grabbable)
        {
            item = grabbable;
            upright = Quaternion.Euler(0f, item.Transform.eulerAngles.y, 0f);
        }

        public void BeginTransform() => UpdateTransform();

        public void UpdateTransform()
        {
            if (item.GrabPoints.Count == 0) return;
            // The imported key runs along local Y. Show its broad side across the view.
            var orientation = KeyViewer ? Quaternion.LookRotation(-KeyViewer.forward, KeyViewer.right) : upright;
            item.Transform.SetPositionAndRotation(item.GrabPoints[0].position, orientation);
        }

        public void EndTransform() { }
    }
}
