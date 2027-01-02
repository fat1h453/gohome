using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Der Riesenbildschirm der Arena. Er zeigt das echte Rennen: Ein eigener Zeichenpuffer bekommt Feld, Motorrad und Moderator
// genau so, wie sie im Bild stehen, dazu Fernmodelle von Strecke, Tribünen und Besuchern. Deshalb kostet er nur wenige
// Zeichenaufrufe und wird nur neu gerechnet, wenn ein Bildschirm zu sehen ist. Gedreht wird mit den Kameradrohnen.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float showScreen = 1;
        public float showCut = 6; // s je Einstellung
        public float showRate = 12; // Bilder je Sekunde
        public float showBright = 1.35f;
    }

    IEnumerable<Tool> ScreenTools()
    {
        yield return Cfg(ShowPage, nameof(Tuning.showScreen), "Giant screen (on/off)", "", 0, 1, whole: true);
        yield return Cfg(ShowPage, nameof(Tuning.showCut), "Screen changes shot every", "s", 2, 20);
        yield return Cfg(ShowPage, nameof(Tuning.showRate), "Screen pictures per second", "", 2, 30);
        yield return Cfg(ShowPage, nameof(Tuning.showBright), "Screen brightness", "x", .3f, 2);
    }

    enum Shot { Leader, Bike, Duel, High, Host }

    static readonly Shot[] ShotOrder = { Shot.Leader, Shot.Bike, Shot.Duel, Shot.High, Shot.Bike, Shot.Host };
    Shot shot;
    float shotClock, // bis zum nächsten Schnitt (s)
        shotAge;
    int shotCount, // Schnitte bisher
        shotWho; // wer im Bild ist, racers.Count = Motorrad

    readonly CityLens showLens = new CityLens();
    CommandBuffer showDraw;
    bool showTaking, // in diesem Bild entsteht eine neue Aufnahme
        showFilm; // was jetzt gezeichnet wird, gehört in die Aufnahme
    float showTaken = -99; // clock der letzten Aufnahme
    readonly Dictionary<string, Batch> showFans = new Dictionary<string, Batch>();

    void TickShots(float dt)
    {
        shotAge += dt;
        if ((shotClock -= dt) <= 0)
            NextShot(ShotOrder[shotCount % ShotOrder.Length]);
    }

    void NextShot(Shot next)
    {
        if (next == Shot.Duel && showDuel < 0)
            next = Shot.Leader;
        shot = next;
        shotWho = next switch { Shot.Bike => racers.Count, Shot.Duel => showDuel, _ => showLeader };
        shotCount++;
        shotAge = 0;
        shotClock = Max(1, cfg.showCut);
    }

    /// <summary>Ein Ereignis holt die Kamera zu sich, außer der letzte Schnitt ist noch ganz frisch.</summary>
    void CutTo(Thrills what, float way)
    {
        if (shotAge < 1.5f && what != Thrills.Win)
            return;
        if (what is Thrills.Win or Thrills.Up or Thrills.Down or Thrills.Jump or Thrills.Last)
            NextShot(Shot.Bike);
        else if (what == Thrills.Idle)
            NextShot(Shot.Host);
        else
        {
            NextShot(Shot.Leader);
            for (int i = 0; i < racers.Count; i++)
                if (Abs(Circuit.Ahead(racers[i].way, way)) < 2)
                    shotWho = i;
        }
    }

    // Im Plan: hinter der Außentribüne am Ende der Zielgeraden und mitten im Innenfeld, beide Seiten zeigen das Bild
    static readonly Vector3[] ScreenPlaces = { new Vector3(-424, -16, 86), new Vector3(-250, 130, 135) }; // x, z, Blickrichtung (Grad)
    const float ScreenMiddle = 46, // Höhe der Bildmitte, über den Tribünendächern
        ScreenWide = 48,
        ScreenTall = 27,
        ScreenThick = .9f; // Mitte bis Bildfläche

    /// <summary>Ort eines Bildschirms am Boden, in der Welt.</summary>
    Vector3 ScreenFoot(int i, Vector3 floor)
    {
        Vector2 spot = ArenaCity(new Vector2(ScreenPlaces[i].x, ScreenPlaces[i].y));
        return floor + CitySpot(spot.x, spot.y);
    }

    void DrawScreens(Vector3 floor)
    {
        float scale = ArenaSize * CityScale;
        for (int i = 0; i < ScreenPlaces.Length; i++)
        {
            Vector3 foot = ScreenFoot(i, floor);
            if (!InView(foot.x, foot.z, 30 * scale))
                continue;
            Quaternion turn = Quaternion.Euler(0, ScreenPlaces[i].z, 0);
            float away = (foot - viewCamera.transform.position).magnitude;
            ExtraPiece(away > 2 * cfg.arenaDetail && meshes.ContainsKey("arenaScreen~") ? "arenaScreen~" : "arenaScreen", foot, turn, Vector3.one * scale);
            if (away > SightRange(Sight.Arena) + 60)
                continue;
            bool live = cfg.showScreen > .5f && showLens.image && showLens.image.IsCreated() && showTaken > -99;
            for (int side = 0; side < 2; side++)
            {
                Quaternion face = turn * Quaternion.Euler(0, 180 * side, 0);
                Vector3 mid = foot + Vector3.up * (ScreenMiddle * scale) + face * Vector3.forward * (ScreenThick * scale);
                if (Vector3.Dot(viewCamera.transform.position - mid, face * Vector3.forward) < 0)
                    continue;
                PrintQuad(live ? showLens.image : Texture2D.blackTexture, mid, face * Quaternion.Euler(0, 180, 0), ScreenWide * scale, ScreenTall * scale, live ? cfg.showBright : 1);
            }
        }
    }

    // ---------------------------------------------------------------- Aufnahme

    /// <summary>Blick der Fernsehkamera: nächste Drohne am Ziel, sonst ein Platz neben der Strecke. Relativ zu CarFloor.</summary>
    void ShotView(out Vector3 eye, out Vector3 aim, out float lens)
    {
        if (shot == Shot.Host)
        {
            aim = CasterAt + Vector3.up * 1.1f;
            eye = aim + Quaternion.Euler(0, CasterFacing + 18, 0) * new Vector3(0, .5f, 6.5f);
            lens = 34;
            return;
        }
        Vector3 at = SubjectAt(shotWho);
        aim = at + Vector3.up * .9f;
        if (shot == Shot.High)
        {
            float back = Circuit.Heading(WayOf(shotWho));
            eye = at - new Vector3(Sin(back), 0, Cos(back)) * 32 + Vector3.up * 26;
            lens = 40;
            return;
        }
        Vector2 beside = Circuit.Spot(WayOf(shotWho) + 9, (shotCount % 2 * 2 - 1) * DroneLane) / CityScale;
        eye = CitySpot(beside.x, beside.y) + Vector3.up * 4.5f;
        float best = 34;
        for (int i = 0; i < showDrones.Count; i++)
            if ((DroneAt(i) - at).magnitude < best)
                (best, eye) = ((DroneAt(i) - at).magnitude, DroneAt(i) - Vector3.up * .4f);
        lens = Mathf.Clamp(2 * Mathf.Atan(4.6f / Max(4, (eye - aim).magnitude)) * Mathf.Rad2Deg, 14, 60);
    }

    /// <summary>Am Anfang eines Bildes: Lohnt eine neue Aufnahme, wird die Kamera gestellt und die Kulisse vorgemerkt.</summary>
    void PrepareShow()
    {
        showTaking = showFilm = false;
        if (!InYard || !ShowAlive || !showReady || cfg.showScreen < .5f || Abs(clock - showTaken) < 1 / Max(1, cfg.showRate))
            return;
        bool seen = false;
        for (int i = 0; i < ScreenPlaces.Length; i++)
        {
            Vector3 foot = ScreenFoot(i, CarFloor);
            seen |= InView(foot.x, foot.z, 20) && (foot - viewCamera.transform.position).magnitude < SightRange(Sight.Arena);
        }
        if (!seen)
            return;
        ShotView(out Vector3 from, out Vector3 aim, out float lens);
        Camera eye = OpenShowEye();
        eye.transform.SetPositionAndRotation(CarFloor + from, Quaternion.LookRotation(aim - from));
        eye.fieldOfView = lens;
        GeometryUtility.CalculateFrustumPlanes(eye, showLens.planes);
        showTaking = true;
        showTaken = clock;
        showDraw ??= new CommandBuffer { name = "Arena screen" };
        showDraw.Clear();
        ShapeArena();
        Matrix4x4 place = Matrix4x4.TRS(CarFloor + CitySpot(GateA, HubC), Quaternion.identity, Vector3.one * (ArenaSize * CityScale)),
            risen = place * Matrix4x4.Scale(new Vector3(1, cfg.standRise, 1));
        FilmPart("arenaLand", place);
        for (int i = 0; i < ArenaTracks.Length; i++)
            FilmPart(ArenaTracks[i], place);
        for (int i = 0; i < ArenaStands.Length; i++)
            FilmPart(ArenaStands[i], risen);
        if (shot == Shot.Host)
            FilmPart("hostPulpit", Matrix4x4.TRS(CarFloor + CasterAt - Vector3.up * CasterFloor, Quaternion.Euler(0, CasterFacing, 0), Vector3.one));
        FilmGuests(CarFloor + from);
    }

    Camera OpenShowEye()
    {
        if (!showLens.eye)
        {
            var holder = new GameObject("Arena screen") { hideFlags = HideFlags.HideAndDontSave };
            Camera made = showLens.eye = holder.AddComponent<Camera>();
            made.enabled = made.allowHDR = made.allowMSAA = made.useOcclusionCulling = false;
            made.depthTextureMode = DepthTextureMode.None;
            made.cullingMask = 0;
            made.renderingPath = RenderingPath.Forward;
            made.clearFlags = CameraClearFlags.SolidColor;
            made.nearClipPlane = .3f;
            made.farClipPlane = 420;
        }
        if (!showLens.image)
            showLens.image = new RenderTexture(liteGraphics ? 320 : 512, liteGraphics ? 180 : 288, 24);
        if (!showLens.image.IsCreated())
            showLens.image.Create();
        showLens.eye.targetTexture = showLens.image;
        showLens.eye.aspect = ScreenWide / ScreenTall;
        showLens.eye.backgroundColor = Color.Lerp(new Color(.16f, .15f, .3f), new Color(.5f, .7f, .85f), ShownDaylight);
        return showLens.eye;
    }

    void FilmPart(string id, in Matrix4x4 place)
    {
        if (!meshes.TryGetValue(id, out Mesh mesh))
            return;
        Bounds box = mesh.bounds; // die Anlage ist nicht gedreht, die Kanzel klein
        var world = new Bounds(place.MultiplyPoint3x4(box.center), Vector3.Scale(box.size, place.lossyScale) + Vector3.one * 3);
        if (!GeometryUtility.TestPlanesAABB(showLens.planes, world))
            return;
        if (world.SqrDistance(showLens.eye.transform.position) > 400 && meshes.TryGetValue(CarNames(id).far, out Mesh far))
            mesh = far;
        showDraw.DrawMesh(mesh, place, materials[0], 0, 0, GlowBlock(id));
    }

    /// <summary>Besucher im Hintergrund der Aufnahme, gesammelt mit dem einfachsten Modell.</summary>
    void FilmGuests(Vector3 from)
    {
        SeatGuests();
        int count = Whole(cfg.arenaGuests),
            rows = Whole(cfg.standRows);
        foreach (GuestBlock block in guestBlocks)
        {
            Vector3 mid = CarFloor + block.mid;
            if ((mid - from).magnitude > 150 + block.reach || !GeometryUtility.TestPlanesAABB(showLens.planes, new Bounds(mid, Vector3.one * (2 * block.reach))))
                continue;
            for (int i = block.from; i < block.to; i++)
            {
                ArenaGuest guest = arenaGuests[i];
                if (guest.rank >= count || guest.row >= rows || !meshes.ContainsKey(guest.fan))
                    continue;
                if (!showFans.TryGetValue(guest.fan, out Batch batch))
                    showFans[guest.fan] = batch = new Batch { mesh = meshes[guest.fan] };
                if (batch.visible == BatchSize)
                    continue;
                batch.visibleAt[batch.visible++] = Matrix4x4.TRS(CarFloor + guest.at + Vector3.up * GuestHop(guest.way, JoyAt(guest.way), i), Quaternion.Euler(0, guest.yaw, 0), Vector3.one * cfg.vehicleScale);
            }
        }
        foreach (Batch batch in showFans.Values)
        {
            if (batch.visible > 0)
                showDraw.DrawMeshInstanced(batch.mesh, 0, materials[0], 0, batch.visibleAt, batch.visible);
            batch.visible = 0;
        }
    }

    /// <summary>Am Ende eines Bildes: Alles Bewegte ist eingetragen, jetzt entsteht die Aufnahme.</summary>
    void FinishShow()
    {
        if (!showTaking)
            return;
        showTaking = showFilm = false;
        RenderTexture previous = RenderTexture.active;
        const CameraEvent stage = CameraEvent.AfterForwardOpaque;
        showLens.eye.AddCommandBuffer(stage, showDraw);
        try { showLens.eye.Render(); }
        finally
        {
            showLens.eye.RemoveCommandBuffer(stage, showDraw);
            RenderTexture.active = previous;
        }
    }

    void ReleaseShow()
    {
        ReleaseEye(showLens);
        showLens.eye = null;
        showLens.image = null;
        showDraw?.Release();
        showDraw = null;
        showTaken = -99;
    }
}
