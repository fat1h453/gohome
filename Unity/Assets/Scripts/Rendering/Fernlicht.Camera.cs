using UnityEngine;

// Kameraführung.
public sealed partial class Fernlicht
{
    float earthCam; // 0 = normale Kamera, 1 = steht still und zoomt auf die Erde (Geste zur Erde)
    float earthCamClock; // Zeit des letzten Bildes der Erdkamera
    Vector3 earthHeld; // Standort der Kamera bei Beginn der Geste

    /// <summary>
    /// Während der Hand zur Erde bleibt die Kamera an ihrem Platz stehen und zoomt leicht auf die Erde. Danach gleitet
    /// sie zurück. Standort, Blickrichtung und Brennweite gehen gemeinsam und mit weichem Anlauf über, es gibt keinen
    /// Sprung. Reduzierte Bewegung schaltet die Fahrt ab.
    /// </summary>
    void EarthReachCamera()
    {
        if (EarthPassed)
        {
            earthCam = 0;
            if (gesture == GestureEarth)
                gesture = GestureNone;
            return;
        }
        bool reaching = gesture == GestureEarth && !mild && !characterEditorOpen;
        if (reaching && earthCam <= 0)
            earthHeld = EarthViewSpot(new Vector3(cx, cy + cfg.earthStartLift, cz));
        float step = Mathf.Clamp(clock - earthCamClock, 0, .1f);
        earthCamClock = clock;
        earthCam = mild
            ? 0
            : Mathf.MoveTowards(earthCam, reaching ? 1 : 0, step / Max(.05f, reaching ? cfg.earthCamIn : cfg.earthCamOut));
        if (earthCam <= 0)
            return;
        float k = Smooth01(earthCam),
            normalAng = ang,
            normalPan = pan;
        (cx, cy, cz) = (Lerp(cx, earthHeld.x, k), Lerp(cy, earthHeld.y, k), Lerp(cz, earthHeld.z, k));
        Vector3 earth = new Vector3(cx, cy, cz) + EarthWay() * EarthFar;
        LookAt(earth.x, earth.y, earth.z);
        ang = normalAng + Delta(ang - normalAng) * k;
        pan = Lerp(normalPan, pan, k);
        fov = Lerp(fov, cfg.earthCamZoom, k);
        roll *= 1 - k;
    }

