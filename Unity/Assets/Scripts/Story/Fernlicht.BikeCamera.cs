using System.Collections.Generic;
using UnityEngine;

// Folgekamera mit freiem Blick per Stick und Maus. Beim Auf- und Absteigen und
// zwischen den Einstellungen (Verfolger, Rampenbau, Spiegelszene) gleitet sie vom letzten Bild aus hinüber, danach ist sie
// zu Fuß wieder frei. Die Einstellungen selbst stehen in BikeCamera in Fernlicht.Motorbike.cs. Regler: Seite "Bike Camera".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float bikeCameraTilt = 0; // zusätzliche Neigung nach unten (Grad)
        public float bikeCameraFollow = 3.5f; // so schnell schwenkt sie der Fahrtrichtung nach (1/s)
        public float bikeCameraBlend = .9f; // Übergang beim Auf- und Absteigen (s)
        public float bikeLookFree = 1; // 1 = Umsehen mit Stick und Maus, danach schwenkt sie zurück
        public float motorShake = 1;
        public float driveShake = 1; // Wackeln beim Fahren
        public float driveShakeRate = 23; // rad/s
        public float driveShakePace = 1.5f; // so stark hängt es am Tempo
        public float faultShake = 2.2f; // Wackeln, wenn das Motorrad wegen Schäden rüttelt
        public float faultShakeRate = 41;
    }

    IEnumerable<Tool> BikeCameraTools()
    {
        const string page = "Bike Camera";
        yield return Cfg(page, nameof(Tuning.bikeCameraTilt), "Chase camera tilts down", "°", -20, 30);
        yield return Cfg(page, nameof(Tuning.bikeCameraFollow), "Chase camera swings after the bike", "1/s", .5f, 15);
        yield return Cfg(page, nameof(Tuning.bikeCameraBlend), "Camera change takes", "s", 0, 3);
        yield return Cfg(page, nameof(Tuning.bikeLookFree), "Look around with stick and mouse", "", 0, 1, whole: true);
        yield return Cfg(page, nameof(Tuning.motorShake), "Engine vibration near the bike", "x", 0, 4);
        yield return Cfg(page, nameof(Tuning.driveShake), "Camera shake while driving", "x", 0, 4);
        yield return Cfg(page, nameof(Tuning.driveShakeRate), "Driving shake frequency", "rad/s", 5, 80);
        yield return Cfg(page, nameof(Tuning.driveShakePace), "Driving shake grows with speed", "", .2f, 4);
        yield return Cfg(page, nameof(Tuning.faultShake), "Camera shake of a rattling bike", "x", 0, 6);
        yield return Cfg(page, nameof(Tuning.faultShakeRate), "Rattle shake frequency", "rad/s", 5, 90);
    }

    /// <summary>Die Verfolgerkamera zittert mit dem Tempo und kräftiger, wenn das Motorrad wegen Schäden rüttelt.</summary>
    void MotorShake(float weight)
    {
        float pulse = cfg.motorShake * weight * BikePulse;
        cy += .026f * pulse;
        pan += .004f * pulse;
        roll += .006f * pulse;
    }

    void BikeCameraShake()
    {
        if (mild || !OnBikeSeat || showClock >= 0 || girlClock >= 0)
            return;
        MotorShake(bikeAir ? .25f : 1);
        float pace = bikeAir ? 0 : Sat(Abs(bikeSpeed) / Max(5, cfg.highwayPace)),
            fault = cfg.faultShake * Sat(bikeWobble + bikeShake),
            drive = cfg.driveShake * Mathf.Pow(pace, cfg.driveShakePace),
            slow = Sin(clock * cfg.driveShakeRate) + .5f * Sin(clock * cfg.driveShakeRate * 1.73f),
            hard = Sin(clock * cfg.faultShakeRate) + .5f * Sin(clock * cfg.faultShakeRate * 1.41f);
        cy += .018f * (drive * slow + fault * hard);
        pan += .0018f * (drive * slow + fault * hard);
        roll += .0025f * (drive * Sin(clock * cfg.driveShakeRate * .61f) + fault * Sin(clock * cfg.faultShakeRate * .77f));
    }

    int bikeShot; // Einstellung im letzten Bild: 0 = zu Fuß, sonst auf dem Motorrad
    float bikeShotClock = -99, // clock beim letzten Wechsel
        bikeShotOver; // m, um die der Übergang über die Köpfe steigt
    Vector3 bikeEyeFrom, // Kamera beim Wechsel
        bikeEyeLast, // dasselbe im letzten Bild
        bikeEyeHero; // Ort der Figur im letzten Bild
    Vector4 bikeViewFrom, // Blickrichtung, Neigung, Sichtfeld, Rollen
        bikeViewLast;

    /// <summary>Gleitet nach einem Wechsel der Einstellung vom letzten Bild zur neuen Kamera.</summary>
    void BlendBikeCamera()
    {
        int shot = !(InYard && OnBikeSeat) ? 0
            : girlClock >= 0 ? girlClock < GirlReach ? 4 : 5
            : Approaching ? 4
            : showClock >= 0 ? 3
            : bike == Bike.Building ? 2
            : 1;
        Vector3 hero = HeroPoint;
        // Ein Ortswechsel (Kapitelsprung, Rücksetzen) ist ein Schnitt, kein Übergang
        bool cut = (hero - bikeEyeHero).sqrMagnitude > 16;
        if (cut)
            bikeShotClock = -99;
        else if (shot != bikeShot)
        {
            bikeShotClock = clock;
            bikeShotOver = shot >= 4 != bikeShot >= 4 ? 1.7f : 0; // vor und hinter dem Motorrad: nicht durch die Fahrer
            (bikeEyeFrom, bikeViewFrom) = (bikeEyeLast, bikeViewLast);
        }
        bikeShot = shot;
        float part = cfg.bikeCameraBlend <= 0 || clock < bikeShotClock ? 1 : Sat((clock - bikeShotClock) / cfg.bikeCameraBlend);
        if (part < 1)
        {
            part = Smooth01(part);
            Vector3 eye = Vector3.Lerp(bikeEyeFrom, new Vector3(cx, cy, cz), part);
            (cx, cy, cz) = (eye.x, eye.y + bikeShotOver * Sin(part * Mathf.PI), eye.z);
            ang = bikeViewFrom.x + Delta(ang - bikeViewFrom.x) * part;
            pan = Lerp(bikeViewFrom.y, pan, part);
            fov = Lerp(bikeViewFrom.z, fov, part);
            roll = Lerp(bikeViewFrom.w, roll, part);
        }
        bikeEyeLast = new Vector3(cx, cy, cz);
        bikeEyeHero = hero;
        bikeViewLast = new Vector4(ang, pan, fov, roll);
        if (shot == 0)
            return;
        // Zu Fuß geht es mit derselben Blickrichtung weiter
        yaw = ang;
        pitch = Mathf.Clamp(pan + .085f, -.35f, 1.13f);
        tilt = 0;
    }
}
