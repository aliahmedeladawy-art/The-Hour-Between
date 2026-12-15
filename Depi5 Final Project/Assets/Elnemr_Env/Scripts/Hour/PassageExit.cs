using System.Collections;
using UnityEngine;

namespace Elnemr
{
    public sealed class PassageExit : MonoBehaviour
    {
        public FiveCenturies game;
        public HourItem farDoor;
        public Transform socket, knob;
        bool turning, inserting;
        Transform Eye => game.rig.head.transform;

        public void TurnHandle()
        {
            if(!turning) StartCoroutine(Handle());
        }

        IEnumerator Handle()
        {
            turning=true;
            var door=game.present.door;
            var rest=knob.localRotation;
            game.Sound("click",.21f);
            for(float t=0;t<1;t+=Time.deltaTime/.32f)
            {
                knob.localRotation=rest*Quaternion.AngleAxis(-42*Mathf.Sin(Mathf.PI*t),Vector3.forward);
                yield return null;
            }
            knob.localRotation=rest;
            door.Swing(!door.IsOpen);
            turning=false;
        }

        public void CheckThreshold()
        {
            if(game.finished || inserting || !game.gotKey) return;
            if(!game.unlocked)
            {
                if(game.key.Held) TryInsert(false);
                return;
            }
            var eye=Eye.position;
            if(farDoor.fraction<.8f || eye.z>farDoor.transform.position.z-.13f ||
                Mathf.Abs(eye.x-3.28f)>.46f) return;
            game.finished=true;
            game.Sound("complete",.7f);
            game.ui.Show("THE HOUR BETWEEN\nYou returned the lost hour.  •  Level complete",10);
        }

        // A direct contact in VR and a deliberate selection of the lock use the same key.
        public bool TryInsert(bool selected)
        {
            if(inserting) return true;
            var key=game.key;
            if(game.earlier || game.unlocked || !game.powered || !game.gotKey || !key.Held ||
                Eye.position.z>-5.07f || Vector3.Distance(Eye.position,socket.position)>1.8f)
                return false;
            if(!selected && Vector3.Distance(key.transform.position,socket.position)>.165f)
                return false;
            StartCoroutine(Insert());
            return true;
        }

        IEnumerator Insert()
        {
            inserting=true;
            var key=game.key;
            game.desktop.ForgetKey();
            if(key.desktop)key.Release();
            key.target.enabled=false;
            key.GetComponent<Collider>().enabled=false;
            key.loose=false;
            key.body.isKinematic=true;
            // Allow XRI to finish its deferred detach before taking over the pose.
            yield return null;
            key.body.isKinematic=true;
            // The key now follows a moving parent. Interpolating in world space
            // would move it away from the lock on each physics step of the swing.
            key.body.interpolation=RigidbodyInterpolation.None;
            key.body.useGravity=false;
            var start=key.transform.position;
            var rotation=key.transform.rotation;
            var axis=socket.forward;
            var ready=socket.position+axis*.112f;
            var seated=socket.position+axis*.012f;
            var facing=socket.rotation;
            var turned=Quaternion.AngleAxis(-90,axis)*facing;
            for(float t=0;t<1;t+=Time.deltaTime/.32f)
            {
                float u=Mathf.SmoothStep(0,1,t);
                key.transform.SetPositionAndRotation(Vector3.Lerp(start,ready,u),Quaternion.Slerp(rotation,facing,u));
                yield return null;
            }
            game.Sound("key",.24f);
            for(float t=0;t<1;t+=Time.deltaTime/.3f)
            {
                key.transform.SetPositionAndRotation(Vector3.Lerp(ready,seated,Mathf.SmoothStep(0,1,t)),facing);
                yield return null;
            }
            for(float t=0;t<1;t+=Time.deltaTime/.42f)
            {
                key.transform.SetPositionAndRotation(seated,Quaternion.Slerp(facing,turned,Mathf.SmoothStep(0,1,t)));
                yield return null;
            }
            key.transform.SetParent(socket,false);
            key.transform.SetLocalPositionAndRotation(Vector3.forward*.012f,Quaternion.Euler(0,0,-90));
            game.unlocked=true;
            game.Sound("unlock",.62f);
            yield return new WaitForSeconds(.16f);
            farDoor.Swing(true);
            game.ui.Show("Walk through the passage door.",3);
            inserting=false;
        }
    }
}
