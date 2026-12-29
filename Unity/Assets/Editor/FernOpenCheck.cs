using System.Reflection;
using UnityEngine;

/// <summary>
/// Prüfungen zu den Aufträgen 02 (Drehregler, Zahleneingabe) und 09 (Schild gegen Hitze). Aufruf einzeln über
/// -executeMethod FernHolo.HeatShield und FernHolo.Dial.
/// </summary>
public static partial class FernHolo
{
    /// <summary>In der Wüste ohne Wasserbogen: Der gehobene Schild fängt den Hitzeschaden ab.</summary>
    public static void HeatShield() =>
        Play(() =>
        {
            object cfg = Get("cfg");
            bool found = false;
            for (int k = 0; k < 4 && !found; k++)
            {
                float a = k == 1 ? 90 : k == 3 ? -90 : 0,
                    c = k == 0 ? 90 : k == 2 ? -90 : 0;
                if ((int)Call("Zone", a, c) != 2)
                    continue;
                found = true;
                Set("x", a);
                Set("z", c);
            }
            Expect(found, "Wüste gefunden");
            Set("shieldOwned", true);
            float Loss(float raised, out float heat)
            {
                Set("shieldUp", raised);
                Set("nearestFire", -1);
                Set("guardTime", 0f);
                Set("heat", 80f);
                Set("water", 100f);
                Set("life", 80f);
                Call("Climate", 1f);
                heat = (float)Get("heat");
                return 80f - (float)Get("life");
            }
            float down = Loss(0, out float hot),
                up = Loss(1, out _);
            Expect((int)Get("biome") == 2, "Klima rechnet in der Wüste");
            Expect(!(bool)typeof(Fernlicht).GetProperty("SprayOn", Any).GetValue(game), "kein Wasserbogen");
            float exposure = (float)Of(cfg, "exposure");
            float shielded = (float)Call("DesertRate", hot, true) * exposure,
                open = (float)Call("DesertRate", hot, false) * exposure;
            Debug.Log(
                $"FernHolo: Verlust je Sekunde unten {down:0.00}, oben {up:0.00}, "
                    + $"Grundschaden {(float)Of(cfg, "desert") * exposure:0.00}, sprayBlock {Of(cfg, "sprayBlock")}"
            );
            Expect(Mathf.Abs(down - open) < .01f, "ohne Schild voller Hitzeschaden");
            Expect(Mathf.Abs(up - shielded) < .01f && up < down - .01f, "gehobener Schild mindert den Schaden");
        });

    /// <summary>Drehschritte, Ansaugen und Zahleneingabe ohne Bild.</summary>
    public static void Dial() =>
        Play(() =>
        {
            Set("state", 2);
            Set("menuCapture", true);
            var turn = typeof(Fernlicht).GetMethod("DialTurn", Any);
            turn.Invoke(game, new object[] { new Rect(0, 100, 200, 30), .2f });
            Expect((int)Get("dialPending") > 0, "größerer Wert dreht rechtsherum");
            for (int i = 0; i < 180; i++)
                Call("TickDial", 1f / 60);
            Expect((int)Get("dialPending") == 0 && (int)Get("dialClicks") > 0, "alle Schritte gedreht");
            Expect((float)Get("dialStick") == 0, "Regler löst sich wieder");
            turn.Invoke(game, new object[] { new Rect(0, 100, 200, 30), -.2f });
            Expect((int)Get("dialPending") < 0, "kleinerer Wert dreht linksherum");

            bool Take(string key, out int typed)
            {
                var args = new object[] { key, 0 };
                bool ok = (bool)typeof(Fernlicht).GetMethod("TakeNumber", Any).Invoke(game, args);
                typed = (int)args[1];
                return ok;
            }
            void Open(int low, int high) =>
                typeof(Fernlicht)
                    .GetMethod("AskNumber", Any)
                    .Invoke(game, new object[] { "Test", 50, low, high, null });
            void Type(params int[] digits)
            {
                foreach (int d in digits)
                    Call("TypeDigit", d);
            }

            Open(0, 100);
            Type(7, 5);
            Call("EraseDigit");
            Type(3);
            Expect(!Take("Test", out _), "offenes Fenster liefert nichts");
            Call("EndNumber");
            Expect(!Take("Other", out _), "fremde Zeile bekommt nichts");
            Expect(Take("Test", out int n) && n == 73, "Eingabe mit Löschen ergibt 73");
            Expect(!Take("Test", out _), "nur einmal abholbar");

            Open(0, 100);
            Type(9, 9, 9);
            Call("EndNumber");
            Expect(Take("Test", out n) && n == 100, "Obergrenze");

            Open(-20, 20);
            Type(5);
            Call("FlipSign");
            Call("EndNumber");
            Expect(Take("Test", out n) && n == -5, "Vorzeichen");

            Open(0, 100);
            Call("EndNumber");
            Expect(!Take("Test", out _), "leere Eingabe ändert nichts");

            Open(0, 100);
            Type(4);
            Call("CancelNumber");
            Expect(!Take("Test", out _), "Abbrechen ändert nichts");
        });
}
