using System;
using UnityEngine;

// Einzeln und stumm im Batchmodus mit -executeMethod FernGear.CheckVoyageAlone.
public static partial class FernGear
{
    public static void CheckVoyageAlone()
    {
        Action restore = FernCheck.BackupSave();
        int checks = 0;
        void Require(bool good, string description)
        {
            if (!good)
                throw new InvalidOperationException("FernVoyage: " + description);
            checks++;
        }
        void Go(int chapter) => Call("ChapterJump", chapter);
        int Phase() => (int)Get("returnStage");
        bool Flag(string name) => (bool)Get(name);
        try
        {
            game = FernCheck.NewWorld(42);
            Set("characterEditorOpen", false); // sonst gelten Schild, Handschuh und Angel als abgelegt
            cfg = Get("cfg");
            Set("state", 1);
            Set("dayMode", 1);
            Set("daylight", 1f);
            Call("Spawn");

            Go(0);
            Set("shieldOwned", true);
            Set("magnetState", 1);
            Until(1, () => false);
            Require((int)Get("workshopStage") == 0, "Werkstatt vor dem Frieden");
            Go(1);
            Require(Until(20, () => (int)Get("inspectTask") > 0), "kein Rundgang");
            Go(2);
            // Erst untersucht er den Magneten, danach bringen Schmetterlinge das Terminal
            Require(Until(30, () => (int)Get("craft") == 1), "Magnet nicht umgebaut");
            Require((int)Get("workshopStage") == 1, "Terminal vor der Untersuchung");
            Require(Until(15, () => (int)Get("workshopStage") == 2), "kein Aufbau");

            Go(4);
            Require(!Flag("mastBroken") && Flag("antennaOwned"), "Antenne fehlt vor Einschlag");
            Require(Until(6, () => Flag("mastBroken")), "Blitz trifft nicht");
            Require(!Flag("antennaOwned") && !Flag("greenDragonLost"), "falscher Zeitpunkt des Absturzes");
            Go(5);
            Require(Until(8, () => (float)Property("RescueBlend") > .5f), "Inuit greift nicht");
            Require(Until(60, () => Flag("greenDragonLost")), "kein Wassereintritt");
            Require(Flag("mastBroken") && !(bool)Property("AntennaSends"), "alter Funk aktiv");

            Go(7);
            Until(.6f, () => false);
            Require((int)Get("sliding") == 0, "Auffahrt ohne Schild");
            float desert = (float)Of(cfg, "desert");
            Require(Mathf.Approximately((float)Call("DesertRate", 80f, true), desert),
                "Schild verändert den Grundschaden");
            Require((float)Call("DesertRate", 80f, false) > desert, "fehlender Hitzeschaden");
            Go(8);
            Require(Until(1, () => (int)Get("sliding") > 0), "Einstieg verfehlt");
            Require((bool)Property("SprayOn"), "kein Wasser auf der Rutsche");
            Require(Until(10, () => (int)Get("sliding") == 0), "kein Ausstieg");
            Require(Away(Place("DryExit")) < .1f && Phase() == 1, "falsches Fahrtziel");

            Vector3 belly = Place("Serpent");
            Call("WarpTo", belly.x, belly.z, 0);
            float top = (float)Property("BellyTop");
            bool Contact() => (bool)Call("BellyContact", top + .02f, top - .02f);
            Require(!Contact(), "Berührung ohne Sprung");
            Set("ascent", true);
            Set("ascentTop", top + 1);
            Require(Contact() && !Contact(), "Auswurf nicht eindeutig");
            Require(Until(5, () => Phase() == 2), "Übergabe des Funkgeräts fehlt");
            Require(Flag("antennaOwned") && Flag("greenDragonLost"), "falscher Sender");
            Require(Until(15, () => Flag("flyActive")), "Roboterlibelle fehlt");
            Require(Until(120, () => Phase() == 3), "Abholung erreicht die Burg nicht");
            Require(!Flag("crownLit") && !(bool)Call("CanOffer"), "voreilige Abgabe");

            Go(12);
            Vector3 seat = Place("AudiencePoint");
            Call("WarpTo", 3999.2f, seat.z, 0);
            Require(!(bool)Call("CanOffer"), "König akzeptiert den Diamanten");
            Call("WarpTo", seat.x, seat.z, 0);
            Require(Until(8, () => Flag("crownLit")), "Diadem bleibt leer");
            Require(Until(12, () => Phase() == 5), "Zelle startet nicht");
            Require(Until(45, () => Phase() == 6), "Landung fehlt");
            Require(Until(60, () => (int)Get("courtScene") == 9), "Bergung endet nicht");
            Require(Until(20, () => Phase() == 7), "Schrottplatz wird nicht freigegeben");
            Require((int)Get("courtScene") == 0, "Die Figur ist nicht frei");
            Debug.Log($"FernVoyage: {checks} Prüfungen erfolgreich");
        }
        finally
        {
            if (game)
                UnityEngine.Object.DestroyImmediate(game.gameObject);
            restore();
        }
    }
}
