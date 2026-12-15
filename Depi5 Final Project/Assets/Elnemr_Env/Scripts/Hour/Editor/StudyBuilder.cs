using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit;
using Object=UnityEngine.Object;

namespace Elnemr
{
    // Bake once into the user's scene. All references are serialized; no runtime asset scans.
    public static class StudyBuilder
    {
        const string Folder="Assets/Elnemr_Env/Hour";
        static FiveCenturies g;
        static Transform room;
        static bool aged;
        static Material brass,iron,ebony,plush,ivory;
        static PhysicsMaterial grip;
        static Transform F(int n)=>room.Find(n==0?"Fbx":"Fbx ("+n+")");
        static Transform Node(string name,Transform parent,Vector3 pos)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);t.position=pos;return t;
        }
        static void Centre(Transform t,Vector3 position)=>t.position+=position-t.GetComponent<Renderer>().bounds.center;
        static Transform Shape(string name,Transform parent,Vector3 pos,Vector3 scale,Material m,PrimitiveType form=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(form);go.name=name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent,false);
            go.transform.position=pos;go.transform.localScale=scale;
            go.GetComponent<MeshRenderer>().sharedMaterial=m;
            return go.transform;
        }
        static Transform Disc(string n,Transform parent,Vector3 p,float d,float h,Material m,bool horizontal=false)
        {
            var t=Shape(n,parent,p,new Vector3(d,h*.5f,d),m,PrimitiveType.Cylinder);
            if(!horizontal)t.rotation=Quaternion.Euler(0,0,90);
            return t;
        }
        static Material Finish(string n,string hex,float metal,float gloss,bool glow=false)
        {
            string path=Folder+"/"+n+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m)
            {
                m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=n,enableInstancing=true};
                ColorUtility.TryParseHtmlString("#"+hex,out var c);m.color=c;
                m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",gloss);
                if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*2.25f);}
                AssetDatabase.CreateAsset(m,path);
            }
            return m;
        }
        static BoxCollider Box(Transform t,Vector3 centre,Vector3 size)
        {
            var c=t.gameObject.AddComponent<BoxCollider>();
            c.center=t.InverseTransformPoint(centre);
            c.size=Vector3.Max(size,Vector3.one*.006f);
            return c;
        }
        static void Fit(Transform t)
        {
            var b=t.GetComponent<MeshFilter>().sharedMesh.bounds;
            var col=t.gameObject.AddComponent<BoxCollider>();
            col.size=Vector3.Max(b.size*.992f,Vector3.one*.009f);
            col.center=b.center;
        }
        static HourItem Item(Transform t,string label,Use kind,int index=0,bool grab=false,float mass=.36f)
        {
            var o=t.gameObject;
            var i=o.AddComponent<HourItem>();
            i.game=g;i.aged=aged;i.label=label;i.index=index;i.kind=kind;i.room=room;
            i.detail=t.GetComponentInChildren<MeshRenderer>();
            var cols=t.GetComponents<Collider>();
            if(cols.Length==0)throw new Exception("Missing collider on "+t.name);
            if(grab)
            {
                var rb=i.body=o.AddComponent<Rigidbody>();
                rb.isKinematic=true;rb.useGravity=true;
                rb.mass=mass;rb.linearDamping=.16f;rb.angularDamping=1.8f;
                rb.interpolation=RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                foreach(var c in cols)c.sharedMaterial=grip;
                var impact=o.AddComponent<Impact>();impact.kind=label;impact.aged=aged;
                var x=o.AddComponent<XRGrabInteractable>();
                x.movementType=XRBaseInteractable.MovementType.Kinematic;
                x.useDynamicAttach=kind!=Use.Watch;
                x.retainTransformParent=true;x.attachEaseInTime=.14f;
                x.throwOnDetach=false;x.forceGravityOnDetach=true;
                x.attachTransform=Node("Grip",t,cols[0].bounds.center);
                i.target=x;
            }
            else i.target=o.AddComponent<XRSimpleInteractable>();
            i.target.colliders.Clear();
            foreach(var c in cols)i.target.colliders.Add(c);
            i.home=t.position;i.facing=t.rotation;
            return i;
        }
        static void Pickup(Transform source,string label)
        {
            var b=source.GetComponent<Renderer>().bounds;
            var root=Node(label,room,b.center);
            source.SetParent(root,true);
            Box(root,b.center,b.size*.98f);
            float mass=Mathf.Clamp(b.size.x*b.size.y*b.size.z*65,.09f,4.6f);
            Item(root,label,Use.Prop,0,true,mass);
        }
        static void Library(Transform t,string label)
        {
            Fit(t);
            Item(t,label,Use.Prop,0,true,.32f);
        }
        static void Architecture()
        {
            foreach(var n in new[]{"Wall02","Wall03","Wall04","Floor","Roof","Chair"}) Fit(room.Find(n));
            var wall=room.Find("Wall01");
            Box(wall,new Vector3(-1.068f,1.5f,-4.95f),new Vector3(7.864f,3,.105f));
            Box(wall,new Vector3(4.346f,1.5f,-4.95f),new Vector3(1.308f,3,.105f));
            Box(wall,new Vector3(3.28f,2.47f,-4.95f),new Vector3(.826f,1.06f,.13f));
            Box(wall,new Vector3(3.28f,0,-6.51f),new Vector3(1.62f,.1f,3.16f));
            Box(wall,new Vector3(3.28f,1.5f,-8),new Vector3(1.7f,3,.16f));
            foreach(int sign in new[]{-1,1})Box(wall,new Vector3(3.28f+.81f*sign,1.5f,-6.5f),new Vector3(.08f,3,3.2f));
            foreach(var n in new[]{0,3,8,13})Fit(F(n));
            var writer=F(12);
            Box(writer,new Vector3(-4.37f,.42f,.082f),new Vector3(.82f,.748f,1.89f));
            Box(writer,new Vector3(-4.64f,1.028f,.082f),new Vector3(.28f,.47f,1.88f));
            Box(writer,new Vector3(-4.24f,.853f,-.653f),new Vector3(.3f,.12f,.265f));
            var paper=DeskDetails.Prepare(room,Library);
            var page=Node("The Clockmaker's Journal",room,paper);
            page.rotation=Quaternion.Euler(0,-90,0);
            Box(page,paper,new Vector3(.26f,.007f,.36f));
            HourUIBuilder.Paper(page,aged);
            Item(page,"Read the journal",Use.Prop,0,true,.048f);
            string[] labels={"Framed photograph","Golden ornament","Ceramic vase","Feather vase","Globe","Gramophone","Cabinet",
                "Portrait","Portrait","Portrait","Portrait","Portrait","Portrait","Porcelain figure","Glass vessel","Photo album","Hourglass","Stone philosopher","Wall ornament","Wall carving","Mask","Mask","Cigar case","Pocket dial"};
            for(int n=14;n<=37;n++)if(n!=20) Pickup(F(n),labels[n-14]);
            Pickup(F(6),"Armillary sphere");Pickup(F(7),"Typewriter");
        }
        static void Door(Study study)
        {
            Vector3 pin=new(3.668f,1.005f,-4.946f);
            var t=Node("South door • hinge",room,pin);
            foreach(int n in new[]{1,4,5})F(n).SetParent(t,true);
            foreach(var child in t.Cast<Transform>().ToArray())child.RotateAround(pin,Vector3.up,-72.5f);
            var b=t.GetChild(0).GetComponent<Renderer>().bounds;
            Box(t,b.center,new Vector3(.797f,1.846f,.075f));
            var lockPos=new Vector3(3.006f,.842f,b.center.z+.059f);
            var lockPlate=Shape("Mortise",t,lockPos,new Vector3(.082f,.143f,.021f),brass);
            Shape("Ward",t,lockPos+Vector3.forward*.012f,new Vector3(.014f,.049f,.005f),ebony);
            var door=study.door=Item(t,"South door",Use.Door);
            door.pivot=t;door.openEuler=new Vector3(0,89,0);study.lockPoint=lockPlate;
        }

        static HourItem Hinged(Transform t,Vector3 pin,Vector3 center,Vector3 size,Use type)
        {
            var axis=Node(type+" • hinge",room,pin);
            t.SetParent(axis,true);
            Box(axis,center,size);
            var i=Item(axis,type==Use.Case?"jewel case":"travelling trunk",type);
            i.pivot=axis;i.openEuler=new Vector3(0,0, type==Use.Case?98:99);
            return i;
        }
        static void Treasure(Study s)
        {
            var chest=room.Find("Chest");
            var box=room.Find("Box");
            var lid=chest.GetChild(0);var small=box.GetChild(0);
            // Blender's exported transforms carry scene-space vertices. Place pivots on the metal barrels.
            var c=new Vector3(-4.343f,.055f,2.45f);
            chest.position=c-chest.rotation*new Vector3(-.33f,0,.11f);
            var b=c+new Vector3(.048f,.255f,0);
            box.position=b-box.rotation*new Vector3(.47f,0,-.046f);
            s.chest=Hinged(lid,c+new Vector3(-.296f,.505f,0),c+Vector3.up*.578f,new Vector3(.564f,.14f,.98f),Use.Chest);
            s.box=Hinged(small,b+new Vector3(-.132f,.109f,0),b+Vector3.up*.13f,new Vector3(.245f,.04f,.37f),Use.Case);
            var t=Node("Trunk • lined interior",room,c);
            Box(t,c+Vector3.up*.127f,new Vector3(.56f,.254f,.98f));
            Shape("Velvet lining",t,c+Vector3.up*.247f,new Vector3(.445f,.014f,.882f),plush);
            var rim=Node("Case • rim",room,b);
            Box(rim,b+Vector3.up*.012f,new Vector3(.23f,.024f,.37f));
            foreach(int sign in new[]{-1,1})
            {
                Box(t,c+new Vector3(.25f*sign,.377f,0),new Vector3(.053f,.24f,.978f));
                Box(t,c+new Vector3(0,.377f,.47f*sign),new Vector3(.458f,.24f,.042f));
                Box(rim,b+new Vector3(.115f*sign,.065f,0),new Vector3(.014f,.083f,.37f));
                Box(rim,b+new Vector3(0,.065f,.177f*sign),new Vector3(.222f,.083f,.014f));
            }
            s.seal=Disc("Seal • Indicator",s.chest.transform,c+new Vector3(.318f,.461f,0),.026f,.012f,g.red).GetComponent<Renderer>();
            if(aged)
            {
                var p=b+Vector3.up*.049f;
                var key=Node("The brass key",g.transform,p);
                Shape("Stem",key,p,new Vector3(.013f,.012f,.128f),brass);
                for(int n=0;n<12;n++)
                {
                    float a=n*Mathf.PI/6;
                    var link=Shape("Bow",key,p+new Vector3(.031f*Mathf.Sin(a),0,.079f+.031f*Mathf.Cos(a)),new Vector3(.019f,.012f,.011f),brass);
                    link.rotation=Quaternion.Euler(0,30*n,0);
                }
                foreach(float z in new[]{-.056f,-.033f})
                    Shape("Bit",key,p+new Vector3(.014f,0,z),new Vector3(.032f,.013f,.012f),brass);
                Disc("Collar",key,p+Vector3.forward*.032f,.022f,.013f,brass).rotation=Quaternion.Euler(90,0,0);
                Box(key,p+Vector3.forward*.018f,new Vector3(.057f,.019f,.182f));
                g.key=Item(key,"Brass key",Use.Key,0,true,.087f);
            }
        }
        static Transform Button(string n,Vector3 p,Use kind,int index)
        {
            Disc("Escutcheon",room,p-Vector3.right*.023f,.112f,.022f,brass);
            var root=Node(n,room,p);
            Disc("Plunger",root,p,.087f,.05f,kind==Use.Hint?brass:ebony);
            Disc("Cap",root,p+Vector3.right*.026f,.067f,.006f,kind==Use.Hint?ebony:brass);
            Box(root,p,new Vector3(.066f,.092f,.092f));
            var item=Item(root,n,kind,index);
            item.detail=root.GetChild(1).GetComponent<Renderer>();
            return root;
        }
        static void Label(string value,Transform parent,Vector3 p,float size)
        {
            var t=Node("Label • "+value,parent,p);
            t.rotation=Quaternion.Euler(0,-90,0);
            var text=t.gameObject.AddComponent<TextMesh>();
            text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
            text.text=value;text.characterSize=size;text.fontSize=64;text.color=new Color(1,.84f,.54f);
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.GetComponent<Renderer>().sharedMaterial=text.font.material;
        }
        static void Machine(Study s)
        {
            Vector3 p=new(-4.79f,1.41f,2.45f);
            var panel=Node("The relay • four circuits",room,p);
            var wood=Shape("Backboard",panel,p,new Vector3(.118f,.81f,1.18f),ebony);
            wood.gameObject.AddComponent<BoxCollider>();
            Shape("Brass trim",panel,p+Vector3.right*.061f,new Vector3(.009f,.768f,1.136f),brass);
            Shape("Switchboard",panel,p+Vector3.right*.068f,new Vector3(.012f,.745f,1.11f),iron);
            foreach(int sign in new[]{-1,1})
            {
                foreach(int k in new[]{-1,1})Disc("Bolt",panel,p+new Vector3(.081f,k*.333f,sign*.522f),.024f,.01f,brass);
                Shape("Busbar",panel,p+new Vector3(.08f,sign*.14f,0),new Vector3(.012f,.01f,.84f),brass);
            }
            for(int i=0;i<4;i++)
            {
                var q=p+new Vector3(.12f,0,(i-1.5f)*.264f);
                var f=room.Find(new[]{"Fuse01","Fuse01 (1)","Fuse02","Fuse02 (1)"}[i]);
                f.localScale=Vector3.one*2.26f;
                f.rotation=Quaternion.Euler(0,0,90);
                Centre(f,q);f.SetParent(panel,true);
                Fit(f);
                var mats=f.GetComponent<Renderer>().sharedMaterials;
                for(int k=0;k<mats.Length;k++) if(mats[k].name.Contains("glass"))mats[k]=ivory;
                f.GetComponent<Renderer>().sharedMaterials=mats;
                foreach(var sign in new[]{-1,1})
                {
                    Shape("Ceramic mount",panel,q+new Vector3(-.018f,.089f*sign,0),new Vector3(.066f,.039f,.094f),ebony);
                    Shape("Copper contact",panel,q+new Vector3(-.039f,.164f*sign,0),new Vector3(.012f,.134f,.012f),brass);
                }
                var lens=q+new Vector3(-.006f,.225f,0);
                Disc("Socket bezel",panel,lens-Vector3.right*.016f,.122f,.039f,brass);
                s.lamps[i]=Shape("Indicator "+(i+1),panel,lens,new Vector3(.068f,.091f,.091f),g.red,PrimitiveType.Sphere).GetComponent<Renderer>();
                var button=Button("Switch "+(i+1),q+Vector3.down*.222f,Use.Circuit,i);
                Label(new[]{"I","II","III","IV"}[i],panel,q+new Vector3(-.038f,-.316f,0),.008f);
            }
            var hint=p+new Vector3(.06f,-.015f,-.783f);
            var plate=Shape("Assistance",room,hint-Vector3.right*.05f,new Vector3(.126f,.305f,.218f),ebony);
            plate.gameObject.AddComponent<BoxCollider>();
            var h=Button("Hint",hint+Vector3.right*.052f,Use.Hint,0);
            Label("?",h,h.position+Vector3.right*.032f,.009f);
            Label("HINT",room,hint+new Vector3(.021f,.094f,0),.007f);
        }

        static void Statues()
        {
            for(int k=0;k<3;k++)
            {
                var stone=g.stones[k];
                if(!aged)
                {
                    var clue=Node("Inlaid arrow "+(k+1),room,stone);
                    Box(clue,stone,new Vector3(.882f,.012f,.91f)).isTrigger=true;
                    g.clues[k]=Item(clue,"Inlay",Use.Clue,k).transform;
                }
                else Disc("Oxidised base",room,stone,.749f,.009f,iron,true);
                if(k==2) continue;
                var mesh=F(9+k);
                if(!aged)
                {
                    Fit(mesh); Item(mesh,"Study the stone figure",Use.Guardian,k);
                    continue;
                }
                var root=Node("Guardian "+(k+1),room,stone);
                mesh.rotation=Quaternion.Euler(0,k==0?180:-90,0);
                var b=mesh.GetComponent<Renderer>().bounds;
                Centre(mesh,stone+Vector3.up*(b.extents.y+.004f));
                mesh.SetParent(root,true);
                Box(root,stone+Vector3.up*.322f,new Vector3(k==0?.79f:.605f,.64f,k==0?.79f:.605f));
                Box(root,stone+Vector3.up*1.48f,new Vector3(k==0?.586f:.48f,1.65f,k==0?.6f:.469f));
                root.rotation=Quaternion.Euler(0,k==0?270:90,0);
                g.guardians[k]=Item(root,"Guardian",Use.Guardian,k);
            }
            var restored=room.Find("El-nemr_Room_Present_Restored");
            var scale=.287f;float height=scale*1.756f;
            var pos=g.safeCentre+new Vector3(.196f,.03f,-.305f);
            var fig=Node(aged?"Rescued guardian":"The falling guardian",room,pos);
            restored.rotation=Quaternion.identity;
            restored.localScale=Vector3.one*scale;
            restored.position=pos-new Vector3(13.426f,0,-.769f)*scale;
            restored.SetParent(fig,true);
            Box(fig,pos+Vector3.up*(height*.5f),new Vector3(.158f,height,.155f));
            fig.rotation=Quaternion.Euler(0,-90,0);
            if(!aged)
            {
                Disc("Safe setting",room,g.safeCentre-Vector3.up*.001f,.249f,.005f,brass,true);
                Disc("Velvet centre",room,g.safeCentre+Vector3.up*.002f,.226f,.003f,plush,true);
                fig.Rotate(Vector3.forward,-18,Space.World);
                g.rescue=Item(fig,"Stone guardian",Use.Rescue,0,true,1.4f);
            }
            else
            {
                g.heir=Item(fig,"Restored stone guardian",Use.Rescue,0,true,1.4f);
                var stone=g.stones[2];
                Disc("Foot",room,stone+Vector3.up*.057f,.612f,.11f,iron,true);
                var column=Disc("West plinth",room,stone+Vector3.up*.466f,.423f,.824f,ebony,true);
                var cap=Disc("Crown",room,stone+Vector3.up*.914f,.54f,.08f,brass,true);
                var plinth=Node("Vacant setting",room,stone);
                Box(plinth,stone+Vector3.up*.479f,new Vector3(.45f,.958f,.45f));
                var seat=Node("Guardian 3",room,stone+Vector3.up*.957f);
                var copy=Object.Instantiate(restored,seat,false);
                copy.localRotation=Quaternion.Euler(0,180,0);
                copy.localPosition=copy.localRotation*restored.localPosition;
                Box(seat,seat.position+Vector3.up*(height*.5f),new Vector3(.177f,height,.177f));
                g.guardians[2]=Item(seat,"Western guardian",Use.Guardian,2);
                var wreck=F(11);wreck.localScale=Vector3.one*.32f;
                var b=wreck.GetComponent<Renderer>().bounds;
                Centre(wreck,new Vector3(-3.729f,.055f+b.extents.y,-.923f));
                Fit(wreck);g.broken=Item(wreck,"Broken guardian",Use.Broken);
            }
        }
        static void StudyRoom(Study s,bool present)
        {
            aged=present;room=s.root;
            Architecture();Door(s);Treasure(s);Machine(s);Statues();
        }
        static AudioClip[] Clips(string dir)=>AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Elnemr_Env/Scripts/Sound/"+dir})
            .Select(x=>AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(x))).ToArray();

        public static string Build()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes/Elnemr_Scene.unity"||Application.isPlaying||Object.FindAnyObjectByType<FiveCenturies>())
                throw new InvalidOperationException("Requires original Elnemr_Scene in edit mode.");
            if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Elnemr_Env","Hour");
            foreach(var t in new[]{"Past","Present","Bomander"})
            {
                var x=GameObject.Find(t);
                foreach(var obj in x.GetComponentsInChildren<Transform>(true).Select(a=>a.gameObject).Where(PrefabUtility.IsOutermostPrefabInstanceRoot).ToArray())
                    PrefabUtility.UnpackPrefabInstance(obj,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            }
            var oldRig=GameObject.Find("OVRCameraRig");
            oldRig.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldRig);
            g=new GameObject("The Hour Between • 500 years").AddComponent<FiveCenturies>();
            var bank=g.gameObject.AddComponent<HourAudio>();
            bank.impacts=Clips("Impacts");bank.cues=Clips("Cues");
            g.past.root=GameObject.Find("Past").transform;
            g.present.root=GameObject.Find("Present").transform;
            g.present.root.position-=g.present.root.Find("Floor").GetComponent<Renderer>().bounds.center;
            foreach(var child in g.past.root.Cast<Transform>().ToArray())
                if(child.name is "Chest" or "Box" or "El-nemr_Room_Present_Restored" || child.name.StartsWith("Fuse"))
                    Object.Instantiate(child,g.present.root,true).name=child.name;
            g.rig=HourRigBuilder.Build(new Vector3(-1.47f,.065f,-1.12f),Quaternion.Euler(0,5,0));
            g.ui=HourUIBuilder.Build(g.rig.head);
            g.desktop=g.gameObject.AddComponent<DesktopHands>();g.desktop.game=g;
            g.stones=new[]{new Vector3(4.12f,.057f,-.76f),new Vector3(1.58f,.057f,-3.62f),new Vector3(-3.44f,.057f,-1.93f)};
            g.safeCentre=new Vector3(-4.211f,.796f,.096f);g.clues=new Transform[3];
            grip=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Folder+"/Felt.physicMaterial");
            if(!grip)
            {
                grip=new PhysicsMaterial("Felt"){staticFriction=.65f,dynamicFriction=.48f,bounciness=.045f};
                AssetDatabase.CreateAsset(grip,Folder+"/Felt.physicMaterial");
            }
            brass=Finish("Chased brass","C48D46",.64f,.48f);
            iron=Finish("Blued iron","495859",.48f,.34f);
            ebony=Finish("Ebonised wood","422B22",.035f,.27f);
            plush=Finish("Wine velvet","6A2432",0,.055f);
            ivory=Finish("Opaline glass","B4CFCC",.14f,.74f);
            g.red=Finish("Crimson light","DE2E16",.1f,.52f,true);
            g.green=Finish("Verdigris light","1BDD77",.1f,.52f,true);
            var w=GameObject.Find("Bomander").transform;
            if(w.TryGetComponent<Animator>(out var animator))animator.enabled=false;
            var watch=Node("Pomander • persistent",g.transform,new Vector3(-.633f,1.182f,1.055f));
            w.localScale=Vector3.one*.655f;
            w.position=watch.position+new Vector3(.008f,-.03f,.006f);
            w.SetParent(watch,true);
            Box(watch,watch.position,new Vector3(.132f,.169f,.132f));
            g.watch=Item(watch,"Pomander watch",Use.Watch,0,true,.214f);
            g.watch.aged=false;g.watch.room=null;
            StudyRoom(g.past,false);StudyRoom(g.present,true);
            g.key.aged=false;g.key.room=null;
            foreach(var i in Object.FindObjectsByType<HourItem>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                i.home=i.transform.position;i.facing=i.transform.rotation;
                if(i.body) i.target.colliders.ForEach(c=>Physics.IgnoreCollision(c,g.rig.body));
            }
            HourArt.Apply(g.past.root,g.present.root);
            FinalDetails.Apply(g);
            StudyFittings.Apply(g);
            foreach(var mr in g.key.GetComponentsInChildren<Renderer>(true))mr.sharedMaterial=g.present.lockPoint.GetComponent<Renderer>().sharedMaterial;
            PassageSetup.Apply(g);
            g.key.gameObject.SetActive(false);
            g.heir.gameObject.SetActive(false);g.guardians[2].gameObject.SetActive(false);
            g.past.root.gameObject.SetActive(false);
            OrganizeStudy.Apply(g);
            EditorSceneManager.MarkSceneDirty(scene);
            return "Interactions "+Object.FindObjectsByType<HourItem>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length+" sounds "+bank.impacts.Length;
        }
    }
}
