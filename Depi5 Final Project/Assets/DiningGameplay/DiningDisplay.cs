using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HoursBetween
{
    public sealed class DiningDisplay : MonoBehaviour
    {
        [TextArea] public string vrControls="Stick: teleport     Right stick: turn     Trigger: use     Grip or pinch: grab";
        [TextArea] public string laptopControls="WASD: move     Right mouse: look     Click: use     Hold left mouse: grab";
        public RectTransform panel, veil;
        public Text objective, hint, controls;
        public Image curtain;
        public AudioSource sound;
        [Range(.7f,2)] public float boardDistance=1.25f;
        [Range(-.3f,.4f)] public float boardHeight=.22f;
        Vector3 lastEye;
        public void Initialize(DiningPlayer owner)
        {
            Attach(owner.Eye);
        }

        void Attach(Transform eye)
        {
            panel.SetParent(eye,false); panel.localPosition=new Vector3(0,-.63f,1.10f);
            panel.localRotation=Quaternion.identity; panel.localScale=Vector3.one*.00117f;
            veil.SetParent(eye,false); veil.localPosition=Vector3.forward*(eye.GetComponent<Camera>().nearClipPlane+.04f);
            veil.localRotation=Quaternion.identity; veil.localScale=Vector3.one;
        }
        public void Draw(Transform eye,string message,string focus,bool vr)
        {
            if(veil.parent!=eye || (!vr && panel.parent!=eye)) Attach(eye);
            if(vr)
            {
                // Keep the board fixed in the room while reading; move it after a turn or step.
                Vector3 forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
                if (forward.sqrMagnitude < .5f) forward = Vector3.forward;
                if(panel.parent==eye || Vector3.Distance(eye.position,lastEye)>.65f ||
                   Vector3.Angle(panel.forward,forward)>38 || objective.text!=message)
                {
                    lastEye=eye.position;
                    panel.SetParent(transform,false);
                    panel.rotation=Quaternion.LookRotation(forward);
                    panel.position=lastEye+forward*boardDistance+Vector3.up*boardHeight;
                    panel.localScale=Vector3.one*(boardDistance*.00088f);
                }
            }
            if (!vr)
            {
                // Keep the laptop instructions in view at narrow Game tab sizes.
                var camera = eye.GetComponent<Camera>();
                float height = 2f * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2f);
                float size = Mathf.Min(height * .185f / panel.rect.height, height * camera.aspect * .94f / panel.rect.width);
                panel.localScale = Vector3.one * (size * .24f);
                panel.localPosition = new Vector3(0, -.38f * height, 1f) * .24f;
            }
            objective.text=message; hint.text=focus;
            controls.text=vr?vrControls:laptopControls;
        }
        public IEnumerator Fade(float from,float to)
        {
            veil.gameObject.SetActive(true);
            var c=curtain.color;
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.35f)
            {
                c.a=Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t)); curtain.color=c; yield return null;
            }
            c.a=to; curtain.color=c; veil.gameObject.SetActive(to>0);
        }
    }
}
