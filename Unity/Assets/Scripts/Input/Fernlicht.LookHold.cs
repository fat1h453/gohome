using System.Collections.Generic;

// Solange eine Kamerafahrt läuft und kurz danach wirken rechter Stick und Maus nicht. Regler: Debug-Seite "Cam".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float freeCamBlend = .4f; // s vom Ende der Fahrt bis zur freien Kamera
    }

    IEnumerable<Tool> LookHoldTools()
    {
        yield return Cfg(PageCamera, nameof(Tuning.freeCamBlend), "Delay until camera is free", "s", 0, 2);
    }

    float lookHold; // Restzeit der Sperre

    bool CameraScripted =>
        state == StateCrash
        || state == StateRescue
        || courtScene != 0
        || EarthHolds
        || BikeBusy
        || InYard && OnBikeSeat && (cfg.bikeLookFree < .5f || mountClock < cfg.mountTime)
        || Flinging;

    bool LookHeld => lookHold > 0 || CameraScripted;

    void TickLookHold(float dt) => lookHold = CameraScripted ? cfg.freeCamBlend : Max(0, lookHold - dt);
}
