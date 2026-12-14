using System.Collections;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;
using UnityEngine.UI;

namespace Nour.Bedroom
{
    public sealed class BedroomPuzzle : MonoBehaviour
    {
        public Transform eyes;
        public BedroomLetter letter;
        public BedroomJoint drawer;
        public GameObject dial;
        public AnimationClip turn;
        public AudioSource click;
        public Grabbable key;
        public Canvas keypad;
        public Text display;
        public Image[] keys;
        public BedroomChest[] chests;
        public string combination = "198";
        const string Layout = "123456789<0X";
        string input = "";
        bool solving, solved, released, picked;
        public bool Solved => solved || solving;
        Vector3 start, recovery;
        Rigidbody body;
        public bool KeyAccessible => released;
        public bool Held => released && key.GrabPoints != null && key.GrabPoints.Count > 0;

        BedroomRay[] rays;
        internal Grabbable Pomander { get; private set; }

        void DropKey()
        {
            foreach (var ray in rays) ray.Drop(key);
            foreach (var controller in key.GetComponent<GrabInteractable>().SelectingInteractors)
                controller.ForceRelease();
            foreach (var hand in key.GetComponent<HandGrabInteractable>().SelectingInteractors)
                hand.ForceRelease();
        }

        void Awake()
        {
            rays = GetComponentsInChildren<BedroomRay>(true);
            Pomander = GetComponent<BedroomTimeTravel>().Pomander;
            key.InjectOptionalRigidbody(key.GetComponent<Rigidbody>());
            key.GetComponent<GrabInteractable>().InjectRigidbody(key.GetComponent<Rigidbody>());
            key.GetComponent<GrabInteractable>().InjectOptionalPointableElement(key);
            key.GetComponent<HandGrabInteractable>().InjectRigidbody(key.GetComponent<Rigidbody>());
            key.GetComponent<HandGrabInteractable>().InjectOptionalPointableElement(key);
            foreach (var chest in chests) chest.Unlocked += DropKey;
            body = key.GetComponent<Rigidbody>();
            start = drawer.transform.InverseTransformPoint(key.transform.position);
            keypad.gameObject.SetActive(false);
            turn.SampleAnimation(dial, 0);
        }

        public bool Allow(BedroomJoint joint)
        {
            if (letter && letter.Busy) return false;
            if (joint != drawer || solved) return true;
            if (!solving && !keypad.gameObject.activeSelf)
            {
                input = "";
                Refresh();
                keypad.transform.SetPositionAndRotation(eyes.position + eyes.forward * .68f, eyes.rotation);
                keypad.gameObject.SetActive(true);
            }
            return false;
        }

        public bool Point(Ray ray, bool select, out Vector3 end)
        {
            end = ray.GetPoint(1);
            if (!keypad.gameObject.activeSelf) return false;
            var panel = keypad.transform;
            if (!new Plane(panel.forward, panel.position).Raycast(ray, out float t) || t > 3) return true;
            end = ray.GetPoint(t);
            // Cover gaps between buttons, with a small margin around the outer row.
            var local = panel.InverseTransformPoint(end);
            int closest = -1;
            float best = float.PositiveInfinity;
            for (int i = 0; i < keys.Length; i++)
            {
                var r = keys[i].rectTransform;
                Vector2 delta = local - r.localPosition;
                if (Mathf.Abs(delta.x) > r.rect.width * .73f ||
                    Mathf.Abs(delta.y) > r.rect.height * .73f || delta.sqrMagnitude >= best) continue;
                closest = i;
                best = delta.sqrMagnitude;
            }
            if (closest >= 0)
            {
                end = keys[closest].transform.position;
                if (select) Press(Layout[closest]);
            }
            return true;
        }

        void Refresh()
        {
            display.color = new Color(1,.82f,.5f);
            display.text = string.Join("  ", input.PadRight(3, '_').ToCharArray());
        }

        void Press(char digit)
        {
            if (digit == 'X') { keypad.gameObject.SetActive(false); return; }
            if (digit == '<') input = input.Length > 0 ? input.Substring(0,input.Length-1) : "";
            else input += digit;
            Refresh();
            if (input.Length < 3) return;
            if (input != combination)
            {
                input = "";
                display.color = new Color(1,.34f,.25f);
                display.text = "TRY AGAIN";
                return;
            }
            keypad.gameObject.SetActive(false);
            StartCoroutine(Unlock());
        }

        IEnumerator Unlock()
        {
            solving = true;
            click.Play();
            for (float t=0; t<turn.length; t+=Time.deltaTime)
            {
                turn.SampleAnimation(dial,t);
                yield return null;
            }
            turn.SampleAnimation(dial,turn.length-.001f);
            solved = true;
            drawer.Open();
        }

        void LateUpdate()
        {
            if (keypad.gameObject.activeSelf && (OVRInput.GetDown(OVRInput.RawButton.B | OVRInput.RawButton.Y)
                || Vector3.Distance(eyes.position,keypad.transform.position) > 1.2f))
                keypad.gameObject.SetActive(false);
            if (!key.gameObject.activeInHierarchy) return;
            if (!picked && !Held)
            {
                key.transform.position = drawer.transform.TransformPoint(start);
                if (!solved || drawer.Opening < .52f)
                {
                    released = false;
                    key.GetComponent<Collider>().enabled = false;
                    return;
                }
                recovery = key.transform.position;
                released = true;
                // Keep the key on its display rest until the first selection.

                key.GetComponent<Collider>().enabled = true;
            }
            if (Held)
            {
                picked = true;
                foreach (var chest in chests)
                    if (chest.isActiveAndEnabled && chest.TryKey(key.transform.position)) break;
            }
            else if (picked && body.isKinematic)
            {
                body.isKinematic = false;
                body.useGravity = true;
            }
            else if (picked && body.position.y < recovery.y - 2f)
            {
                body.position = recovery;
                body.linearVelocity = body.angularVelocity = Vector3.zero;
            }
        }

        public void Travel(Vector3 offset, bool roomChange = false)
        {
            keypad.gameObject.SetActive(false);
            if (roomChange)
            {
                if (Held) recovery = eyes.position + Vector3.down*.3f;
                return;
            }
            foreach (var page in FindObjectsByType<ReadableLetter>(FindObjectsSortMode.None))
                if (page.Held) page.transform.position += offset;
            if (!Held) return;
            key.transform.position += offset;
            recovery = eyes.position + Vector3.down*.3f;
        }
    }
}