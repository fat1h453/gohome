using UnityEngine;

public sealed partial class Fernlicht
{
    int QuietScene => story == StoryFlight || story == StoryToss ? 0
        : courtScene >= LaunchScene ? courtScene - LaunchScene + 1 : -1;

    float QuietGain => QuietScene switch
    {
        0 => cfg.quietDrakeAmbience,
        1 => cfg.quietBoostAmbience,
        2 => cfg.quietStarsAmbience,
        3 => cfg.quietDropAmbience,
        4 => cfg.quietSkidAmbience,
        5 => cfg.quietCraneAmbience,
        6 => cfg.quietWakeAmbience,
        _ => InYard && previousQuiet == 6 ? Lerp(cfg.quietWakeAmbience, 1, YardControl) : 1
    };

    int previousQuiet = -1;
    float quietClock, quietAge, yardInputAt;
    Vector3 quietOffset, quietFocus;
    float YardControl => yardInputAt < 0 ? 0 : cfg.yardBlend <= 0 ? 1 :
        Smooth01(Sat((yardClock - yardInputAt) / cfg.yardBlend));

    Vector3 CellOffset => new Vector3(-.44f, 0, -.9f).normalized * Max(cfg.quietBoostDistance, PodScale * 3)
        + Vector3.up * cfg.quietBoostHeight;

    void QuietCamera(int index)
    {
        if (index == 0)
        {
            float dt = Mathf.Clamp(clock - quietClock, 0, .1f);
            quietClock = clock;
            Vector3 focus = HeroPoint + Vector3.up;
            float distance = Max(cfg.quietDrakeDistance, 8);
            Vector3 goal = Rotation(dragonDir, 0, 0) * new Vector3(.65f, 0, -.76f).normalized * distance
                + Vector3.up * cfg.quietDrakeHeight;
            if (previousQuiet != 0)
                (quietAge, quietFocus, quietOffset) = (0, focus, goal);
            quietAge += dt;
            float rate = 1 - Mathf.Exp(-dt * cfg.quietDrakeFollow * (mild ? .65f : 1));
            quietFocus = focus + Vector3.ClampMagnitude(Vector3.Lerp(quietFocus, focus, rate) - focus, distance * .12f);
            quietOffset = Vector3.Lerp(quietOffset, goal, rate * Smooth01(Sat(quietAge / cfg.quietDrakeBlend)));
            quietOffset = quietOffset.normalized * Max(quietOffset.magnitude, distance * .8f);
        }
        else
        {
            // Ein gemeinsamer Blickwinkel ohne Nachlauf, auch beim Wechsel der Weltkoordinaten.
            quietOffset = CellOffset;
            quietFocus = podCentre;
            if (courtScene >= DescentScene)
            {
                // Krater und Ausstieg gemeinsam im Bild halten. Beim Aufprall steht die
                // Kamera bereits still und folgt weder dem Hüpfen noch dem Kran.
                quietFocus = Vector3.Lerp(LandingSpot, HangSpot, .55f);
                if (courtScene == DescentScene)
                    quietFocus += podCentre - DescentPoint(1);
            }
        }
        previousQuiet = index;
        Vector3 eye = quietFocus + quietOffset;
        (cx, cy, cz) = (eye.x, eye.y, eye.z);
        LookAt(quietFocus.x, quietFocus.y, quietFocus.z);
        roll = 0;
        fov = index == 0 ? 56 : cfg.baseFov;
    }

    void VoyageCamera()
    {
        if (characterEditorOpen) return;
        if (QuietScene >= 0)
        {
            QuietCamera(QuietScene);
            return;
        }
        if (InYard && previousQuiet == 6 && YardControl < 1)
        {
            // Exakt das letzte Kamerabild übernehmen, auch wenn sich die Figur sofort bewegt.
            if (yardInputAt < 0 && (Dist(u, w) > .01f || !grounded || aim || OnBikeSeat ||
                Abs(Delta(yaw - safeYaw)) > .001f || Abs(pitch - .12f) > .001f))
                yardInputAt = yardClock;
            float k = YardControl;
            Vector3 eye = Vector3.Lerp(quietFocus + quietOffset, new Vector3(cx, cy, cz), k);
            float heading = ang, tilt = pan;
            (cx, cy, cz) = (eye.x, eye.y, eye.z);
            LookAt(quietFocus.x, quietFocus.y, quietFocus.z);
            ang += Delta(heading - ang) * k;
            pan = Lerp(pan, tilt, k);
            roll *= k;
            fov = Lerp(cfg.baseFov, fov, k);
            return;
        }
        previousQuiet = -1;
        if (OnShell)
            ChapterView(ExtraView.RideView,HeroPoint+Vector3.up*.6f,-course.forward*5+Vector3.up*3+course.side*1.8f,
                sliding==1 ? EaseView(ExtraView.RideView,slideTime) : 1,.017f);
        if (ejecting)
            ChapterView(ExtraView.RadioView,Serpent+Vector3.up*1.75f+course.side,
                course.turn*new Vector3(1,2,-7),EaseView(ExtraView.RadioView,ejectAge));
        if (Offering)
            ChapterView(ExtraView.GiftView,QueenStand+Vector3.up*1.25f,new Vector3(2.4f,.55f,1.7f),
                EaseView(ExtraView.GiftView,courtClock));
        if (courtScene==MagicScene || courtScene==SealScene)
            ChapterView(ExtraView.MagicView,Vector3.Lerp(QueenStand+Vector3.up, podCentre,.68f),
                new Vector3(3.9f,2,6.1f),courtScene==MagicScene?EaseView(ExtraView.MagicView,courtClock):1);
    }

