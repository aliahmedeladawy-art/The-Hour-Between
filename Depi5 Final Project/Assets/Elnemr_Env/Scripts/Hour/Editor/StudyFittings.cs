using UnityEngine;
using UnityEditor;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using System.Linq;
namespace Elnemr
{
    public static class StudyFittings
    {
        // Independent pulls for each fixture. The damaged lantern in the present has lost its glass.
        public static void Apply(FiveCenturies game)
        {
            var brass=AssetDatabase.LoadAssetAtPath<Material>("Assets/Elnemr_Env/Hour/Chased brass.mat");
            var dark=AssetDatabase.LoadAssetAtPath<Material>("Assets/Elnemr_Env/Hour/Blued iron.mat");
            foreach(var r in new[]{game.past,game.present})
            {
                var root=r.root;
                if(root.Find("Fbx (12)")) root.Find("Fbx (12)").name="Writing Desk";
                if(root.Find("Fbx (13)")) root.Find("Fbx (13)").name="Office Desk";
                if(root.Find("Fbx"))root.Find("Fbx").name="Display Table";
                if(root.Find("Fbx (20)"))root.Find("Fbx (20)").name="Library • cabinet";
                foreach(var i in root.GetComponentsInChildren<HourItem>(true))
                    if(i.kind==Use.Prop && i.target is XRGrabInteractable grab)
                    {
                        grab.throwOnDetach=true;
                        grab.throwVelocityScale=.86f;
                        grab.throwAngularVelocityScale=.68f;
                    }
                int index=0;
                foreach(var light in root.GetComponentsInChildren<Light>(true).Where(l=>l.type==LightType.Point))
                {
                    if(light.transform.Find("Lamp pull"))continue;
                    var pull=new GameObject("Lamp pull").transform;
                    pull.SetParent(light.transform,false);
                    pull.localPosition=new Vector3(index==0?-.09f:.09f,-.347f,0);
                    var aged=r==game.present;
                    var gold=aged?game.present.lockPoint.GetComponent<Renderer>().sharedMaterial:brass;
                    Transform Part(string name,PrimitiveType shape,Vector3 scale,Vector3 offset,Material material)
                    {
                        var part=GameObject.CreatePrimitive(shape);
                        Object.DestroyImmediate(part.GetComponent<Collider>());
                        part.name=name;part.transform.SetParent(pull,false);part.transform.localScale=scale;
                        part.transform.localPosition=offset;
                        part.GetComponent<Renderer>().sharedMaterial=material;
                        return part.transform;
                    }
                    Part("Chain",PrimitiveType.Cylinder,new Vector3(.004f,.30f,.004f),Vector3.up*.294f,gold);
                    var knob=Part("Tassel",PrimitiveType.Sphere,new Vector3(.047f,.087f,.047f),Vector3.zero,gold);
                    Part("Collar",PrimitiveType.Cylinder,new Vector3(.048f,.005f,.048f),Vector3.zero,dark);
                    var ember=Part("Bulb",PrimitiveType.Sphere,new Vector3(.085f,.091f,.085f),new Vector3(-pull.localPosition.x,.57f,0),
                        root.GetComponentsInChildren<MeshRenderer>(true).First(m=>m.name.EndsWith("oil glass")).sharedMaterial);
                    ember.SetParent(light.transform,true);
                    pull.gameObject.AddComponent<BoxCollider>().size=new Vector3(.07f,.12f,.07f);
                    var item=pull.gameObject.AddComponent<HourItem>();
                    item.game=game;item.aged=aged;item.label="Lamp";item.room=root;
                    item.kind=Use.Lamp;item.pendant=light;item.darkGlass=dark;
                    item.detail=knob.GetComponent<Renderer>();item.lampGlass=ember.GetComponent<Renderer>();
                    item.target=pull.gameObject.AddComponent<XRSimpleInteractable>();
                    index++;
                }
            }
        }
    }
}
