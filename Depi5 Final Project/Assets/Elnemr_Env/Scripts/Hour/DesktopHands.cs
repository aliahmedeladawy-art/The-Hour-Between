using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Elnemr
{
    // Desktop play uses a separate watch hand so that the other hand can still solve puzzles.
    public sealed class DesktopHands:MonoBehaviour
    {
        public FiveCenturies game;
        public HourItem carried, hovered;
        float distance=.69f;
        Quaternion rotation;
        Transform Eye=>game.rig.head.transform;
        readonly RaycastHit[] hits=new RaycastHit[48];

        GameObject reticle;
        void Start()
        {
            var aim=game.ui.transform.Find("Aim");
            if(aim)reticle=aim.gameObject;
        }
        void Update()
        {
            var k=Keyboard.current;
            if(reticle && reticle.activeSelf!=game.rig.DesktopMode)reticle.SetActive(game.rig.DesktopMode);
            if(k==null)return;
            if(!game.rig.DesktopMode && !k.eKey.wasPressedThisFrame && !k.gKey.wasPressedThisFrame && !carried && !game.watch.desktop)
            {
                if(hovered)hovered.Focus(false);
                hovered=null;
                return;
            }
            int count=Physics.RaycastNonAlloc(Eye.position,Eye.forward,hits,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            float near=5;
            HourItem choice=null;
            for(int i=0;i<count;i++)
            {
                var h=hits[i];
                if(h.distance>=near||h.collider==game.rig.body||h.transform.IsChildOf(game.rig.transform))continue;
                var item=h.collider.GetComponentInParent<HourItem>();
                if(item&&(item.Held||!item.target.enabled))continue;
                // The leaf still blocks the ray. Only its physical handle or escutcheon
                // accepts a click, matching the XRI collider list.
                if(item && (item.kind==Use.Door || item.kind==Use.Passage) &&
                   !item.target.colliders.Contains(h.collider)) item=null;
                if(!item&&h.collider.isTrigger)continue;
                near=h.distance;choice=item;
            }
            if(choice!=hovered)
            {
                if(hovered)hovered.Focus(false);
                hovered=choice;
                if(hovered)hovered.Focus(true);
            }
            if(k.gKey.wasPressedThisFrame&&game.watch.desktop) game.watch.Release();
            if(k.eKey.wasPressedThisFrame) UseFocus(hovered);
            if(carried)
            {
                if(Mouse.current!=null) distance=Mathf.Clamp(distance+Mouse.current.scroll.ReadValue().y*.001f,.28f,1.6f);
                if(k.fKey.isPressed)rotation=Quaternion.AngleAxis(95*Time.deltaTime,Eye.right)*rotation;
                rotation=Quaternion.AngleAxis((k.rKey.ReadValue()-k.qKey.ReadValue())*112*Time.deltaTime,Vector3.up)*rotation;
            }
        }
        public void UseFocus(HourItem i)
        {
            if(carried)
            {
                if(carried==game.key&&i&&(i.kind==Use.Door||i.kind==Use.Passage)){i.Press();return;}
                var old=carried;carried=null;old.Release();return;
            }
            if(!i){if(game.watch.desktop)game.Travel();return;}
            if(carried==i||!i.isActiveAndEnabled||!i.target.enabled||i.Held)return;
            if(!i.Movable){i.Press();return;}
            i.Grab(true);
            if(i==game.watch)return;
            carried=i;
            distance=i.kind==Use.Rescue?.8f:.58f;
            rotation=i.kind==Use.Rescue?Quaternion.Euler(0,90,0):i.transform.rotation;
        }
        void LateUpdate()
        {
            if(game.watch.desktop)
                game.watch.transform.SetPositionAndRotation(Eye.TransformPoint(-.205f,-.17f,.46f),Eye.rotation);
            if(carried)
            {
                Vector3 goal=Eye.position+Eye.forward*distance;
                int count=Physics.RaycastNonAlloc(Eye.position,Eye.forward,hits,distance,1,QueryTriggerInteraction.Ignore);
                float closest=distance;
                for(int i=0;i<count;i++)
                {
                    var hit=hits[i];
                    if(hit.collider.attachedRigidbody||hit.collider==game.rig.body||hit.distance>=closest)continue;
                    closest=hit.distance;
                    goal=hit.point+hit.normal*.022f;
                }
                carried.transform.SetPositionAndRotation(goal,rotation);
            }
        }
        public void LeaveRoom()
        {
            if(carried && carried!=game.key)
            {
                var old=carried;carried=null;old.Release();
            }
            hovered=null;
        }
        public void ForgetKey(){if(carried==game.key)carried=null;}
    }
}
