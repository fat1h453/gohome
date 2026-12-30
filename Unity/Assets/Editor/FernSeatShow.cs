using System;
using System.Collections.Generic;
using UnityEngine;

// Sichtprüfung: Die Figur läuft auf dem Schrottplatz, setzt sich aufs Motorrad und sitzt dort.
// Aufruf: -executeMethod FernHolo.SeatWalk mit FERN_OUT (Zielordner), ohne -quit (Test beendet sich selbst).
public static partial class FernHolo
{
    /// <summary>Ein Bild in voller Auflösung als PNG in den Zielordner.</summary>
    static void Full(Color32[] pixels, string name)
    {
        var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
        image.SetPixels32(pixels);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Target, name + ".png"), image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
    }

    /// <summary>Echte Tasteneingabe (W gehalten) nach dem Absteigen: der Schrittzähler muss steigen.</summary>
    public static void RealInputWalk() =>
        Play(() =>
        {
            Call("ChapterJump", 17);
            Sim(1);
            Type bike = typeof(Fernlicht).GetNestedType("Bike", Any);
            Call("BikeStage", Enum.Parse(bike, "Seated"));
            Sim(.6f);
            // Sitzen, W gehalten: die Figur darf nicht laufen
            Fernlicht.TestHeldKey = k => k == KeyCode.W;
            float seatGait0 = (float)Get("gait");
            float seatZ0 = (float)Get("z");
            for (int i = 0; i < 60; i++)
                Call("Update");
            float seatGait = Mathf.Abs((float)Get("gait") - seatGait0);
            float seatMove = Mathf.Abs((float)Get("z") - seatZ0);
            UnityEngine.Debug.Log($"FernSeat: Sitzen mit W gehalten gait={seatGait:0.000} strecke={seatMove:0.00} bike={Get("bike")}");
            Call("BikeStage", Enum.Parse(bike, "Done"));
            Vector3 floorNow = V("CarFloor");
            Vector3 bikeNow = (Vector3)Get("bikeAt");
            Set("x", floorNow.x + bikeNow.x + 2.5f);
            Set("y", floorNow.y);
            Set("z", floorNow.z + bikeNow.z - 2f);
            Set("yaw", 0f);
            Set("dir", 0f);
            Set("grounded", true);
            // Nach dem Absteigen: W weiter gehalten, Schritte müssen laufen
            float z0 = (float)Get("z");
            float gait0 = (float)Get("gait");
            float gaitSum = 0, last = gait0;
            // Echter Eingabepfad: Update liest die Tasten und ruft danach Tick auf
            var frames = new List<Color32[]>();
            for (int i = 0; i < 120; i++)
            {
                Call("Update");
                if (i % 10 == 0)
                    frames.Add(Render());
                if (i >= 40 && i < 80 && i % 4 == 0)
                    Full(Render(), "lauf_" + i);
                if (i >= 60 && i < 72)
                {
                    var feetList = (System.Collections.IList)Get("feet");
                    string line = "";
                    foreach (object f in feetList)
                    {
                        var t = f.GetType();
                        Vector3 at = (Vector3)t.GetField("at").GetValue(f);
                        bool sw = (bool)t.GetField("swinging").GetValue(f);
                        float th = (float)t.GetField("thigh").GetValue(f);
                        float sh = (float)t.GetField("shin").GetValue(f);
                        Vector3 miss = (Vector3)t.GetField("miss").GetValue(f);
                        float knee = (float)t.GetField("knee").GetValue(f);
                        float spread = (float)t.GetField("spread").GetValue(f);
                        var ankleM = typeof(Fernlicht).GetMethod("Ankle", Any);
                        var hipM = typeof(Fernlicht).GetMethod("HipJoint", Any);
                        Vector3 ank = (Vector3)ankleM.Invoke(game, new[] { f });
                        Vector3 hj = (Vector3)hipM.Invoke(game, new[] { f });
                        line += $" [at=({at.x:0.000},{at.y:0.000},{at.z:0.000}) sw={sw} thigh={th:0.000} shin={sh:0.000} knee={knee:0.000} spread={spread:0.000} ankle=({ank.x:0.00},{ank.y:0.00},{ank.z:0.00}) hipJ=({hj.x:0.00},{hj.y:0.00},{hj.z:0.00}) miss={miss.magnitude:0.000}]";
                    }
                    UnityEngine.Debug.Log($"FernStep {i}: bodyZ={Get("bodyZ")} phase={Get("stepPhase")} duty={Get("stepDuty")} u={Get("u")} w={Get("w")} bodyU={Get("bodyU")} bodyW={Get("bodyW")} walking={Get("wasWalking")} restTime={Get("restTime")} gait={Get("gait")}{line}");
                }
                float g = (float)Get("gait");
                gaitSum += Mathf.Abs(g - last);
                last = g;
            }
            float dz = (float)Get("z") - z0;
            UnityEngine.Debug.Log($"FernSeat: Zustand story={Get("story")} StoryHolds={Prop("StoryHolds")} DragonHolds={Prop("DragonHolds")} state={Get("state")} moveZ={Get("moveZ")} debugOpen={Get("debugOpen")} InRealm={Prop("InRealm")} OnShell={Prop("OnShell")} ejecting={Get("ejecting")} InCapsule={Prop("InCapsule")}");
            Fernlicht.TestHeldKey = null;
            UnityEngine.Debug.Log($"FernSeat: Echt sitzen_gait={seatGait:0.000} gehen_gait_summe={gaitSum:0.000} gehen_strecke={dz:0.00} u={Get("u")} w={Get("w")} walkRate={Get("walkRate")} bike={Get("bike")} y={Get("y")}");
            Full(Render(), "echt_gehen");
            Sheet("echt_laufen", frames);
        });

    public static void SeatWalk() =>
        Play(() =>
        {
            Call("ChapterJump", 17);
            Sim(1);
            var shots = new List<Color32[]>();
            // Laufen über den Schrottplatz: die Figur bewegt sich mit ihrer Geschwindigkeit
            float gaitStart = (float)Get("gait");
            float gaitSum = 0;
            Set("u", 0f);
            Set("w", 3f);
            Set("walkRate", 3f);
            for (int i = 0; i < 90; i++)
            {
                Call("Sim", 1f / 90);
                gaitSum += Mathf.Abs((float)Get("gait") - gaitStart);
                if (i % 30 == 29)
                    shots.Add(Render());
            }
            UnityEngine.Debug.Log($"FernSeat: Gehen gait_start={gaitStart:0.000} gait_ende={(float)Get("gait"):0.000} gait_summe={gaitSum:0.000} walkRate={Get("walkRate")} u={Get("u")}");
            // Aufs Motorrad setzen: Sitzstufe, dann einschwingen
            Type bike = typeof(Fernlicht).GetNestedType("Bike", Any);
            Call("BikeStage", Enum.Parse(bike, "Seated"));
            Sim(.6f);
            shots.Add(Render());
            Full(Render(), "sitz_1");
            Sim(2f);
            shots.Add(Render());
            // Nahansicht: Kamera seitlich vor der Figur auf dem Motorrad
            object tuning = Get("cfg");
            tuning.GetType().GetField("bikeCamera", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).SetValue(tuning, 2.2f);
            tuning.GetType().GetField("bikeCameraHigh", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).SetValue(tuning, 1.4f);
            Sim(.1f);
            Full(Render(), "sitz_nah");
            Full(Render(), "sitz_2");
            UnityEngine.Debug.Log($"FernSeat: InYard={Prop("InYard")} OnBikeSeat={Prop("OnBikeSeat")} bike={Get("bike")} y={Get("y")} bikeAt={Get("bikeAt")}");
            Sheet("sitzen", shots);
            // Aufstehen: Stufe Done, die Figur steht auf dem Platz und geht weiter
            Set("u", 0f);
            Set("w", 0f);
            Set("walkRate", 0f);
            Call("BikeStage", Enum.Parse(bike, "Done"));
            Vector3 floorNow = V("CarFloor");
            Vector3 bikeNow = (Vector3)Get("bikeAt");
            Set("x", floorNow.x + bikeNow.x + 2.5f);
            Set("y", floorNow.y);
            Set("z", floorNow.z + bikeNow.z - 2f);
            Set("yaw", 0f);
            Set("dir", 0f);
            Set("grounded", true);
            Sim(.5f);
            float gaitStand = (float)Get("gait");
            Set("u", 0f);
            Set("w", 3f);
            Set("walkRate", 3f);
            float gaitMoved = 0;
            for (int i = 0; i < 90; i++)
            {
                Call("Sim", 1f / 90);
                gaitMoved += Mathf.Abs((float)Get("gait") - gaitStand);
            }
            UnityEngine.Debug.Log($"FernSeat: Aufstehen gait_stand={gaitStand:0.000} gait_summe_nach_aufstehen={gaitMoved:0.000} walkRate={Get("walkRate")} bike={Get("bike")} y={Get("y")} grounded={Get("grounded")}");
            Full(Render(), "aufgestanden");
        });
}
