using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Elnemr
{
    public static class PassageSetup
    {
        static Transform Point(Transform parent,string name,Vector3 position)
        {
            var t=parent.Find(name);
            if(!t)
            {
                t=new GameObject(name).transform;
                t.SetParent(parent,false);
            }
            t.position=position;
            return t;
        }

        static void Target(HourItem door,Transform anchor,Vector3 size)
        {
            if(!anchor.TryGetComponent<BoxCollider>(out var hit))hit=anchor.gameObject.AddComponent<BoxCollider>();
            hit.size=size;
            door.target.colliders.Add(hit);
            EditorUtility.SetDirty(door.target);
        }

        static Transform Handle(Study study)
        {
            var door=study.door;
            var pivot=door.transform;
            foreach(var n in new[]{"Mortise","Ward","Keyhole"})pivot.Find(n).gameObject.SetActive(false);
            var front=pivot.Find("Fbx (4)")??pivot.Find("Handle/Fbx (4)");
            var back=pivot.Find("Fbx (5)")??pivot.Find("Handle/Fbx (5)");
            door.detail=front.GetComponent<Renderer>();
            var knob=Point(pivot,"Handle",door.detail.bounds.center);
            var rear=Point(pivot,"Rear grip",back.GetComponent<Renderer>().bounds.center);
            front.SetParent(knob,true);
            back.SetParent(knob,true);
            door.target.colliders.Clear();
            Target(door,knob,new Vector3(.15f,.16f,.112f));
            Target(door,rear,new Vector3(.15f,.16f,.112f));
            return knob;
        }

        static void FitPassage(PassageExit exit,Study r)
        {
            if(exit.farDoor) return;
            var passage=r.root.Find("Room atmosphere/Exit passage");
            var offset=Vector3.back*2.12f;
            // Instance the existing room leaf and frame. The passage ends at its existing glazing.
            var far=exit.farDoor=Object.Instantiate(r.door,passage,true);
            far.transform.position+=offset;
            far.name="Passage door";
            far.kind=Use.Passage;
            far.label="Passage lock";
            far.pivot=far.transform;
            far.openEuler=Vector3.down*89;
            far.detail=far.transform.Find("Mortise").GetComponent<Renderer>();
            exit.socket=far.transform.Find("Keyhole");
            far.target.colliders.Clear();
            Target(far,exit.socket,new Vector3(.145f,.175f,.085f));
            var frame=Object.Instantiate(r.root.Find("Fbx (2)"),passage,true);
            frame.name="Passage frame";
            frame.position+=offset;
            var stone=passage.GetComponentsInChildren<Renderer>(true).First(m=>m.name.EndsWith("passage shell")).sharedMaterial;
            void Infill(string name,float x,float y,float w,float h)
            {
                var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name=name;
                block.transform.SetParent(passage,false);
                block.transform.position=new Vector3(x,y,far.transform.position.z-.02f);
                block.transform.localScale=new Vector3(w,h,.17f);
                block.GetComponent<Renderer>().sharedMaterial=stone;
            }
            Infill("Left return",2.661f,1.02f,.39f,1.96f);
            Infill("Right return",3.899f,1.02f,.39f,1.96f);
            Infill("Header",3.28f,2.316f,1.63f,.635f);
            var light=Point(passage,"Passage bounce",new Vector3(3.21f,1.38f,-6.08f)).gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.range=2.15f;
            light.shadows=LightShadows.None;
            light.color=new Color(1,.78f,.55f);
            light.intensity=2.35f;
        }

        public static void Apply(FiveCenturies g)
        {
            if(!g.TryGetComponent<PassageExit>(out var exit))exit=g.gameObject.AddComponent<PassageExit>();
            g.passage=exit;
            exit.game=g;
            GripSetup.Apply(g.rig);
            var bindings=g.ui.controls.GetComponentsInChildren<Text>(true).First(x=>x.name=="Bindings");
            bindings.text="Left stick   Move     Right stick   Turn\nGrip   Pick up nearby objects\nTrigger   Point and pick up\nPress again to put down\nA (right) or X (left)   Travel\nB   Show or hide this guide";
            var data=new SerializedObject(g);
            data.FindProperty("lamps").intValue=0;
            data.ApplyModifiedPropertiesWithoutUndo();
            g.Lights();
            var before=g.past.root.position;
            try
            {
                g.past.root.position+=g.present.root.Find("Floor").position-g.past.root.Find("Floor").position;
                FitPassage(exit,g.present);
                exit.knob=Handle(g.present);
                Handle(g.past);
                StudyWindows.Apply(g.past.root,g.present.root);
            }
            finally { g.past.root.position=before; }
            EditorUtility.SetDirty(g);
            EditorUtility.SetDirty(exit);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
        }
    }
}
