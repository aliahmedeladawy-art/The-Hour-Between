using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Elnemr
{
    [System.Serializable]
    public class Study
    {
        public Transform root, floor, lighting;
        public void SetActive(bool active)
        {
            root.gameObject.SetActive(active);
            if(lighting) lighting.gameObject.SetActive(active);
        }
        public HourItem chest,box,door;
        public Renderer[] lamps=new Renderer[4];
        public Transform lockPoint;
        public Renderer seal;
    }
    public sealed class FiveCenturies:MonoBehaviour
    {
        public HourRig rig;
        public HourUI ui;
        public HourItem watch, key, broken, rescue, heir;
        public Study past=new(),present=new();
        public HourItem[] guardians=new HourItem[3];
        public Vector3[] stones;
        public Vector3 safeCentre;
        public Material red, green;
        public Transform[] clues;
        [Range(10,90)] public float rescueSeconds=38;
        [Range(.4f,4)] public float travelDelay=1.15f;
        public bool earlier, saved, seated, aligned, powered, gotKey, unlocked, finished;
        [SerializeField] int lamps=0;
        public PassageExit passage;
        [SerializeField] int read;
        public int LampMask=>lamps;
        public int ReadCount=>read;
        public Study Now=>earlier?past:present;
        public static readonly int[] Switches={3,6,12,8};
        // In this room the door wall is south (-Z). The west inlay points east.
        public float[] solution={180,180,90};
        bool seen,found,falling,handled;
        float lastUnheld=-10;
        float lastJump=-10,remaining,stable,fallen,recall,lastAction;
        int hintStage=-1,requests;
        HourItem focus,otherHand;
        HourItem[] physicsItems;
        public DesktopHands desktop;
        Transform Eye=>rig.head.transform;
        void Start()
        {
            earlier=false;
            past.SetActive(false);
            present.SetActive(true);
            remaining=rescueSeconds;
            Lights();
            physicsItems=FindObjectsByType<HourItem>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            foreach(var i in physicsItems)
                if((i.body || i.kind==Use.Lamp) && i.isActiveAndEnabled)
                    Physics.IgnoreCollision(rig.body,i.GetComponent<Collider>(),true);
        }
        public void Observe(HourItem i)
        {
            if(i.kind==Use.Broken) seen=true;
            if(i.kind==Use.Clue && earlier && saved)
            {
                int flag=1<<i.index;
                if((read&flag)==0)
                {
                    read|=flag;
                    HourAudio.Play("snap",i.transform.position,.55f);
                    if(read==7) ui.Show("Three bearings remembered. Return with the watch.");
                }
            }
        }
        public void Focus(HourItem i,bool value)
        {
            if(value) focus=i;
            else if(focus==i) focus=null;
        }
        string Prompt(HourItem i)
        {
            switch(i.kind)
            {
                case Use.Watch:return watch.Held?"Travel five centuries  ·  A / X / P":"Grab the Pomander Watch";
                case Use.Rescue:return i==heir?"Carry the guardian to the empty western stone":"Stand the guardian upright on the writing desk";
                case Use.Guardian:return CanTurn(i)?"Turn the guardian  ·  grip or tap":"Inspect the guardian";
                case Use.Circuit:return aligned?"Press switch "+(i.index+1):"The circuit is silent";
                case Use.Lamp:return i.pendant.enabled?"Lower the lamp":"Light the lamp";
                case Use.Hint:return "Ask for a hint";
                case Use.Chest:case Use.Case:return (i.IsOpen?"Close ":"Open ")+i.label;
                case Use.Door:return gotKey&&!earlier?"Turn the room handle":"The handle is locked";
                case Use.Passage:return unlocked?"Walk through the doorway":"Place the brass key in the passage lock";
                case Use.Key:return "Take the brass key";
                case Use.Clue:return "Study the floor inlay";
                case Use.Broken:return "Inspect the fallen guardian";
                default:return i.label;
            }
        }
        void Update()
        {
            if(rig.TravelPressed) Travel();
            if(!seen && !saved && Vector3.Distance(Eye.position,broken.transform.position)<2.6f) seen=true;
            if(earlier)
            {
                if(!saved) RescueStep(Time.deltaTime);
                else if(read!=7)
                {
                    for(int i=0;i<3;i++)
                    {
                        var v=stones[i]-Eye.position;
                        if(v.magnitude<4.1f&&Vector3.Dot(Eye.forward,v.normalized)>.956f &&
                          !Physics.Linecast(Eye.position,stones[i]+Vector3.up*.04f,1,QueryTriggerInteraction.Ignore))
                            Observe(clues[i].GetComponent<HourItem>());
                    }
                }
            }
            else if (passage) passage.CheckThreshold();
            if(!watch.Held&&Time.time-lastJump>1.2f)
            {
                if(Vector3.Distance(watch.transform.position,Eye.position)>1.4f && !watch.body.IsSleeping() && !watch.body.isKinematic) recall+=Time.deltaTime;
                else recall=0;
                if(recall>10){Recall();recall=0;}
            }
            string msg=focus&&focus.isActiveAndEnabled&&!focus.Held?Prompt(focus):null;
            if(msg==null&&watch.Held&&Time.time-lastAction<3) msg="Hold the watch  ·  A / X / P to travel";
            if(msg!=lastPrompt){ui.Prompt(msg);lastPrompt=msg;}
        }
        string lastPrompt;
        public void Sound(string cue,float strength=.2f)
        {
            HourAudio.Play(cue,Eye.position+Eye.forward*.45f);
            rig.Pulse(strength);
        }
        public bool Travel()
        {
            if(Time.time-lastJump<travelDelay) return false;
            if(!watch.Held)
            {
                if(Time.time-lastUnheld<1.1f){Recall();ui.Show("The watch is back on the centre desk.",3);lastUnheld=-10;}
                else{ui.Show("Hold the watch to travel. Press twice to recall it to the desk.",3);lastUnheld=Time.time;}
                return false;
            }
            if(Eye.position.z<-4.68f){ui.Show("Step back inside the study first.",2);return false;}
            // Room roots share a floor, so the tracked rig and watch never move or reparent.
            if(otherHand && otherHand.Held && !otherHand.desktop)
            {
                var held=otherHand;
                held.target.interactionManager.CancelInteractableSelection((IXRSelectInteractable)held.target);
                if(held.Held){ui.Show("Release the object in your other hand.");return false;}
                if(held.room && !held.transform.IsChildOf(held.room))held.transform.SetParent(held.room,true);
            }
            var from=Now;
            var to=earlier?present:past;
            to.SetActive(true);
            from.SetActive(false);
            if(!rig.CanStand())
            {
                to.SetActive(false);
                from.SetActive(true);
                ui.Show("Something occupies that spot. Take one step away.",2);
                return false;
            }
            earlier=!earlier;
            desktop.LeaveRoom();
            focus=null;
            if(!saved && earlier) Retry();
            foreach(var i in physicsItems) if((i.body || i.kind==Use.Lamp) && i.isActiveAndEnabled)
                    Physics.IgnoreCollision(rig.body,i.GetComponent<Collider>(),true);
            lastJump=Time.time;
            Sound("watch",.7f);
            ui.Flash(earlier);
            return true;
        }
        public void Picked(HourItem i)
        {
            lastAction=Time.time;
            if(i!=watch && i!=key)otherHand=i;
            if(i==watch) found=true;
            if(i==rescue){handled=true;falling=false;stable=fallen=0;}
            if(i==key)
            {
                if(!gotKey)ui.Show(earlier?"Return to the present with the key.":"Turn the room handle. Keep this key for the passage.");
                if(passage) present.door.detail.sharedMaterial=passage.farDoor.detail.sharedMaterial;
                gotKey=true;Sound("key");
            }
            if(i.body) Physics.IgnoreCollision(rig.body,i.GetComponent<Collider>(),true);
        }
        public void Released(HourItem i)
        {
            if(otherHand==i)otherHand=null;
            if(i==rescue && earlier && !saved)
            {
                if(OverDesk(i) && Vector3.Angle(i.transform.up,Vector3.up)<19f)
                {
                    i.body.rotation=Quaternion.Euler(0,i.transform.eulerAngles.y,0);
                    i.body.linearVelocity=Vector3.zero;
                    i.body.angularVelocity=Vector3.zero;
                }
                else{falling=true;fallen=0;}
            }
            if(i==heir&&saved&&!seated)
            {
                var v=i.transform.position-stones[2];
                if(new Vector2(v.x,v.z).magnitude<.72f && Mathf.Abs(v.y)<1.7f)
                {
                    seated=true;
                    Invoke(nameof(Seat),.06f);
                }
            }
        }
        void Seat()
        {
            heir.gameObject.SetActive(false);
            guardians[2].gameObject.SetActive(true);
            Sound("snap",.36f);
        }
        bool OverDesk(HourItem i)
        {
            var v=i.transform.position-safeCentre;
            return Mathf.Abs(v.x)<.128f&&Mathf.Abs(v.z)<.285f&&v.y>-.03f&&v.y<.25f;
        }
        void Retry()
        {
            remaining=rescueSeconds;
            falling=handled=false;
            stable=fallen=0;
            rescue.ResetAt(rescue.home,rescue.facing);
        }
        public void RescueStep(float dt)
        {
            if(saved||rescue.Held)return;
            if(!handled&&!falling)
            {
                remaining-=dt;
                rescue.transform.rotation=Quaternion.AngleAxis(-Mathf.Lerp(0,31,1-remaining/rescueSeconds),Vector3.forward)*rescue.facing;
                if(remaining<=8 && remaining+dt>8)ui.Show("Catch the guardian on the writing desk!",3);
                if(remaining<=0)
                {
                    rescue.body.isKinematic=false;
                    rescue.body.angularVelocity=Vector3.back*2;
                    falling=true;
                }
                return;
            }
            if(handled&&OverDesk(rescue)&&Mathf.Abs(rescue.transform.position.y-safeCentre.y)<.026f
              &&Vector3.Angle(rescue.transform.up,Vector3.up)<9 &&rescue.body.linearVelocity.magnitude<.082f &&rescue.body.angularVelocity.magnitude<.24f)
            {
                stable+=dt;
                if(stable>=.85f)
                {
                    saved=true;
                    rescue.ResetAt(rescue.transform.position,rescue.transform.rotation);
                    rescue.target.enabled=false;
                    broken.gameObject.SetActive(false);
                    heir.home=rescue.transform.position;
                    heir.facing=rescue.transform.rotation;
                    heir.ResetAt(heir.home,heir.facing);
                    heir.gameObject.SetActive(true);
                    Sound("confirm",.55f);
                    ui.Show("Fate changed. Study the three arrows in the floor.");
                }
            }
            else
            {
                stable=0;
                fallen+=dt;
                if(fallen>3.5f)
                {
                    Sound("break");Retry();
                    ui.Show("The hour rewinds. Set the figure upright on the desk.",3);
                }
            }
        }
        public bool CanTurn(HourItem i)=>!earlier&&saved&&seated&&read==7&&!aligned&&guardians[i.index]==i;
        public void Turn(HourItem i,float start,float delta)
        {
            if(!CanTurn(i))return;
            var angle=Mathf.Round((start+(Mathf.Abs(delta)<17?90:delta))/90)*90;
            i.transform.rotation=Quaternion.Euler(0,angle,0);
            Sound("snap",.21f);
            for(int k=0;k<3;k++)
                if(Mathf.Abs(Mathf.DeltaAngle(guardians[k].transform.eulerAngles.y,solution[k]))>12)return;
            aligned=true;
            Sound("confirm",.5f);ui.Show("The guardians agree. Current returns to the fuse board.");
        }
        public void Lights()
        {
            foreach(var r in new[]{past,present})
            {
                for(int i=0;i<4;i++)r.lamps[i].sharedMaterial=(lamps&(1<<i))!=0?green:red;
                r.seal.sharedMaterial=powered?green:red;
            }
        }
        public void Act(HourItem i)
        {
            if(!i||!i.isActiveAndEnabled)return;
            Observe(i);
            switch(i.kind)
            {
                case Use.Broken:ui.Show("Fresh fractures under centuries of dust. Could the watch change this?");break;
                case Use.Guardian:
                    if(CanTurn(i)) Turn(i,i.transform.eulerAngles.y,90);
                    else if(!aligned) Hint();
                    break;
                case Use.Clue: if(saved)Sound("click");break;
                case Use.Circuit:
                    if(!aligned){Locked("The guardians have not answered.");return;}
                    if(powered)return;
                    lamps^=Switches[i.index];
                    powered=lamps==15;
                    Lights();Sound("electric",.33f);
                    if(powered){Sound("unlock",.55f);ui.Show("All four lamps burn green. The trunk clicks open.");}
                    break;
                case Use.Hint:Hint();break;
                case Use.Lamp:i.ToggleLight();Sound("click");break;
                case Use.Chest:
                    if(!powered){Locked("Locked. The seal is dark.");return;}
                    if(Now.box.IsOpen||Now.box.fraction>.01f){Locked("Close the small case first.");return;}
                    i.Swing(!i.IsOpen);rig.Pulse(.24f);
                    break;
                case Use.Case:
                    if(!powered||!Now.chest.IsOpen||Now.chest.fraction<.92f){Locked("The trunk must be open.");return;}
                    i.Swing(!i.IsOpen);rig.Pulse(.21f);
                    break;
                case Use.Door:
                    if(earlier){Locked("The way out is in the present.");return;}
                    if(!gotKey){Locked("The handle is locked.");return;}
                    if(Vector3.Distance(Eye.position,new Vector3(3.28f,Eye.position.y,-4.48f))<.53f)
                    {ui.Show("Step clear of the door's swing.");return;}
                    if(passage) passage.TurnHandle();
                    break;
                case Use.Passage:
                    if(!unlocked && passage && !passage.TryInsert(true))
                        Locked(key.Held?"Bring the key closer to the passage lock.":"You need the brass key.");
                    break;
            }
        }
        void LateUpdate()
        {
            bool visible=powered&&Now.chest.fraction>.92f&&Now.box.fraction>.9f&&Now.box.IsOpen;
            if(!gotKey&&key.gameObject.activeSelf!=visible) key.gameObject.SetActive(visible);
            if(key.gameObject.activeInHierarchy&&!key.Held&&gotKey&&!unlocked&&key.transform.position.y<.11f) keyLost+=Time.deltaTime;
            else keyLost=0;
            if(keyLost>7){Recall();keyLost=0;}
        }
        float keyLost;
        void Locked(string message){Sound("locked");ui.Show(message,2);}
        public void Recall()
        {
            if(!watch.Held)watch.ResetAt(watch.home,watch.facing);
            if(gotKey&&!unlocked&&!key.Held)
            {
                key.ResetAt(watch.home+new Vector3(.18f,.008f,0),key.facing);
                ui.Show("The key is on the centre desk.");
            }
            if(saved&&!seated&&!heir.Held) heir.ResetAt(heir.home,heir.facing);
        }
        public void Hint()
        {
            int s=finished?14:unlocked?13:gotKey?12:powered?(Now.box.IsOpen?11:Now.chest.IsOpen?10:9):aligned?8:
                saved?(earlier?(read!=7?4:5):read!=7?4:!seated?6:7):earlier?3:!seen&&!found?1:2;
            if(s!=hintStage){hintStage=s;requests=0;}
            bool more=requests++>0;
            if(more)Recall();
            string h=s switch{
                1=>more?"Look on the floor beside the western writing desk.":"Five centuries passed. Something broken here was once whole.",
                2=>more?"The bronze Pomander is on the centre desk. Hold it, then press A, X or P.":"Hold the Pomander Watch. Time may reveal what the present cannot.",
                3=>more?"Set the little guardian upright on the brass ring, release and let it settle.":"The guardian is about to fall. Change its fate before it is too late.",
                4=>!earlier?"Return to the past. The missing bearings survive there.":more?"Look down at each inlay. Seek one by the west desk, one by the door and one by the east wall.":"The floor remembers which way the guardians faced.",
                5=>"Your actions changed history. Return five centuries to the present.",
                6=>more?"Take the saved figure from the writing desk and release it above the nearby round plinth.":"Bring the saved guardian to the vacant western stone.",
                7=>more?"Turn the eastern and southern figures toward the door wall. The western figure faces east.":"Turn the three guardians to match the old floor inlays.",
                8=>more?"Each switch changes its lamp and the next one to the right. The fourth changes only itself.":"Every switch changes part of the circuit. Make all four lamps green.",
                9=>more?"Open the large trunk under the fuse board.":"The current has released a lock nearby.",
                10=>more?"Lift the little lid inside the trunk.":"A second lock rests inside the first.",
                11=>"Take the key from the velvet case.",
                12=>earlier?"Return to the present with the key.":!present.door.IsOpen?"Turn the handle on the study door. Keep the key for the far door.":"Fit the brass key into the second door, at the end of the passage.",
                13=>"The passage door is open. Walk through it.",
                _=>"The hour is yours again."
            };
            Sound("hint");ui.Show(h,6);
        }
    }
}
