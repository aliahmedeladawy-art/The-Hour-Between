using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Oculus.Interaction;

namespace Nour.Bedroom
{
    [DefaultExecutionOrder(200)]
    public sealed class BedroomLetter : MonoBehaviour
    {
        public BedroomPuzzle puzzle;
        public BedroomChest present;
        public BedroomJoint pastDoor, presentDoor, bedside;
        public BoxCollider paper;
        public ReadableLetter diagram;
        public Text hint, message;
        public RawImage hintButton, presentHintButton;
        public Transform board;
        public SealLever[] levers;
        public AudioSource pickup;
        public Material pastSky, presentSky;
        public Light daylight;
        public string nextScene;
        public bool HasDrawerKey { get; private set; }
        public bool HasDiagram { get; private set; }
        public bool Solved { get; private set; }
        public bool Busy { get; private set; }
        public static readonly int[] Answer = {0,3,2,1};
        public static readonly Vector2[] Directions = {Vector2.up,Vector2.right,Vector2.down,Vector2.left};
        int priority, requests;
        float notifyUntil;
        string prompt;
        bool? lastEra;
        bool Upstairs => puzzle.eyes.position.y > present.transform.position.y - .5f;

        public bool Allows(BedroomJoint joint) => !Busy && joint != pastDoor &&
            (joint != presentDoor || Solved) && (joint != bedside || HasDrawerKey);

        public bool CanTake(ReadableLetter page) => page == diagram
            ? HasDrawerKey && bedside.Opening > .48f : present.IsOpen && present.lid.Opening > .55f;

        public void Collected(ReadableLetter page)
        {
            if (!CanTake(page)) return;
            if (page == diagram) { HasDiagram = true; return; }
            if (page.gameObject != paper.gameObject || HasDrawerKey) return;
            HasDrawerKey = true;
            pickup.Play();
            Notify("Bedside drawer key added to inventory", 6);
        }

        void Notify(string text, float seconds)
        {
            message.text = text;
            message.transform.parent.gameObject.SetActive(true);
            notifyUntil = Time.time + seconds;
        }

        public void Offer(string value, int rank)
        {
            if (rank <= priority) return;
            priority = rank;
            prompt = value;
        }

        public void Describe(BedroomJoint joint)
        {
            if (joint == pastDoor) Offer("Sealed in the past", 6);
            else if (joint == presentDoor && !Solved) Offer("Locked   /   Solve the wall puzzle", 6);
            else if (joint == bedside && !HasDrawerKey) Offer("Locked   /   Bedside drawer key required", 6);
            else if (joint.chest && !joint.chest.IsOpen)
                Offer(joint.chest == present ? "Locked   /   Open the chest in the past" : "Locked   /   Find the chest key", 5);
            else if (joint == puzzle.drawer && !puzzle.Solved) Offer("Trigger   /   Enter code", 5);
            else Offer(joint.Opening > .5f ? "Trigger   /   Close" : "Trigger   /   Open", 3);
        }

        public string NextHint()
        {
            if (Solved) return Upstairs ? "Open the bedroom door." : "Return to the present and open the bedroom door.";
            if (HasDiagram) return "Match the four sliders above the chest in the present to the drawing. Hold Trigger and pull each lever.";
            if (HasDrawerKey) return "Open the bedside drawer to find the directions.";
            if (present.IsOpen || present.past.WasOpened) return "Open the chest.";
            if (present.past.IsOpen) return "Lift the lid in the past, then use the Pomander to visit the present.";
            if (Upstairs) return "Hold the Pomander and press A or X to return to the past.";
            if (puzzle.Solved) return puzzle.Held ? "Point at the chest and press Trigger to unlock it." : "Take the brass key from the desk drawer and open the chest.";
            if (++requests == 1) return "I knew a man obsessed with time. But three clocks in one room? They must mean something.";
            if (requests == 2) return "Check the numbers on the three clocks, from left to right.";
            return "Enter " + puzzle.combination + " on the desk drawer.";
        }

        public bool PointAtHint(Transform hit, bool click)
        {
            if (Busy || (hit != hintButton.transform && hit != presentHintButton.transform)) return false;
            Offer("Trigger   /   Show hint", 8);
            if (click) Notify(NextHint(), 8);
            return true;
        }

        public void CheckSeals()
        {
            if (!HasDiagram || Solved) return;
            for (int j=0;j<4;j++)
                if (!levers[j].Seated || levers[j].direction != Answer[j]) return;
            Solved = true;
            Notify("Bedroom door unlocked", 4);
        }

        void LateUpdate()
        {
            if (Busy) return;
            bool now = Upstairs;
            if (lastEra != now)
            {
                lastEra = now;
                var tint = now ? new Color(.045f,.109f,.17f,.88f) : new Color(.16f,.083f,.045f,.88f);
                hint.transform.parent.GetComponent<RawImage>().color = tint;
                message.transform.parent.GetComponent<RawImage>().color = tint;
                RenderSettings.skybox = now ? presentSky : pastSky;
                daylight.color = now ? new Color(.57f,.76f,1) : new Color(1,.87f,.68f);
                daylight.intensity = now ? .77f : 1.02f;
                RenderSettings.ambientLight = now ? new Color(.44f,.55f,.71f) : new Color(.74f,.68f,.59f);
            }
            if (Solved && presentDoor.Opening >= .94f)
            {
                Busy = true;
                presentHintButton.gameObject.SetActive(false);
                hint.transform.parent.gameObject.SetActive(false);
                Notify("CHAPTER COMPLETE", float.PositiveInfinity);
                foreach (var ray in GetComponentsInChildren<BedroomRay>()) ray.enabled = false;
                foreach (var g in FindObjectsByType<GrabInteractable>(FindObjectsSortMode.None)) g.enabled = false;
                foreach (var g in FindObjectsByType<Oculus.Interaction.HandGrab.HandGrabInteractable>(FindObjectsSortMode.None)) g.enabled = false;
                if (!string.IsNullOrWhiteSpace(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene))
                    SceneManager.LoadSceneAsync(nextScene);
                return;
            }
            if (puzzle.Pomander && puzzle.Pomander.GrabPoints != null && puzzle.Pomander.GrabPoints.Count > 0)
                Offer("A / X   Change time", 2);
            if (puzzle.Held && !present.past.IsOpen) Offer("Trigger on chest   /   Unlock", 4);
            bool keypad = puzzle.keypad.gameObject.activeSelf;
            if (keypad) Offer("Trigger   Select        B / Y   Cancel", 9);
            if (Time.time >= notifyUntil) message.transform.parent.gameObject.SetActive(false);
            var panel = hint.transform.parent.gameObject;
            if (panel.activeSelf != (prompt != null)) panel.SetActive(prompt != null);
            if (prompt != null) hint.text = prompt;
            priority = 0;
            prompt = null;
        }
    }
}