    /// <summary>Berechnet Kameraposition und Blickwinkel für Spiel, Absturz und Gespräch.</summary>
    void CameraPose()
    {
        roll = 0;
        fov = 56;
        if (state == StateCrash)
        {
            if (flightLanding)
            {
                FlightLandingCamera(); // endet genau in der Ansicht, die hier folgt
                return;
            }
            float k = Sat(sceneTime / 3.55f);
            (cx, cy, cz) = (12 - 4 * k, 12 - 7 * k, -1 + 2 * k); // wie CrashEye
            float sinceImpact=sceneTime-BotImpact;
            float braceShot=Smooth01(Sat((sceneTime-1.1f)/1.8f));
            Vector3 crashFocus=new Vector3(-7,1.62f+21*(1-k)+1.85f*braceShot,9+29*(1-k));
            fov=Lerp(56,mild ? 51 : 42,braceShot);
            if (sinceImpact>=0 && terminal!=null)
            {
                Matrix4x4 impactRoot=BotOnShip(WreckPlace(0));
                Vector3 flyingArm=LostArmPose(impactRoot,sinceImpact).GetColumn(3);
                Vector3 flyingHead=LostHeadPose(impactRoot,sinceImpact).GetColumn(3);
                Vector3 middle=(flyingArm+flyingHead)*.5f;
                float follow=Smooth01(Sat(sinceImpact/.32f));
                crashFocus=Vector3.Lerp(crashFocus,middle,follow);
                // Beide Flugbahnen im Bild halten, auch bei verschiedenen Landezeiten.
                float settle=Smooth01(Sat(sinceImpact/Max(.4f,Max(cfg.botArmTime,cfg.botHeadTime))));
                float framing=Max(7.5f,5+1.65f*Vector3.Distance(flyingArm,flyingHead));
                Vector3 shot=middle+new Vector3(.69f,.44f,-.79f).normalized*framing;
                Vector3 cameraAt=Vector3.Lerp(new Vector3(cx,cy,cz),shot,settle*(mild ? .35f : 1f));
                cx=cameraAt.x; cy=cameraAt.y; cz=cameraAt.z;
                fov=Lerp(fov,54,follow);
            }
            LookAt(crashFocus.x,crashFocus.y,crashFocus.z);
            if (!mild && sceneTime > 3.51f)
                roll = .096f * Sin(clock * 38) * Sat(4.5f - sceneTime);
            return;
        }
        if (InYard && (OnBikeSeat || Tossed))
        {
            BikeCamera();
            BlendBikeCamera();
            ProbeCamera();
            return;
        }
        FollowFlight();
        FollowStory();
        float len = DragonCamera(cfg.distance - zoom * 1.6f);
        TickPoleView();
        float shoulder = cfg.shoulderOffset + .44f * zoom + poleAside;
        float head = camY + 1.43f - crouch * .31f - injury * .125f;
        float ax = -Sin(yaw) * Cos(pitch) * len + Cos(yaw) * shoulder;
        float az = -Cos(yaw) * Cos(pitch) * len - Sin(yaw) * shoulder;
        float ay = Sin(pitch) * len;
        float ratio = 1;
        TickSkyFree();
        for (int j = 4; j <= 16; j++)
        {
            float s = j / 16f;
            float a = x + ax * s,
                c = z + az * s;
            if (skyFree < .5f && H(a, c) + .27f > head + s * ay)
            {
                ratio = Max(.23f, s - .079f);
                break;
            }
        }
        float limit = Segment(x, head, z, ax, ay, az, .161f, true);
        ratio = Min(ratio, Max(.153f, limit - .017f));
        ratio = Min(ratio, RoomLimit(head, ax, ay, az)); // im Iglu nicht in den Schnee
        ratio = Min(ratio, TempleLimit(head, ax, ay, az));
        // Beim Rettungsflug über die Bäume würde jeder Ast die Kamera heranreißen
        if (state == StateRescue && rescueCarry && !grounded)
            ratio = Max(ratio, Sat((rescueTime - RescueCome - RescueLift) * 3));
        ratio = Lerp(ratio, 1, Curve(skyFree)); // am Drachen und an der Libelle hält nur der Boden Abstand
        if (story == StoryUfoFall)
            ratio = 1; // ebenso beim Absturz des UFOs
        cameraReach = Min(ratio, Lerp(cameraReach, ratio, (clock - lastCameraTime) * 7));
        lastCameraTime = clock;
        ratio = cameraReach;
        float tremor = mild ? 0 : shake * cfg.shakeScale;
        cx = x + ax * ratio;
        cz = z + az * ratio;
        cy = Max(-.53f, head + ay * ratio + tremor * .331f * Sin(clock * 81));
        if (skyFree > 0)
            cy = Max(cy, H(cx, cz) + cfg.flyCamClear * skyFree);
        ang = yaw;
        pan = pitch - .085f - (mild ? 0 : kick * cfg.kickScale);
        roll = mild
            ? 0
            : tilt * cfg.rollScale
                + tremor * .051f * Sin(clock * 76)
                + Sin(gait) * cfg.bob * Min(1, Dist(u, w) / 6);
        fov =
            cfg.baseFov
            - zoom * cfg.scope
            + (mild ? 0 : Dist(u, w) * .58f + Sin(grapple * 3.141593f) * 13);
        if (conversation > .001f)
        {
            float q = Curve(conversation);
            float bearing = Atan2(nx - x, nz - z) + .94f;
            float midX = .5f * (x + nx),
                midZ = .5f * (z + nz);
            float viewHeading = yaw + Delta(bearing - yaw) * q;
            float span = 4.54f + Max(0, D(nx, nz) - 2) * .62f;
            float offset = Lerp(shoulder, 0, q);
            float radius = Lerp(len * Cos(pitch) * ratio, span, q);
            cx = Lerp(x, midX, q) - Sin(viewHeading) * radius + Cos(viewHeading) * offset;
            cz = Lerp(z, midZ, q) - Cos(viewHeading) * radius - Sin(viewHeading) * offset;
            cy = Lerp(cy, Max(y, H(nx, nz)) + 2.15f, q);
            ang = viewHeading;
            pan = Lerp(pan, .163f, q);
            roll *= 1 - q;
            fov = Lerp(fov, 48, q);
        }
        EarthReachCamera();
        VisitCamera();
        DiveCamera();
        GulpCamera();
        DazeCamera();
        FlingCamera();
        CrashCamera();
        if (InYard && bike == Bike.Rusty && !mild)
            MotorShake(.7f * Sat(1 - Vector3.Distance(HeroPoint, CarFloor + bikeAt) / 6));
        BlendBikeCamera();
        ProbeCamera();
    }

    /// <summary>Freie Kamera der Editor-Prüfungen.</summary>
    void ProbeCamera()
    {
#if UNITY_EDITOR
        if (cameraProbe != null)
        {
            (cx, cy, cz) = (cameraProbe[0].x, cameraProbe[0].y, cameraProbe[0].z);
            LookAt(cameraProbe[1].x, cameraProbe[1].y, cameraProbe[1].z);
            roll = 0;
        }
#endif
    }
}
