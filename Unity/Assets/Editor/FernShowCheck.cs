using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

/// <summary>Inszenierung der Arena (KI-Plan 06). FernHolo.ShowCheck ohne -quit, Bilder nach FERN_OUT.</summary>
public static partial class FernHolo
{
    static int[] ThrillCounts => (int[])Get("thrillCount");

    static int Thrilled(string what) => ThrillCounts[(int)Enum.Parse(typeof(Fernlicht).GetNestedType("Thrills", Any), what)];

    static float Joy(float way) => (float)Call("JoyAt", way);

    static void ShowStep(float seconds, Action each = null)
    {
        for (int i = 0; i < seconds * 90 - .5f; i++)
        {
            Set("clock", (float)Get("clock") + 1f / 90);
            Call("TickRace", 1f / 90);
            Call("TickShow", 1f / 90);
            each?.Invoke();
        }
    }

    /// <summary>Kleinster und größter Abstand der Drohnen und Snack-Wagen zur Streckenmitte (Planmaß), dazu die Flughöhe.</summary>
    static (float drone, float droneMost, float low, float cart) ShowPlaces()
    {
        float scale = (float)Prop("ArenaSize") * (float)Prop("CityScale"), drone = 99, most = 0, low = 99, cart = 99;
        float Off(Vector3 at)
        {
            Vector3 flat = at - (Vector3)Call("CitySpot", 0f, 0f, 0f);
            return Mathf.Abs((float)Ask(Course, "Project", new object[] { new Vector2(flat.x, flat.z), 0f })) / scale;
        }
        for (int i = 0; i < ((IList)Get("showDrones")).Count; i++)
        {
            var at = (Vector3)Call("DroneAt", i);
            float off = Off(at);
            (drone, most, low) = (Mathf.Min(drone, off), Mathf.Max(most, off), Mathf.Min(low, at.y));
        }
        foreach (object c in (IList)Get("snackCarts"))
            cart = Mathf.Min(cart, Off((Vector3)Call("CartAt", c, null)));
        return (drone, most, low, cart);
    }

    static int Bright(Color32[] image) => image.Count(p => p.r + p.g + p.b > 660);

