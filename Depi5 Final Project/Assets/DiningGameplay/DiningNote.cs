using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HoursBetween
{
    public sealed class DiningNote : MonoBehaviour
    {
        public AudioClip unfold, fold;
        public string vrHint = "B or Y: read note";
        public string desktopHint = "N: read note";
        public RectTransform page;
        public Text footer;
        public string controllerPrompt = "TRIGGER   /   PUT BACK";
        public string mousePrompt = "LEFT CLICK   /   PUT BACK";
        [Range(.15f,.4f)] public float pageWidth = .25f;
        Transform reader;
        int openedAt;
        public bool Reading => page && page.gameObject.activeSelf;

        public bool Shortcut(bool vr)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame) return true;
#endif
            return vr && (OVRInput.GetDown(OVRInput.RawButton.B, OVRInput.Controller.RTouch)
                       || OVRInput.GetDown(OVRInput.RawButton.Y, OVRInput.Controller.LTouch));
        }

        public void Show(DiningPlayer player)
        {
            var eye = player.Eye;
            reader = player.IsVR ? eye : null;
            if (reader)
            {
                bool right = OVRInput.GetDown(OVRInput.RawButton.B, OVRInput.Controller.RTouch);
                page.SetParent(right ? player.rig.rightHandAnchor : player.rig.leftHandAnchor, false);
                page.localScale = Vector3.one * (pageWidth / page.rect.width);
                FaceReader();
            }
            else
            {
                var cam = eye.GetComponent<Camera>();
                float height = .56f * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2);
                float fit = Mathf.Min(height / page.rect.height, height * cam.aspect / page.rect.width);
                page.SetParent(eye, false);
                page.localPosition = new Vector3(-height * cam.aspect * .13f, 0, .28f);
                page.localRotation = Quaternion.identity;
                page.localScale = Vector3.one * (fit * .68f);
            }
            footer.text = player.IsVR ? controllerPrompt : mousePrompt;
            openedAt = Time.frameCount;
            page.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (Reading && reader) FaceReader();
        }

        void FaceReader()
        {
            page.position = page.parent.position + Vector3.up * (.05f + pageWidth * .55f);
            page.rotation = Quaternion.LookRotation(page.position - reader.position, Vector3.up);
        }

        public bool Trigger(bool vr) => vr
            ? OVRInput.GetDown(OVRInput.RawButton.LIndexTrigger | OVRInput.RawButton.RIndexTrigger, OVRInput.Controller.Touch)
            : Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        public bool ShouldClose(bool vr) => Time.frameCount > openedAt && (Trigger(vr) || Shortcut(vr));
    }
}
