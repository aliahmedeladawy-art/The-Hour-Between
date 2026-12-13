using UnityEngine;
using Oculus.Interaction;
namespace HoursBetween
{
    public sealed class DiningPointer : MonoBehaviour
    {
        public DiningPlayer player;
        public RayInteractor pointer;
        public LineRenderer beam;
        public Transform dot;
        public Color focus = new Color(1,.65f,.13f);
        public Color idle = new Color(.75f,.83f,.92f,.4f);

        void LateUpdate()
        {
            var ray=pointer.Ray;
            bool visible=player.IsVR && pointer.isActiveAndEnabled && ray.direction.sqrMagnitude>.5f;
            beam.enabled=visible;
            dot.gameObject.SetActive(false);
            if(!visible) return;
            float distance=player.reach;
            DiningTarget best=null;
            foreach(var t in player.targets)
            {
                if(!t || !t.isActiveAndEnabled || !t.hit.Raycast(ray,out var hit,distance)) continue;
                if(t.TryGetComponent<DiningPickup>(out var item) && item.grabbable.SelectingPointsCount>0) continue;
                distance=hit.distance;
                best=t;
            }
            if(Physics.Raycast(ray,out var block,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
               && block.collider.gameObject!=player.locomotor.gameObject && block.distance>.1f)
            {
                if(block.distance+.025f<distance && (!best || block.collider!=best.hit)) best=null;
                distance=block.distance;
            }
            beam.SetPosition(0,ray.GetPoint(.045f));
            beam.SetPosition(1,ray.GetPoint(distance));
            beam.startColor=beam.endColor=best?focus:idle;
            beam.startWidth=beam.endWidth=best ? .003f:.0013f;
            if(!best)return;
            dot.position=ray.GetPoint(Mathf.Max(.01f,distance-.014f));
            dot.localScale=Vector3.one*Mathf.Clamp(distance*.012f,.012f,.038f);
            dot.gameObject.SetActive(true);
        }
    }
}
