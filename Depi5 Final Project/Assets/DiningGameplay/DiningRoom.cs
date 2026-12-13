using System.Collections;
using UnityEngine;

namespace HoursBetween
{
    public sealed class DiningRoom : MonoBehaviour
    {
        [Header("Room and player")]
        public Transform past, future, pastExit;
        public GameObject[] pastLights, futureLights;
        public DiningPlayer player;
        public DiningDisplay display;
        public DiningHinge exit;
        [Header("Puzzle")]
        public DiningSafe safe;
        public MemoryBox memory;
        public PomanderWatch watch;
        public DiningTarget bottle, note, clock, exitDoor;
        public DiningTarget[] engravings;
        public Transform cork, bottleBand, rug, roomShell, diningTable;
        public Transform[] exitHandles;
        public Color futureSky = new(.43f,.56f,.73f);
        public Color futureWalls = new(.37f,.43f,.53f);
        public Color pastSky = new(.67f,.66f,.62f);
        public Color pastWalls = new(.55f,.45f,.34f);


        [System.Serializable]
        public class PlayerInstructions
        {
            [TextArea] public string futureGoal="Look at the diners. Press A or X to visit the past.";
            [TextArea] public string returnedGoal="Use the key on the exit door.";
            [TextArea] public string complete="Dining room complete.";
            [TextArea] public string returnGoal="Press A or X to return with the key.";
            [TextArea] public string openGoal="Take the key from the open safe.";
            [TextArea] public string bottleGoal="Examine the bottle on the dining table.";
            [TextArea] public string noteGoal="Press B or Y to read the keeper's note.";
            [TextArea] public string laptopNoteGoal="Press N to read the keeper's note.";
            [TextArea] public string searchGoal="Follow the note. Inspect the safe and set the three dials.";
        }
        public PlayerInstructions instructions=new PlayerInstructions();

        enum Phase { Future, Past, Returned, Finished }
        Phase phase;
        bool busy, opened, hasKey, readNote, examinedBottle;
        string currentMessage;
        float messageUntil;

        public DiningNote letter;
        [Header("Puzzle sounds")]
        public AudioClip wrong, unlock, doorSwing, wind, timeShift, doorResistance;
        public void InspectDetail(DiningTarget detail)
        {
            if (!busy && !letter.Reading) Feedback(detail);
        }
        int closedAt = -1;

        void Start()
        {
            // The two sets are side by side for editing. Match their doorways for play.
            Vector3 offset = exitDoor.GetComponent<Renderer>().bounds.center
                           - pastExit.GetComponent<Renderer>().bounds.center;
            past.position += offset;
            foreach (var lamp in pastLights) lamp.transform.position += offset;
            foreach (var engraving in engravings)
            {
                engraving.transform.position += offset;
                engraving.transform.SetParent(past, true);
            }
            safe.submit.transform.position += offset;
            cork.SetParent(bottle.transform, true);
            bottleBand.SetParent(bottle.transform, true);
            bottle.GetComponent<DiningPickup>().RememberPlace();
            safe.Initialize();
            exit.AttachParts();
            SetPast(false);
            player.Initialize();
            display.Initialize(player);
#if UNITY_EDITOR
            instructions.noteGoal += " (N on keyboard)";
            letter.vrHint += " / N";
            letter.controllerPrompt = "TRIGGER OR N   /   CLOSE";
#endif
        }

        public void ExamineBottle()
        {
            if (busy || phase != Phase.Past || letter.Reading) return;
            examinedBottle = true;
            Feedback(bottle);
        }

        public void ReadNote()
        {
            if (!memory.Solved || !examinedBottle || busy || winding || phase != Phase.Past || letter.Reading || Time.frameCount == closedAt) return;
            display.sound.PlayOneShot(letter.unfold, .83f);
            readNote = true;
            currentMessage = null;
            player.Release();
            letter.Show(player);
            display.panel.gameObject.SetActive(false);
            foreach (var t in player.targets) if (t.ray) t.ray.enabled = false;
        }

        bool CanUseBox()
        {
            if (phase != Phase.Past || busy || memory.Solved || letter.Reading) return false;
            if (examinedBottle) return true;
            Say(instructions.bottleGoal,3);
            return false;
        }

        public void TurnSymbol(int index)
        {
            if (!CanUseBox()) return;
            memory.Turn(index);
            Say(memory.dialHelp, 3);
        }

        public void CheckSymbols()
        {
            if (!CanUseBox()) return;
            if (memory.Check()) { StartCoroutine(RevealNote()); return; }
            display.sound.PlayOneShot(memory.failure);
            if (memory.Remaining > 0)
                Say("The seal holds. Attempts left: " + memory.Remaining, 3);
            else StartCoroutine(RetryVisit());
        }

        IEnumerator RevealNote()
        {
            busy = true;
            display.sound.PlayOneShot(memory.opening);
            yield return memory.Open();
            busy = false;
            currentMessage = null;
            display.panel.gameObject.SetActive(true);
        }

        IEnumerator RetryVisit()
        {
            busy = true;
            player.Release();
            Say(memory.retry, 4);
            yield return new WaitForSeconds(2.6f);
            display.sound.PlayOneShot(timeShift);
            yield return display.Fade(0,1);
            bottle.GetComponent<DiningPickup>().ReturnHome();
            memory.ResetVisit();
            examinedBottle = false;
            phase = Phase.Future;
            SetPast(false);
            currentMessage = null;
            yield return display.Fade(1,0);
            busy = false;
        }

        bool SafeReady()
        {
            if (busy || phase != Phase.Past || letter.Reading || opened) return false;
            if (memory.Solved && readNote) return true;
            Say(examinedBottle ? memory.locked : instructions.bottleGoal, 3);
            return false;
        }

