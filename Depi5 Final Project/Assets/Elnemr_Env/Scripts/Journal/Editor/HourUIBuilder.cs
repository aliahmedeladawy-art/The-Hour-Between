using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Elnemr
{
    public static class HourUIBuilder
    {
        const string Print = "Assets/Elnemr_Env/Scripts/Journal/Print/";
        static readonly Color Gold = new Color32(244, 196, 120, 255);
        static readonly Color Cream = new Color32(255, 247, 228, 255);
        static readonly Color Black = new Color(0f, 0f, 0f, .79f);
        static readonly Color Rule = new Color32(203, 164, 101, 182);

        static RectTransform Rect(Transform parent, string label, float x, float y, float w, float h)
        {
            var obj = new GameObject(label, typeof(RectTransform));
            obj.layer = 5;
            var r = (RectTransform)obj.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static Canvas Surface(Transform parent, string label, float w, float h, float scale)
        {
            var r = Rect(parent, label, 0, 0, w, h);
            var c = r.gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            r.localScale = Vector3.one * scale;
            return c;
        }

        static Image Swatch(Transform parent, string label, float x, float y, float w, float h, Color color)
        {
            var img = Rect(parent, label, x, y, w, h).gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = color;
            return img;
        }

        static Text Type(Transform parent, string label, string copy, float x, float y, float w, float h,
            int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool serif = false)
        {
            var text = Rect(parent, label, x, y, w, h).gameObject.AddComponent<Text>();
            var book = serif ? AssetDatabase.LoadAssetAtPath<Font>(Print + "CrimsonText-Regular.ttf") : null;
            text.font = book ? book : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.raycastTarget = false;
            text.color = color;
            text.alignment = align;
            text.fontSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.text = copy;
            return text;
        }

        static CanvasGroup Card(Transform parent, string label, float y, float w, float h)
        {
            var panel = Swatch(parent, label, 0, y, w, h, Black);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            group.alpha = 0;
            panel.gameObject.SetActive(false);
            return group;
        }

        static Material SavedMaterial(string name, Shader shader)
        {
            string path = Print + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        public static HourUI Build(Camera head)
        {
            var prior = head.GetComponentInChildren<HourUI>(true);
            if (prior) return prior;
            var canvas = Surface(head.transform, "Watchmaker • field guide", 1640, 1100, .001f);
            canvas.worldCamera = head;
            canvas.sortingOrder = 250;
            canvas.transform.localPosition = Vector3.forward * 1.39f;
            var root = canvas.transform;
            var ui = root.gameObject.AddComponent<HourUI>();
            ui.transition = Swatch(root, "Travel light", 0, 0, 11000, 11000, Color.clear);
            ui.transition.enabled = false;
            ui.controls = Card(root, "Controls", 0, 1240, 676);
            var g = ui.controls.transform;
            Swatch(g, "Header rule", 0, 155, 1110, 2, Rule);
            Swatch(g, "Foot rule", 0, -244, 1110, 2, Rule);
            Type(g, "Heading", "The Hour Between", 0, 264, 1100, 97, 71, Cream, TextAnchor.MiddleCenter, true);
            Type(g, "Travel condition", "Hold the Pomander Watch to travel 500 years.", 0, 199, 1160, 55, 35, Gold);

            void Column(int x, string title, string text)
            {
                Type(g, title, title, x, 101, 535, 56, 32, Gold, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                var t = Type(g, "Bindings", text, x, -72, 545, 291, 31, Cream, TextAnchor.UpperLeft);
                t.lineSpacing = 1.23f;
            }
            Column(-288, "META QUEST",
                "Left stick   Move     Right stick   Turn\nGrip   Pick up nearby objects\nTrigger   Point and pick up\nPress again to put down\nA (right) or X (left)   Travel\nB   Show or hide this guide");
            Column(290, "KEYBOARD & MOUSE",
                "WASD   Move     Right drag   Look\nE   Pick up, drop or use\nQ / R   Rotate     Scroll   Adjust reach\nP   Travel     E   Travel if aimed away\nG   Drop the watch\nH   Show or hide this guide");
            Type(g, "Clues", "For a clue, press the hint button on the wall.", 0, -287, 1160, 64, 34, Cream);

            ui.notice = Card(root, "Notice", -214, 1120, 214);
            Swatch(ui.notice.transform, "Brass spine", -550, 0, 4, 160, Gold);
            ui.noticeText = Type(ui.notice.transform, "Message", "", 4, 0, 1030, 191, 42, Cream);
            ui.noticeText.resizeTextForBestFit = true;
            ui.noticeText.resizeTextMinSize = 27;
            ui.noticeText.resizeTextMaxSize = 42;
            ui.prompt = Card(root, "Action", -379, 918, 112);
            ui.promptText = Type(ui.prompt.transform, "Prompt", "", 0, 0, 876, 103, 35, Cream);
            ui.promptText.resizeTextForBestFit = true;
            ui.promptText.resizeTextMinSize = 24;
            ui.promptText.resizeTextMaxSize = 35;

            // Ordinary props can pass between the camera and these cards. The paper below
            // deliberately retains depth testing so its writing stays on the actual page.
            var overlay = SavedMaterial("Reading", AssetDatabase.LoadAssetAtPath<Shader>(Print + "Reading.shader"));
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true)) graphic.material = overlay;
            return ui;
        }

        const string Story =
            "Time is not an unchangeable river, but a mechanism whose smallest gears may determine the course of history.\n" +
            "    Five centuries may separate two moments, yet the smallest action can change everything that lies between them.\n" +
            "    The Pomander Watch is more than a timepiece. Hold it carefully, for it is your only passage between what once was and what now remains.\n" +
            "    Three guardians watch over the secrets of this room. Their positions are not accidental, and their true directions are remembered by the floor beneath their feet.\n" +
            "    One guardian is destined to fall. Perhaps what has already been broken may yet be saved.\n" +
            "    When the guardians stand correctly, seek the four lights. Only when all four shine green shall the hidden treasure reveal its secret.\n" +
            "    The past holds the answers. The present holds the consequences.";

        public static void Paper(Transform paper, bool aged)
        {
            if (paper.Find("Journal ink")) return;
            string stock = aged ? "Foxed" : "Vellum";
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sheet.name = stock + " • page";
            Object.DestroyImmediate(sheet.GetComponent<Collider>());
            sheet.transform.SetParent(paper, false);
            sheet.transform.localScale = new Vector3(.26f, .004f, .36f);
            var parchment = SavedMaterial(stock, Shader.Find("Universal Render Pipeline/Lit"));
            parchment.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Print + stock + ".png"));
            parchment.SetFloat("_Smoothness", .08f);
            EditorUtility.SetDirty(parchment);
            AssetDatabase.SaveAssetIfDirty(parchment);
            sheet.GetComponent<Renderer>().sharedMaterial = parchment;

            var page = Surface(paper, "Journal ink", 1040, 1440, .00025f).transform;
            page.localPosition = Vector3.up * .00255f;
            page.localRotation = Quaternion.Euler(90, 0, 0);
            Color ink = aged ? new Color32(66, 39, 21, 228) : new Color32(34, 21, 12, 255);
            Color red = aged ? new Color32(108, 46, 25, 214) : new Color32(114, 26, 19, 255);

            Type(page, "Title", "The Clockmaker’s Journal", 0, 593, 955, 113, 74, red, TextAnchor.MiddleCenter, true);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Swatch(page, "Rule", sign * 236, 522, 412, 3, red);
                Swatch(page, "Printer's mark", sign * 414, -624, 14, 14, red).transform.localRotation =
                    Quaternion.Euler(0, 0, 45);
            }
            Swatch(page, "Fleuron", 0, 522, 19, 19, red).transform.localRotation = Quaternion.Euler(0, 0, 45);
            var body = Type(page, "Story • edit Text", Story, 0, -46, 900, 1064, 42, ink, TextAnchor.UpperLeft, true);
            body.lineSpacing = .92f;
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 32;
            body.resizeTextMaxSize = 42;
            Type(page, "Folio", "I", 0, -624, 140, 54, 38, red, TextAnchor.MiddleCenter, true);
        }
    }
}
