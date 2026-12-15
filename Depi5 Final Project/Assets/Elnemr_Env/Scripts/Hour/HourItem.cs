using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Elnemr
{
    public enum Use { Prop, Watch, Broken, Rescue, Guardian, Circuit, Hint, Chest, Case, Key, Door, Clue, Lamp, Passage }

    // A common path for the physical interactor and the desktop fallback.
    public sealed class HourItem : MonoBehaviour
    {
        public FiveCenturies game;
        public Use kind;
        public int index;
        public string label;
        public bool aged;
        public XRBaseInteractable target;
        public Rigidbody body;
        public Transform pivot;
        public Light pendant;
        public Renderer lampGlass;
        public Material darkGlass;
        Material litGlass;
        public void ToggleLight()
        {
            if(!litGlass)litGlass=lampGlass.sharedMaterial;
            pendant.enabled=!pendant.enabled;
            lampGlass.sharedMaterial=pendant.enabled?litGlass:darkGlass;
            pressed=Time.time;
        }
        public Vector3 openEuler;
        public Renderer detail;
        public bool IsOpen {get;private set;}
        public bool Held => desktop || (target && target.isSelected);
        public bool desktop {get;private set;}
        public float fraction {get;private set;}
        public bool loose;
        public bool Movable => target is XRGrabInteractable;
        public Vector3 home;
        public Quaternion facing;
        public Transform room;
        float pressed=-2, contact=-1, lastHover=-1;
        Vector3 rest;
        Quaternion closed;
        MaterialPropertyBlock original, highlight;
        bool lit;
        Transform hand;
        float wristYaw, dialStart;

        void Awake()
        {
            rest=transform.localPosition;
            if(pivot) closed=pivot.localRotation;
            target.selectEntered.AddListener(Select);
            target.selectExited.AddListener(Drop);
            target.hoverEntered.AddListener(e=>Focus(true));
            target.lastHoverExited.AddListener(e=>Focus(false));
        }
        void OnDisable(){ if(lit) Light(false); }
        public void Focus(bool value)
        {
            Light(value);
            if(value && Time.time-lastHover>.4f)
            {
                lastHover=Time.time;
                game.rig.Pulse(.04f);
                HourAudio.Play("target",transform.position,.22f);
                game.Observe(this);
            }
            game.Focus(this,value);
        }
        void Light(bool on)
        {
            if(!detail||on==lit) return;
            lit=on;
            if(on)
            {
                original ??= new MaterialPropertyBlock();
                highlight ??= new MaterialPropertyBlock();
                detail.GetPropertyBlock(original);
                detail.GetPropertyBlock(highlight);
                highlight.SetColor("_BaseColor",new Color(1.4f,1.1f,.61f));
                highlight.SetColor("_EmissionColor",new Color(.45f,.22f,.03f));
                detail.SetPropertyBlock(highlight);
            }
            else detail.SetPropertyBlock(original.isEmpty?null:original);
        }
        void Select(SelectEnterEventArgs e)
        {
            if(Movable) Grab(false);
            else if(kind==Use.Guardian && game.CanTurn(this))
            {
                hand=e.interactorObject.transform;
                wristYaw=hand.eulerAngles.y;
                dialStart=transform.eulerAngles.y;
            }
            else Press();
        }
        void Drop(SelectExitEventArgs e)
        {
            if(Movable) Release();
            if(hand)
            {
                float delta=Mathf.DeltaAngle(wristYaw,hand.eulerAngles.y);
                hand=null;
                if(!e.isCanceled) game.Turn(this,dialStart,delta);
                else transform.rotation=Quaternion.Euler(0,dialStart,0);
            }
        }
        public void Grab(bool byKeyboard)
        {
            desktop=byKeyboard;
            loose=true;
            if(desktop) body.isKinematic=true;
            game.Picked(this);
            HourAudio.Play("grab",transform.position);
            game.rig.Pulse(.24f);
        }
        public void Release()
        {
            desktop=false;
            if(!game || !game.isActiveAndEnabled) return;
            // A wall prop stays pinned until its first selection.
            body.isKinematic=false;
            body.useGravity=true;
            HourAudio.Play("release",transform.position);
            game.rig.Pulse(.09f);
            game.Released(this);
        }
        public void ResetAt(Vector3 pos,Quaternion rot)
        {
            body.isKinematic=true;
            body.position=pos;
            body.rotation=rot;
            transform.SetPositionAndRotation(pos,rot);
            loose=false;
        }
        public void Press()
        {
            if(Time.time-contact<.32f) return;
            contact=Time.time;
            if(kind==Use.Hint||kind==Use.Circuit) pressed=Time.time;
            game.Act(this);
        }
        public void Swing(bool open)
        {
            IsOpen=open;
            HourAudio.Play(aged?"creak":"hinge",transform.position);
        }
        void Update()
        {
            if(hand) transform.rotation=Quaternion.Euler(0,dialStart+Mathf.DeltaAngle(wristYaw,hand.eulerAngles.y),0);
            if(pressed>0)
            {
                float t=Mathf.Clamp01((Time.time-pressed)*5);
                transform.localPosition=rest-(pendant?Vector3.up*.035f:Vector3.right*.021f)*Mathf.Sin(Mathf.PI*t);
                if(t>=1){pressed=-1;transform.localPosition=rest;}
            }
            if(pivot && fraction!=(IsOpen?1:0))
            {
                fraction=Mathf.MoveTowards(fraction,IsOpen?1:0,Time.deltaTime*(aged?1.24f:1.7f));
                pivot.localRotation=closed*Quaternion.Euler(openEuler*Mathf.SmoothStep(0,1,fraction));
            }
            if(body && loose && !Held && (transform.position.y<-.45f||Mathf.Abs(transform.position.x)>5||transform.position.z>5||transform.position.z<(kind==Use.Key||kind==Use.Watch?-8.15f:-5f)))
                ResetAt(home,facing);
        }
    }
}
