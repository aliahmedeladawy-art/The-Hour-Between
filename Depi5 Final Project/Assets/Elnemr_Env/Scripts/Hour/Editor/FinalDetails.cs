using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.UI;
namespace Elnemr
{
    public static class FinalDetails
    {
        public static void Apply(FiveCenturies g)
        {
            
            foreach(var h in g.rig.GetComponentsInChildren<NearFarInteractor>(true)){
            h.selectActionTrigger=XRBaseInputInteractor.InputTriggerType.State;
            PrefabUtility.RecordPrefabInstancePropertyModifications(h);}
            foreach(var r in new[]{g.past,g.present}){
            foreach(var f in r.root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("Fuse"))){
            var c=f.transform.TransformPoint(f.sharedMesh.bounds.center);
            f.transform.rotation=Quaternion.Euler(17.75f,0,90);
            f.transform.position+=c-f.transform.TransformPoint(f.sharedMesh.bounds.center);
            }
            var lockPos=r.lockPoint.position;
            r.lockPoint.position=new Vector3(2.955f,lockPos.y,-4.886f);
            r.door.transform.Find("Ward").position=r.lockPoint.position+Vector3.forward*.013f;
            var tip=new GameObject("Keyhole").transform;tip.SetParent(r.door.transform,false);
            tip.position=r.lockPoint.position+new Vector3(0,.019f,.014f);
            var cgo=GameObject.CreatePrimitive(PrimitiveType.Sphere);UnityEngine.Object.DestroyImmediate(cgo.GetComponent<Collider>());cgo.transform.SetParent(tip,false);cgo.transform.localScale=new Vector3(.028f,.028f,.005f);cgo.GetComponent<Renderer>().sharedMaterial=r.door.transform.Find("Ward").GetComponent<Renderer>().sharedMaterial;
            }
            g.ui.transform.localScale=Vector3.one*.00132f;
            var list=g.ui.controls.GetComponentsInChildren<Text>(true);
            list.First(x=>x.name=="Clues").text="Hint button beside the fuses     •     F8   Desktop on / off in Editor";
            list.Last(x=>x.name=="Bindings").text="WASD   Move     Right drag   Look\nE   Grab, drop or use     G   Drop watch\nQ / R   Turn     F   Tilt     Wheel   Reach\nP   Travel     E   Travel if aimed away\nH   Controls     Double P   Recall watch";
            var rect=new GameObject("Aim",typeof(RectTransform),typeof(Image));rect.layer=5;rect.transform.SetParent(g.ui.transform,false);rect.GetComponent<RectTransform>().sizeDelta=new Vector2(7,7);var img=rect.GetComponent<Image>();img.material=g.ui.transition.material;img.raycastTarget=false;img.color=new Color(1,.84f,.5f,.83f);rect.SetActive(false);
            
        }
    }
}
