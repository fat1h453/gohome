using System.Collections.Generic;

// Regler der Seite Sky: Erde, Sterne, Flugobjekte und die Hand zur Erde nach der Bruchlandung.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float earthBearing = 22; // Richtung der Erde (Grad)
        public float earthHeight = 24; // Höhe ihrer Mitte über dem Horizont (Grad), hoch genug über den Bäumen
        public float earthRadius = 12; // scheinbarer Halbmesser (Grad), 0 = aus
        public float earthSpin = .8f; // Drehung (Grad je Sekunde)
        public float earthTilt = 23; // Neigung der Achse (Grad)
        public float earthFace = 0; // welche Seite zu Beginn sichtbar ist (Grad)
        public float earthShine = 1; // Helligkeit von Erde und Flugobjekten

        public float skyStars = 1.2f; // zusätzliche Sterne bei Nacht
        public float skyShooting = 20; // Sternschnuppen je Minute
        public float skyTraffic = 16; // Flugobjekte gleichzeitig
        public float skySpeed = 1; // Tempo der Flugobjekte
        public float skyObjectSize = 1.7f; // scheinbare Größe (Grad)
        public float skyTrail = 1; // Länge der Kondensstreifen und Schweife

        public float earthCamIn = 1.4f; // so lange fährt die Kamera auf die Erde zu (s)
        public float earthCamOut = 2.6f; // so lange gleitet sie zurück ins Spiel (s)
        public float earthCamZoom = 42f; // Brennweite bei der Erde (Grad)
        public float earthClearRange = 90f; // so weit darf die Erde zur Seite rücken, um freie Sicht zu haben (Grad), 0 = nie
        public float earthClearWide = 2.5f; // Breite der freien Schneise (m)
        public float earthCamLock = 1; // 1 = Blick ist während des Zooms gesperrt
        public float earthSeen = .9f; // so viel der Erde soll mindestens frei liegen (0 bis 1)
        public float earthCamRise = 12; // so hoch darf die Kamera dafür höchstens steigen (m)
        public float earthCamAside = 4; // so weit darf sie dafür zur Seite rücken (m)
        public float earthReachDelay = 1.6f; // Pause nach dem Aufwachen (s)
        public float earthReachTime = 3.4f; // Dauer der Geste (s), 0 = aus
        public float earthReachSide = 32; // Arm nach außen (Grad)
        public float earthReachLift = 16; // Arm höher als die Erde (Grad), mit der höheren Erde bleibt die Hand bei etwa 40°
    }

    IEnumerable<Tool> SkyTools()
    {
        const string page = "Sky";
        yield return Cfg(page, nameof(Tuning.earthBearing), "Earth direction", "°", 0f, 360f);
        yield return Cfg(page, nameof(Tuning.earthHeight), "Earth above the horizon", "°", -10f, 60f);
        yield return Cfg(page, nameof(Tuning.earthRadius), "Earth size", "°", 0f, 30f);
        yield return Cfg(page, nameof(Tuning.earthSpin), "Earth rotation", "°/s", 0f, 10f);
        yield return Cfg(page, nameof(Tuning.earthTilt), "Earth axis tilt", "°", -45f, 45f);
        yield return Cfg(page, nameof(Tuning.earthFace), "Side facing you at start", "°", 0f, 360f);
        yield return Cfg(page, nameof(Tuning.earthShine), "Earth and craft brightness", "x", .2f, 2f);
        yield return Cfg(page, nameof(Tuning.skyStars), "Extra stars at night", "x", 0f, 4f);
        yield return Cfg(page, nameof(Tuning.skyShooting), "Shooting stars per minute", "", 0f, 90f);
        yield return Cfg(page, nameof(Tuning.skyTraffic), "Flying objects at once", "", 0f, 60f, whole: true);
        yield return Cfg(page, nameof(Tuning.skySpeed), "Flying speed", "x", .1f, 4f);
        yield return Cfg(page, nameof(Tuning.skyObjectSize), "Flying object size", "°", .5f, 6f);
        yield return Cfg(page, nameof(Tuning.skyTrail), "Contrail length", "x", 0f, 3f);
        yield return Cfg(page, nameof(Tuning.earthCamIn), "Camera moves to the Earth in", "s", .1f, 6f);
        yield return Cfg(page, nameof(Tuning.earthCamOut), "Camera returns to play in", "s", .1f, 8f);
        yield return Cfg(page, nameof(Tuning.earthCamZoom), "Camera zoom on the Earth", "°", 20f, 56f);
        yield return Cfg(page, nameof(Tuning.earthClearRange), "Earth moves sideways for a clear view", "°", 0f, 180f);
        yield return Cfg(page, nameof(Tuning.earthClearWide), "Clear corridor width", "m", 0f, 8f);
        yield return Cfg(page, nameof(Tuning.earthCamLock), "Look locked during the Earth zoom", "", 0f, 1f, whole: true);
        yield return Cfg(page, nameof(Tuning.earthSeen), "Earth left uncovered at least", "x", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.earthCamRise), "Camera may rise for the Earth", "m", 0f, 30f);
        yield return Cfg(page, nameof(Tuning.earthCamAside), "Camera may move aside for the Earth", "m", 0f, 10f);
        yield return Cfg(page, nameof(Tuning.earthReachDelay), "Reach for Earth after", "s", 1.4f, 8f);
        yield return Cfg(page, nameof(Tuning.earthReachTime), "Reach for Earth lasts", "s", 0f, 8f);
        yield return Cfg(page, nameof(Tuning.earthReachSide), "Arm swung outwards", "°", -30f, 80f);
        yield return Cfg(page, nameof(Tuning.earthReachLift), "Arm raised above the Earth", "°", 0f, 70f);
    }
}