        public void ReadDigit(int index)
        {
            if (!SafeReady()) return;
            var clue = engravings[index];
            Say(clue.feedback + safe.Combination[index] + ".", clue.seconds);
        }

        public void InspectSafe()
        {
            if (!SafeReady()) return;
            safe.ShowControls(true);
            Feedback(safe.GetComponent<DiningTarget>());
        }

        public void TurnDial(int index)
        {
            if (!SafeReady()) return;
            safe.Turn(index);
            Feedback(safe.dials[index]);
        }

        public void Submit()
        {
            if (!SafeReady()) return;
            if (!safe.Correct)
            {
                Say(safe.wrongCode, 4);
                display.sound.PlayOneShot(wrong);
                return;
            }
            StartCoroutine(OpenSafe());
        }

        IEnumerator OpenSafe()
        {
            opened = true;
            safe.ShowControls(false);
            display.sound.PlayOneShot(unlock);
            yield return safe.door.Open();
            safe.key.gameObject.SetActive(true);
            Say(safe.openedMessage, 4);
        }

        public void TakeKey()
        {
            if (!opened || hasKey) return;
            hasKey = true;
            Feedback(safe.key);
            StartCoroutine(StowKey());
        }

        IEnumerator StowKey()
        {
            yield return null;
            safe.key.gameObject.SetActive(false);
        }

        public void UseDoor()
        {
            if (busy || phase == Phase.Finished) return;
            if (phase != Phase.Returned) { display.sound.PlayOneShot(doorResistance); Feedback(exitDoor); return; }
            phase = Phase.Finished;
            display.sound.PlayOneShot(doorSwing);
            StartCoroutine(FinishRoom());
            Say(instructions.complete, 10);
        }

        IEnumerator FinishRoom()
        {
            busy = true;
            yield return exit.Open();
            yield return new WaitForEndOfFrame();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        bool winding;
        void Travel()
        {
            if (busy || phase == Phase.Returned || phase == Phase.Finished) return;
            if (phase == Phase.Future && !memory.Explored) { Say(memory.Progress, 2); return; }
            if (phase == Phase.Past && !hasKey) { Feedback(clock); return; }
            StartCoroutine(WindWatch());
        }

        IEnumerator WindWatch()
        {
            winding = true;
            display.sound.PlayOneShot(wind);
            float time = 0;
            while (time < watch.opening.length)
            {
                watch.Pose(time);
                yield return null;
                time += Time.deltaTime * watch.playbackSpeed;
            }
            winding = false;
            watch.Pose(watch.opening.length);
            yield return Transition();
        }

        IEnumerator Transition()
        {
            busy = true;
            player.Release();
            display.sound.PlayOneShot(timeShift);
            yield return display.Fade(0, 1);
            bool toPast = phase == Phase.Future;
            phase = toPast ? Phase.Past : Phase.Returned;
            SetPast(toPast);
            watch.ResetPose();
            currentMessage = null;
            yield return display.Fade(1, 0);
            busy = false;
        }

        void SetPast(bool active)
        {
            past.gameObject.SetActive(active);
            future.gameObject.SetActive(!active);
            foreach (var lamp in pastLights) lamp.SetActive(active);
            foreach (var lamp in futureLights) lamp.SetActive(!active);
            RenderSettings.ambientSkyColor = active ? pastSky : futureSky;
            RenderSettings.ambientEquatorColor = active ? pastWalls : futureWalls;
            Physics.SyncTransforms();
        }

        void Feedback(DiningTarget item) => Say(item.feedback, item.seconds);

        void Say(string text, float seconds)
        {
            currentMessage = text;
            messageUntil = Time.time + seconds;
        }

        void Update()
        {
            if (letter.Reading)
            {
                if (!letter.ShouldClose(player.IsVR)) return;
                closedAt = Time.frameCount;
                display.sound.PlayOneShot(letter.fold, .83f);
                letter.page.gameObject.SetActive(false);
                display.panel.gameObject.SetActive(true);
                foreach (var t in player.targets) if (t.ray && t.enabled) t.ray.enabled = true;
                return;
            }
            if (phase == Phase.Future && !busy && !memory.Explored)
            {
                memory.Explore(player.Eye.position);
                if (memory.Explored) currentMessage = null;
            }
            bool available = phase == Phase.Past && memory.Solved && examinedBottle && !busy && !winding;
            if (letter.Shortcut(player.IsVR))
            {
                if (available) ReadNote();
                else display.panel.gameObject.SetActive(!display.panel.gameObject.activeSelf);
                return;
            }
            player.Tick(busy);

            if (!winding && !busy && watch.Pressed(player)) Travel();
            string goal = phase switch
            {
                Phase.Future => memory.Explored ? instructions.futureGoal : memory.Progress,
                Phase.Returned => instructions.returnedGoal,
                Phase.Finished => instructions.complete,
                _ when hasKey => instructions.returnGoal,
                _ when opened => instructions.openGoal,
                _ when !examinedBottle => instructions.bottleGoal,
                _ when !memory.Solved => memory.boxGoal,
                _ when !readNote => player.IsVR ? instructions.noteGoal : instructions.laptopNoteGoal,
                _ => instructions.searchGoal
            };
            bool showMessage = Time.time < messageUntil && currentMessage != null;
            string hint = player.Hint;
            if (winding) hint = "The pomander is opening...";
            if (available && !readNote && showMessage)
                hint = player.IsVR ? instructions.noteGoal : instructions.laptopNoteGoal;
            else if (available && readNote && string.IsNullOrEmpty(hint))
                hint = player.IsVR ? letter.vrHint : letter.desktopHint;
            display.Draw(player.Eye, showMessage ? currentMessage : goal, hint, player.IsVR);
        }
    }
}
