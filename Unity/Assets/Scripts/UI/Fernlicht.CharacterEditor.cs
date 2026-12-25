using UnityEngine;

// Editor für die Spielfigur.
public sealed partial class Fernlicht
{
    bool portrait; // Nahaufnahme im Figureneditor
    bool previewWinter; // Vorschau des Schneeanzugs
    float turnAngle = -.22f; // Drehung der Figur im Editor

    /// <summary>Zeichnet den Figureneditor beim Spielstart.</summary>
    void DrawCharacterEditor()
    {
        var old = GUI.matrix;
        float scale = Mathf.Min(
            Mathf.Min(Screen.width / 980f, Screen.height / 650f) * characterScale,
            Screen.height / 630f
        );
        GUI.matrix = Matrix4x4.TRS(
            new Vector3(Screen.width * .03f, (Screen.height - 620 * scale) / 2, 0),
            Quaternion.identity,
            Vector3.one * scale
        );
        var label = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
        };
        var middle = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
        void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        Color mint = new Color(.42f, .96f, .83f),
            dark = new Color(.035f, .09f, .12f);
        bool Button(float x0, float y0, float width, string text, bool active = false)
        {
            Rect r = new Rect(x0, y0, width, 39);
            Fill(
                r,
                active ? mint
                    : r.Contains(Event.current.mousePosition) ? new Color(.2f, .37f, .42f)
                    : new Color(.09f, .19f, .23f)
            );
            middle.normal.textColor = active ? dark : Color.white;
            GUI.Label(r, text, middle);
            return MenuButton(r, "", GUIStyle.none);
        }
        void Row(float top, string title, ref int value, string[] names, Color[] tones = null)
        {
            label.normal.textColor = mint;
            GUI.Label(new Rect(22, top, 380, 24), title, label);
            int count = tones == null ? names.Length : tones.Length;
            int cols = tones == null && count == 6 ? 3 : count;
            float width = 392f / cols;
            for (int i = 0; i < count; i++)
            {
                float xx = 22 + i % cols * width,
                    yy = top + 27 + i / cols * 45;
                if (Button(xx, yy, width - 6, tones == null ? names[i] : "", value == i))
                {
                    value = i;
                    SetCharacterAppearance();
                }
                if (tones != null)
                    Fill(new Rect(xx + 5, yy + 5, width - 16, 29), tones[i]);
            }
        }
        Fill(new Rect(0, 0, 430, 620), dark);
        Fill(new Rect(0, 0, 430, 4), mint);
        label.fontSize = 25;
        GUI.Label(new Rect(22, 14, 390, 40), "FERNLICHT   /   Explorer", label);
        label.fontSize = 14;
        Row(57, "01    MODEL", ref characterGender, new[] { "Male Model", "Female Model" });
        Row(135, "02    SKIN TONE", ref characterSkinTone, null, SkinToneColors);
        Row(
            213,
            "03    HAIR STYLE",
            ref characterHairStyle,
            new[] { "Crop", "Bob", "Curls", "Bald", "Bun", "Braid" }
        );
        Row(336, "04    HAIR COLOR", ref characterHairTone, null, HairToneColors);
        Row(
            414,
            "05    HEADWEAR",
            ref characterHeadwear,
            new[] { "None", "Cap", "Headset", "Both" }
        );
        if (Button(22, 502, 50, "<"))
            turnAngle -= .6f;
        if (Button(78, 502, 132, portrait ? "Full body" : "Portrait"))
            portrait = !portrait;
        if (Button(216, 502, 136, "Winter view", previewWinter))
            previewWinter = !previewWinter;
        if (Button(358, 502, 50, ">"))
            turnAngle += .6f;
        if (Button(22, 560, 386, "Start expedition", true))
            BeginFromCharacterEditor();
        GUI.matrix = old;
    }
}
