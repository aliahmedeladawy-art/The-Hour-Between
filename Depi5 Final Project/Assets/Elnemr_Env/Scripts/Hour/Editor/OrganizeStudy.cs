using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Elnemr
{
    public static class OrganizeStudy
    {
        static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void Record(Object item)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(item))
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            EditorUtility.SetDirty(item);
        }

        static void Arrange(Study room, Transform assets, Transform lights, bool past)
        {
            var root = room.root;
            root.SetParent(assets, true);
            room.floor = root.Find("Floor");
            var items = root.Cast<Transform>().ToArray();
            var shell = Group("Architecture", root);
            var furniture = Group("Furniture", root);
            var books = Group("Books", root);
            var props = Group("Objects and artwork", root);
            var guardians = Group("Guardians and clues", root);
            var board = Group("Fuse board", root);
            var treasure = Group("Chest and case", root);
            var exit = Group("Doors and passage", root);
            var decor = Group("Atmosphere", root);
            room.lighting = Group(root.name, lights);
            room.lighting.position = room.floor.position;
            int pendant = 0;
            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if (l.transform.parent.name.EndsWith("casement"))
                    l.name = l.transform.parent.name + " • " + l.name;
                else if (l.transform.Find("Lamp pull"))
                    l.name = "Pendant " + ++pendant + " • " + l.name;
                l.transform.SetParent(room.lighting, true);
            }
            // Never split a hinge, interaction target, model prefab or its grip.
            foreach (var item in items)
            {
                string n = item.name;
                Transform group = n switch
                {
                    "Floor" or "Roof" or "East windows" or "Wall01" or "Wall02" or "Wall03" or "Wall04" => shell,
                    "Chair" or "Display Table" or "Office Desk" or "Writing Desk" or "Fbx (3)" or "Fbx (8)" or "Library • cabinet" => furniture,
                    "Fbx (2)" or "South door • hinge" => exit,
                    "The relay • four circuits" or "Escutcheon" or "Assistance" or "Hint" or "Label • HINT" => board,
                    "Box" or "Chest" or "Trunk • lined interior" or "Case • rim" or "Chest • hinge" or "Case • hinge" => treasure,
                    "Fbx (9)" or "Fbx (10)" or "Fbx (11)" or "Oxidised base" or "Foot" or "West plinth" or "Crown" or "Vacant setting" or "Safe setting" or "Velvet centre" => guardians,
                    "Room atmosphere" => decor,
                    _ when n.StartsWith("Book ") => books,
                    _ when n.StartsWith("Switch ") => board,
                    _ when n.Contains("guardian") || n.StartsWith("Guardian ") || n.StartsWith("Inlaid arrow") => guardians,
                    _ => props
                };
                if (n == "Room atmosphere" && item.Find("Exit passage") is Transform passage)
                    passage.SetParent(exit, true);
                item.SetParent(group, true);
            }
            if (past)
            {
                // The floors are displayed side by side. The original vertical edit
                // offset is preserved, and both rooms share a floor only during play.
                Vector3 offset = Vector3.right * 13f;
                root.position += offset;
                room.lighting.position += offset;
            }
        }

        static void ArrangeAudio(FiveCenturies game, Transform audio)
        {
            var original = game.GetComponent<HourAudio>();
            var bank = Group("Sound bank", audio).gameObject.AddComponent<HourAudio>();
            EditorUtility.CopySerialized(original, bank);
            Object.DestroyImmediate(original);
            var pool = Group("Spatial effects", audio);
            bank.voices = new AudioSource[Mathf.Clamp(bank.effectVoices, 4, 24)];
            for (int i = 0; i < bank.voices.Length; ++i)
            {
                var source = Group($"Voice {i + 1:00}", pool).gameObject.AddComponent<AudioSource>();
                HourAudio.Configure(source);
                bank.voices[i] = source;
            }
            bank.ambience = Group("Room tone", audio).gameObject.AddComponent<AudioSource>();
            HourAudio.Configure(bank.ambience);
            bank.ambience.clip = bank.cues.FirstOrDefault(c => c && c.name == "room");
            bank.ambience.spatialBlend = 0;
            bank.ambience.loop = true;
            bank.ambience.volume = bank.roomGain;
        }

        static void Reveal(Transform t)
        {
            var manager = SceneVisibilityManager.instance;
            manager.Show(t.gameObject, true);
            manager.EnablePicking(t.gameObject, true);
        }

        public static void Apply(FiveCenturies g)
        {
            var scene = g.gameObject.scene;
            if (Application.isPlaying || scene.name != "Elnemr_Scene")
                throw new System.InvalidOperationException("Only run in Elnemr_Scene in Edit mode.");
            if (g.GetComponent<StudyLayout>()) return;

            var roots = scene.GetRootGameObjects();
            var layout = g.gameObject.AddComponent<StudyLayout>();
            layout.game = g;
            var assets = Group("01  Assets");
            var lights = Group("02  Lights");
            var cameras = Group("03  Cameras");
            var audio = Group("04  Audio");
            var gameplay = Group("05  Gameplay");
            Arrange(g.present, assets, lights, false);
            Arrange(g.past, assets, lights, true);
            var shared = Group("Shared", assets);
            g.watch.transform.SetParent(shared, true);
            g.key.transform.SetParent(shared, true);
            ArrangeAudio(g, audio);
            g.transform.SetParent(gameplay, true);
            g.rig.transform.SetParent(cameras, true);
            foreach (var obj in roots)
            {
                if (obj.transform.parent) continue;
                if (obj.name == "OVRCameraRig")
                {
                    obj.transform.SetParent(cameras, true);
                    // The legacy rig refreshes its own camera flags even in Edit mode.
                    var legacy = obj.GetComponent("OVRCameraRig");
                    if (legacy)
                    {
                        var data = new SerializedObject(legacy);
                        data.FindProperty("disableEyeAnchorCameras").boolValue = true;
                        data.ApplyModifiedPropertiesWithoutUndo();
                        Record(legacy);
                    }
                    // Only XR Origin renders and listens.
                    foreach (var b in obj.GetComponentsInChildren<Behaviour>(true))
                        if (b && b.enabled && (b is Camera || b is AudioListener || b.GetType().Name == "OVRCameraRig"))
                        {
                            b.enabled = false;
                            Record(b);
                        }
                }
                else if (obj.GetComponent<Light>()) obj.transform.SetParent(lights, true);
                else if (obj.name.StartsWith("Hour | ")) obj.transform.SetParent(gameplay, true);
            }

            g.past.root.gameObject.SetActive(true);
            g.present.root.gameObject.SetActive(true);
            var sections = new[] { assets, lights, cameras, audio, gameplay };
            var all = sections.SelectMany(s => s.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject).ToArray();
            layout.inactiveAtStart = all.Where(o => !o.activeSelf || o == g.key.gameObject ||
                o == g.heir.gameObject || o == g.guardians[2].gameObject || o.name == "OVRCameraRig").ToArray();
            foreach (var o in layout.inactiveAtStart)
            {
                if (!o.activeSelf)
                {
                    o.SetActive(true);
                    Record(o);
                }
            }
            foreach (var group in sections) Reveal(group);
            Record(layout);
            Record(g);
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }
}