    public static void ShowCheck() => Play(() =>
    {
        object cfg = Get("cfg");
        HubStart();
        var page = ((Array)Call("Tools")).Cast<object>().Where(t => (string)Of(t, "page") == "Arena Show").Select(t => (string)Of(t, "key")).ToList();
        var fields = cfg.GetType().GetFields().Where(f => f.Name.StartsWith("show") && f.DeclaringType == cfg.GetType()).Select(f => f.Name)
            .Where(n => n is "showCheer" or "showVendors" or "showDrones" or "showScreen" or "showCut" or "showTalk" or "showSubtitles" or "showConfetti" or "showFire" || n.EndsWith("Volume")).ToList();
        Expect(fields.Count >= 18 && fields.All(w => page.Any(key => key.EndsWith("cfg." + w))), $"06 Regler auf der Seite Arena Show ({page.Count})");
        var clips = (IDictionary)Get("clips");
        foreach (string id in new[] { "crowdBed", "crowdRoar", "crowdChant", "crowdHonk", "hostTalk0", "hostTalk1", "hostTalk2", "snackBell", "camHum", "showLift", "showBurst", "confettiPop" })
            Expect(clips.Contains(id), "06 Klang " + id);
        var meshes = (IDictionary)Get("meshes");
        string missing = string.Join(" ", new[] { "fanJoy0", "fanFlag0", "fanSign0", "fanHands", "snackCart0", "snackItem0", "camDrone", "camEye", "camRotor", "arenaScreen", "hostPulpit", "raceHost", "showBit0" }.Where(id => !meshes.Contains(id)));
        UnityEngine.Debug.Log("FernHolo: fehlende Modelle (werden ausgelassen): " + missing);

        Set("bikeJumps", true);
        Set("flashes", true);
        Set("mild", false);
        StateOfRace("Grid");
        PlaceOnTrack(40, 0);
        ShowStep(9);
        float length = (float)Of(Course, "length");
        Expect((float)Get("showJoy") < .2f && Joy(40) < .3f, $"06 Ohne Ereignis ruhig: {Joy(40):0.00}");

        // Drohnen und Verkäufer bei allen Maßen neben der Fahrbahn
        foreach (float scale in new[] { .9f, 1.25f, 1f })
            foreach (float wide in new[] { 13f, 20f, 16f })
            {
                Put(cfg, "arenaSize", scale);
                Put(cfg, "arenaWide", wide);
                Set("snackCarts", Activator.CreateInstance(Field(game, "snackCarts").FieldType));
                ShowStep(.5f);
                var p = ShowPlaces();
                Expect(p.drone > wide / 2 + 2 && p.droneMost < 15.5f && p.low > 6.5f && p.cart > 15.5f,
                    $"06 Maßstab {scale}, Breite {wide}: Drohnen {p.drone:0.0} bis {p.droneMost:0.0} m neben der Mitte, {p.low:0.0} m hoch, Verkäufer ab {p.cart:0.0} m");
            }

        // Ein echtes Rennen: Jedes Ereignis hebt den Jubel an seiner Stelle, weit weg bleibt es ruhiger
        StateOfRace("Grid");
        Set("fieldReady", false);
        PlaceInBox();
        ShowStep(1);
        Expect(Phase == "Countdown", "06 Startbox startet");
        Render("show_grid");
        Render("show_grid", true);
        int before = ThrillCounts.Sum(), events = 0, weak = 0, even = 0;
        float drone = 99, cart = 99, low = 99, quiet = 99;
        ShowStep(45, () =>
        {
            int now = ThrillCounts.Sum();
            if (now > before)
            {
                events++;
                float here = Joy((float)Get("showJoyWay")), there = Joy((float)Get("showJoyWay") + length / 2);
                weak += here < .6f ? 1 : 0;
                even += there > here * .75f ? 1 : 0;
            }
            before = now;
            quiet = Mathf.Min(quiet, (float)Get("showJoy"));
            if (Time.frameCount >= 0 && (int)((float)Get("showTime") * 90) % 15 == 0)
            {
                var p = ShowPlaces();
                (drone, low, cart) = (Mathf.Min(drone, p.drone), Mathf.Min(low, p.low), Mathf.Min(cart, p.cart));
            }
        });
        Expect(Thrilled("Start") == 1, "06 Start gemeldet");
        Expect(events > 2 && weak == 0 && even == 0, $"06 Jubel folgt dem Rennen: {events} Ereignisse, {weak} zu schwach, {even} überall gleich, Überholen {Thrilled("Pass") + Thrilled("Lead") + Thrilled("Down")}, Ruhe bis {quiet:0.00}");
        Expect(drone > 10 && low > 6.5f && cart > 15.5f, $"06 Im Rennen: Drohnen ab {drone:0.0} m neben der Mitte, {low:0.0} m hoch, Verkäufer ab {cart:0.0} m");

        // Das Motorrad zieht vorbei
        object ahead = Field().OrderByDescending(r => (float)Of(r, "total")).First();
        int ups = Thrilled("Up");
        float way = (float)Of(ahead, "total");
        Set("bikeRaceWay", way - 6);
        Set("bikeWay", Mathf.Repeat(way - 6, length));
        PlaceOnTrack(way - 6, 3);
        ShowStep(.05f);
        PlaceOnTrack(way + 10, 3);
        ShowStep(.05f);
        Expect(Thrilled("Up") > ups && Joy((float)Get("bikeWay")) > .9f, $"06 Überholen durch das Motorrad: Jubel {Joy((float)Get("bikeWay")):0.00}");
        Render("show_race");
        Render("show_race");

        // Sprung
        int jumps = Thrilled("Jump");
        Set("showJoy", 0f);
        float calm = Joy((float)Get("bikeWay"));
        Set("bikeAir", true);
        Vector3 air = Bike3;
        Set("bikeAt", air + Vector3.up * 1.6f);
        Call("TickShow", .01f);
        Set("bikeAir", false);
        Set("bikeAt", air);
        Call("TickShow", .01f);
        Expect(Thrilled("Jump") == jumps + 1 && Joy((float)Get("bikeWay")) > calm + .5f, $"06 Sprung: Jubel {calm:0.00} auf {Joy((float)Get("bikeWay")):0.00}");

        // Optionen: reduzierte Bewegung und Blitzlicht
        float Hops()
        {
            float most = 0;
            for (int i = 0; i < 300; i++)
                most = Mathf.Max(most, (float)Call("GuestHop", (float)Get("bikeWay"), 1.5f, i));
            return most;
        }
        float Flicker()
        {
            float from = 99, to = 0, kept = (float)Get("clock");
            for (int i = 0; i < 40; i++)
            {
                Set("clock", kept + i * .05f);
                float p = (float)Call("LampPulse", 3);
                (from, to) = (Mathf.Min(from, p), Mathf.Max(to, p));
            }
            Set("clock", kept);
            return to - from;
        }
        float lively = Hops(), pulse = Flicker();
        Set("mild", true);
        float still = Hops(), stillPulse = Flicker();
        Set("mild", false);
        Set("flashes", false);
        float darkPulse = Flicker();
        Expect(lively > .3f && still == 0, $"06 Reduzierte Bewegung: Hüpfen {lively:0.00} m auf {still:0.00} m");
        Expect(pulse > .1f && stillPulse < .001f && darkPulse < .001f, $"06 Flutlicht pulsiert nur mit Blitzlicht und Bewegung: {pulse:0.00}, {stillPulse:0.00}, {darkPulse:0.00}");
        // Eine Rakete platzt: der helle Schlag nur mit Blitzlicht
        Set("rocketsLeft", 1);
        var rockets = (IList)Get("showRockets");
        for (int i = 0; i < 400 && !(rockets.Count > 0 && (bool)Of(rockets[0], "open")); i++)
            Call("TickFire", .01f);
        Vector3 burst = (Vector3)Prop("CarFloor") + (Vector3)Of(rockets[0], "at");
        LookFrom(burst - new Vector3(60, 30, 20), burst);
        int dim = Bright(Render("show_burst_soft"));
        Set("flashes", true);
        int flash = Bright(Render("show_burst"));
        Expect(flash > dim + 400, $"06 Feuerwerk ohne Blitzlicht sanfter: {flash} gegen {dim} helle Bildpunkte");
        for (int i = 0; i < 60; i++)
            Call("TickFire", .01f);
        Render("show_burst_late");

        // Bildschirm
        Vector3 foot = (Vector3)Call("ScreenFoot", 0, (Vector3)Prop("CarFloor"));
        void FromTrack(float from, float to)
        {
            Vector2 a = OnTrack(from, 0), b = OnTrack(to, 0);
            LookFrom(CityAt(a.x, a.y, 3), CityAt(b.x, b.y, 14));
        }
        FromTrack(45, 110);
        Set("showTaken", -99f);
        Render("show_screen");
        var image = (RenderTexture)Of(Get("showLens"), "image");
        FromTrack(520, 600);
        Render("show_screen_far");
        LookFrom(foot + new Vector3(150, 20, 10), foot + Vector3.up * 40);
        Render("show_screen_near");
        Expect(Varied(image) > 20, $"06 Bildschirm zeigt das Rennen ({Varied(image)} Farben)");
        for (int k = 0; k < 5; k++)
        {
            Call("NextShot", Enum.ToObject(typeof(Fernlicht).GetNestedType("Shot", Any), k));
            Set("showTaken", -99f);
            Flush();
            SaveTexture(image, "show_shot" + k);
        }
        Put(cfg, "showScreen", 0f);
        Set("showTaken", -99f);
        Render("show_screen_off");
        Expect((float)Get("showTaken") < -98, "06 Bildschirm aus: keine Aufnahme");
        Put(cfg, "showScreen", 1f);
        Vector3 caster = (Vector3)Prop("CarFloor") + (Vector3)Prop("CasterAt");
        Call("Thrill", Enum.Parse(typeof(Fernlicht).GetNestedType("Thrills", Any), "Lead"), 1f, 30f, 200f);
        LookFrom(caster + new Vector3(8, 1, -12), caster + Vector3.up);
        Render("show_host");
        object snack = ((IList)Get("snackCarts"))[0];
        var find = (Vector3)Prop("CarFloor") + (Vector3)Call("CartAt", snack, null);
        LookFrom(find + new Vector3(5, 2, 12), find + Vector3.up * .5f);
        Render("show_snack");
        NoLook();

        // Moderator: stumm bei 0, leere Texte blockieren nicht
        Expect(Enum.GetNames(typeof(Fernlicht).GetNestedType("Thrills", Any)).Where(n => n != "Count").All(n => ((string)Call("Txt", "show." + n.ToLowerInvariant() + "0")).Length > 5), "06 Texte des Moderators");
        Put(cfg, "showTalk", 0f);
        Set("casterLeft", 0f);
        ShowStep(4);
        Expect((float)Get("casterLeft") == 0, "06 Moderator stumm bei 0 Kommentaren");
        Put(cfg, "showTalk", 9f);

        // Bildzeit mit und ohne Inszenierung
        PlaceOnTrack(30, 0, 20);
        ShowStep(.1f);
        Set("rocketsLeft", 6);
        Set("confettiLeft", 9f);
        ShowStep(1.5f);
        float Cost()
        {
            Flush();
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < 40; i++)
            {
                Set("clock", (float)Get("clock") + 1f / 60);
                Flush();
            }
            return (float)watch.Elapsed.TotalMilliseconds / 40;
        }
        float full = Cost();
        foreach (string off in new[] { "showGear", "showVendors", "showDrones", "showScreen", "showConfetti" })
            Put(cfg, off, 0f);
        rockets.Clear();
        Set("confettiLeft", 0f);
        ShowStep(.02f);
        float bare = Cost();
        foreach (var (name, value) in new[] { ("showGear", .6f), ("showVendors", 6f), ("showDrones", 4f), ("showScreen", 1f), ("showConfetti", 1f) })
            Put(cfg, name, value);
        Expect(full < bare + 4, $"06 Bildzeit CPU im Editor: {full:0.0} ms mit, {bare:0.0} ms ohne Inszenierung");

        // Sieg: größter Jubel überall, Konfetti und Feuerwerk, auch während der Ehrung
        StateOfRace("Racing");
        Set("raceLaps", 1);
        Set("bikeRaceWay", length - 3);
        Set("bikeWay", length - 3);
        PlaceOnTrack(length - 3, 0);
        ShowStep(.03f);
        PlaceOnTrack(length + 2, 0);
        ShowStep(.05f);
        Expect(Thrilled("Win") == 1 && Joy(length / 2) > 1 && (float)Get("confettiLeft") > 5 && (int)Get("rocketsLeft") > 5,
            $"06 Sieg: Jubel auf der Gegengeraden {Joy(length / 2):0.00}, Konfetti {(float)Get("confettiLeft"):0} s, Raketen {(int)Get("rocketsLeft")}");
        for (int i = 0; i < 360; i++)
        {
            Set("clock", (float)Get("clock") + 1f / 90);
            Call("TickAwards", 1f / 90);
            Call("TickShow", 1f / 90);
        }
        Render("show_win");
        Expect(Joy(length / 2) >= 1, "06 Jubel hält während der Ehrung an");

        // Außerhalb ruht alles
        Place("City", 0, 60, 0, 0);
        Call("TickShow", .01f);
        Expect(((IList)Get("showDrones")).Count == 0 && ((IList)Get("snackCarts")).Count == 0, "06 Außerhalb der Arena läuft nichts");
    });

    static Color32[] ReadTexture(RenderTexture from, out Texture2D copy)
    {
        RenderTexture.active = from;
        copy = new Texture2D(from.width, from.height, TextureFormat.RGB24, false);
        copy.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0);
        RenderTexture.active = null;
        return copy.GetPixels32();
    }

    static int Varied(RenderTexture from)
    {
        var seen = new HashSet<int>(ReadTexture(from, out Texture2D copy).Select(p => p.r / 32 * 64 + p.g / 32 * 8 + p.b / 32));
        UnityEngine.Object.DestroyImmediate(copy);
        return seen.Count;
    }

    static void SaveTexture(RenderTexture from, string name)
    {
        ReadTexture(from, out Texture2D copy);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Target, name + ".png"), copy.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(copy);
    }
}
