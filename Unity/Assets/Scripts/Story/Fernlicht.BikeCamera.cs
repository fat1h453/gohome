using System.Collections.Generic;
using UnityEngine;

// Feste Kamera auf dem Motorrad: Sie folgt von selbst, rechter Stick und Maus wirken nicht. Beim Auf- und Absteigen und
// zwischen den Einstellungen (Verfolger, Rampenbau, Spiegelszene) gleitet sie vom letzten Bild aus hinüber, danach ist sie
// zu Fuß wieder frei. Die Einstellungen selbst stehen in BikeCamera in Fernlicht.Motorbike.cs. Regler: Seite "Bike Camera".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float bikeCameraTilt = 0; // zusätzliche Neigung nach unten (Grad)
        public float bikeCameraFollow = 3.5f; // so schnell schwenkt sie der Fahrtrichtung nach (1/s)
        public float bikeCameraBlend = .9f; // Übergang beim Auf- und Absteigen (s)
        public float bikeLookFree = 0; // 1 = Umsehen mit Stick und Maus wie früher
    }

    IEnumerable<Tool> BikeCameraTools()
    {
        const string page = "Bike Camera";
        yield return Cfg(page, nameof(Tuning.bikeCameraTilt), "Chase camera tilts down", "°", -20, 30);
        yield return Cfg(page, nameof(Tuning.bikeCameraFollow), "Chase camera swings after the bike", "1/s", .5f, 15);
        yield return Cfg(page, nameof(Tuning.bikeCameraBlend), "Camera change takes", "s", 0, 3);
        yield return Cfg(page, nameof(Tuning.bikeLookFree), "Look around with stick and mouse", "", 0, 1, whole: true);
    }

    int bikeShot; // Einstellung im letzten Bild: 0 = zu Fuß, sonst auf dem Motorrad
    float bikeShotClock = -99; // clock beim letzten Wechsel
    Vector3 bikeEyeFrom, // Kamera beim Wechsel
        bikeEyeLast, // dasselbe im letzten Bild
        bikeEyeHero; // Ort der Figur im letzten Bild
    Vector4 bikeViewFrom, // Blickrichtung, Neigung, Sichtfeld, Rollen
        bikeViewLast;

    /// <summary>Gleitet nach einem Wechsel der Einstellung vom letzten Bild zur neuen Kamera.</summary>
    void BlendBikeCamera()
    {
        int shot = !(InYard && OnBikeSeat) ? 0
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
            (bikeEyeFrom, bikeViewFrom) = (bikeEyeLast, bikeViewLast);
        }
        bikeShot = shot;
        float part = cfg.bikeCameraBlend <= 0 || clock < bikeShotClock ? 1 : Sat((clock - bikeShotClock) / cfg.bikeCameraBlend);
        if (part < 1)
        {
            part = Smooth01(part);
            Vector3 eye = Vector3.Lerp(bikeEyeFrom, new Vector3(cx, cy, cz), part);
            (cx, cy, cz) = (eye.x, eye.y, eye.z);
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