    void DrawCeremony()
    {
        if (courtScene==0 || BeyondCastle) return;
        Vector3 stone = crownAt;
        if (Offering)
        {
            Vector3 palms=(ropeHands[0]+ropeHands[1])*.5f;
            float offer=Smooth01(courtClock/cfg.courtOffer);
            Vector3 start=Vector3.Lerp(HeroPoint+Vector3.up,palms,offer);
            stone = Vector3.Lerp(start,throneHand,Smooth01((courtClock-cfg.courtOffer)/cfg.courtTake));
            stone = Vector3.Lerp(stone,crownAt,Smooth01((courtClock-GemTransfer)/cfg.courtCrown));
        }
        ExtraPiece("taleDiamond",stone,Quaternion.identity,Vector3.one*cfg.jewelSize*.36f);
        float glint=Offering && crownLit ? Sat(1-(courtClock-GemSet)/Max(.001f,cfg.jewelFlare)) : 0;
        DrawGlow(stone,.28f+glint,.55f,Color.cyan);
        if (courtScene!=MagicScene) return;
        Vector3 chest = HeroPoint+Vector3.up;
        Bar("ionRay",kingWand,chest,cfg.beamWidth);
        TrailFX(ExtraFX.ArcFx,chest,Vector3.up,Color.cyan,.6f,.6f);
        float open=Smooth01(courtClock/cfg.podOpen);
        Matrix4x4 gate=Matrix4x4.TRS(podCentre,Quaternion.identity,Vector3.one*PodScale);
        DrawCaptive(gate*Matrix4x4.Translate(new Vector3(-.32f*open,0,0))*Matrix4x4.Scale(Vector3.one*.64f));
        DrawCellIce(1-open);
    }

    void DrawCellIce(float sealedAmount)
    {
        // Zwei Ringe kennzeichnen die Öffnung auch dann, wenn die Eishülle fast durchsichtig ist.
        if (sealedAmount<1)
            for (int s=-1;s<=1;s+=2)
                ExtraPiece("iceHoop",podCentre+podTurn*Vector3.up*(s*PodScale*(1-sealedAmount)),
                    podTurn,Vector3.one*PodScale);
        Matrix4x4 mat = Matrix4x4.TRS(podCentre,podTurn,Vector3.one*PodScale);
        if (sealedAmount>.5f)
            ExtraPiece("cellFrame",podCentre,podTurn,Vector3.one*PodScale);
        if (CellShell() is Mesh shell)
            DrawHolo(HoloGlow,shell,mat,cfg.cellGlow*sealedAmount,new Color(.4f,.78f,1));
        TrailFX(ExtraFX.FrostFx,podCentre,Vector3.up*.6f,Color.cyan,PodScale,.28f*cfg.cellFrost);
    }

    void DrawPodActors()
    {
        Person(x,y,z,dir,coat ? 1 : 0,false);
        Vector3 centre=podCentre+occupant[1];
        float sit=hostSeat, pace=hostPace, gun=guardBlend;
        hostSeat=hostPace=guardBlend=0;
        inPodNpc=figureMoved=true;
        figureTurn=Matrix4x4.TRS(centre,RiderTurn(1),Vector3.one)*Matrix4x4.Translate(Vector3.down*.95f);
        DrawInuit(0,0,0,0);
        figureMoved=inPodNpc=false;
        hostSeat=sit; hostPace=pace; guardBlend=gun;
        if (courtScene>=SkidScene) DrawBentCell();
        else DrawCellIce(courtScene==SealScene?Smooth01(courtClock/cfg.podClose):1);
    }

    void DrawDeepSpace()
    {
        BeginFar();
        Vector3 eye=new Vector3(cx,cy,cz);
        if (courtScene==SpaceScene) DrawTumbleSpace(eye);
        if (courtScene>=DescentScene) DrawCarPlanet();
        if (courtScene==DescentScene)
        {
            Vector3 back=(DescentPoint(0)-DescentPoint(1)).normalized;
            DrawFireTrail(1.4f,back,44,2.6f);
            DrawGlow(podCentre,16,.6f,new Color(1,.5f,.18f));
        }
        EndFar();
    }
}
