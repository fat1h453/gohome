using System.Collections.Generic;
using UnityEngine;

/// <summary>Prüfungen und Bilder zum Daumen nach einem echten Druck auf den Knopf und zur Warnung beim Beenden.</summary>
public static partial class FernHolo
{
    /// <summary>Die Figur landet auf dem Knopf, gefilmt wird mit der Kamera des Spiels.</summary>
    public static void ThumbLive() =>
        Play(() =>
        {
            Set("dayMode", 1);
            Set("daylight", 1f);
            Vector3 key = (Vector3)Call("KeySpot", 0f), terminal = (Vector3)Call("KeySpot", 4f);
            Stand(key.x, key.z, 0);
            Call("PressSaveKey");
            var shots = new List<Color32[]>();
            float at = 0;
            foreach (float t in new[] { .2f, .6f, 1f, 1.5f, 2.2f, 3f, 3.8f, 4.6f })
            {
                Sim(t - at);
                at = t;
                Set("daylight", 1f);
                shots.Add(Render());
            }
            Sheet("daumen_spiel", shots);
        });

    /// <summary>Warnung vor dem Beenden: Zeitpunkt, beide Knöpfe, zurück mit dem ersten und mit B.</summary>
    public static void QuitWarning() =>
        Play(() =>
        {
            Set("uiFlatTest", true);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Stand(6, -14, .6f);
            var shots = new List<Color32[]>();
            void Open()
            {
                Call("Toggle");
                for (int i = 0; i < 80; i++)
                {
                    Call("TickMenuRide", tick);
                    Flush();
                }
            }
            Open();
            shots.Add(MenuFrame("warnung_menue", 2));
            Call("AskQuit");
            Expect((bool)Get("quitAsk"), "Quit öffnet die Warnung");
            shots.Add(MenuFrame("warnung_nie", 30));
            Set("savedAt", (System.DateTime?)System.DateTime.UtcNow.AddMinutes(-7));
            shots.Add(MenuFrame("warnung_zeit", 4));
            Press(555, 430);
            SavePicture("warnung_bild");
            Expect(!(bool)Get("quitting"), "ohne Antwort endet nichts");
            Call("CloseSubMenu");
            Expect(!(bool)Get("quitAsk") && (int)Get("state") != 1, "B führt ins Menü zurück, die Pause bleibt");
            Call("AskQuit");
            Call("Toggle");
            Expect(!(bool)Get("quitAsk"), "Schließen des Menüs verwirft die Warnung");
            Sheet("warnung", shots);
            Set("uiFlatTest", false);
        });
}
