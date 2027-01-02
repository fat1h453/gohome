using UnityEngine;

public sealed partial class Fernlicht
{
    enum ExtraSound { BuildSnap, StormHit, MastSnap, DuelCold, RainLoop, SprayHiss, LavaHiss, SnakePop, RadioCatch, RotorLoop, ServoGrip, GemClick, KingPull, PodSlam, HeroYell, InuitYell, PodCrash,
        WreckFire, SpaceHit, HyperLoop, ScrapMotor, CarHorn, ApeMurmur, Flutter, CellFire,
        CraneMotor, HookShot, DoorRip }
    (float gain, float range, float fade, float pause) Settings(ExtraSound id) => id switch
    {
        ExtraSound.BuildSnap => (cfg.buildSnapGain, cfg.buildSnapRange, cfg.buildSnapFade, cfg.buildSnapPause),
        ExtraSound.StormHit => (cfg.stormHitGain, cfg.stormHitRange, cfg.stormHitFade, cfg.stormHitPause),
        ExtraSound.MastSnap => (cfg.mastSnapGain, cfg.mastSnapRange, cfg.mastSnapFade, cfg.mastSnapPause),
        ExtraSound.DuelCold => (cfg.duelColdGain, cfg.duelColdRange, cfg.duelColdFade, cfg.duelColdPause),
        ExtraSound.RainLoop => (cfg.rainLoopGain, cfg.rainLoopRange, cfg.rainLoopFade, cfg.rainLoopPause),
        ExtraSound.SprayHiss => (cfg.sprayHissGain, cfg.sprayHissRange, cfg.sprayHissFade, cfg.sprayHissPause),
        ExtraSound.LavaHiss => (cfg.lavaHissGain, cfg.lavaHissRange, cfg.lavaHissFade, cfg.lavaHissPause),
        ExtraSound.SnakePop => (cfg.snakePopGain, cfg.snakePopRange, cfg.snakePopFade, cfg.snakePopPause),
        ExtraSound.RadioCatch => (cfg.radioCatchGain, cfg.radioCatchRange, cfg.radioCatchFade, cfg.radioCatchPause),
        ExtraSound.RotorLoop => (cfg.rotorLoopGain, cfg.rotorLoopRange, cfg.rotorLoopFade, cfg.rotorLoopPause),
        ExtraSound.ServoGrip => (cfg.servoGripGain, cfg.servoGripRange, cfg.servoGripFade, cfg.servoGripPause),
        ExtraSound.GemClick => (cfg.gemClickGain, cfg.gemClickRange, cfg.gemClickFade, cfg.gemClickPause),
        ExtraSound.KingPull => (cfg.kingPullGain, cfg.kingPullRange, cfg.kingPullFade, cfg.kingPullPause),
        ExtraSound.PodSlam => (cfg.podSlamGain, cfg.podSlamRange, cfg.podSlamFade, cfg.podSlamPause),
        ExtraSound.HeroYell => (cfg.heroYellGain, cfg.heroYellRange, cfg.heroYellFade, cfg.heroYellPause),
        ExtraSound.InuitYell => (cfg.inuitYellGain, cfg.inuitYellRange, cfg.inuitYellFade, cfg.inuitYellPause),
        ExtraSound.PodCrash => (cfg.podCrashGain, cfg.podCrashRange, cfg.podCrashFade, cfg.podCrashPause),
        ExtraSound.WreckFire => (cfg.wreckSoundGain, cfg.wreckSoundRange, .8f, 0),
        ExtraSound.SpaceHit => (cfg.spaceHitGain, 60, .1f, 0),
        ExtraSound.HyperLoop => (cfg.hyperGain, 60, .4f, 0),
        ExtraSound.ScrapMotor => (cfg.scrapMotorGain, cfg.scrapMotorRange, .5f, 0),
        ExtraSound.CarHorn => (cfg.carHornGain, cfg.scrapMotorRange, .1f, cfg.carHornPause),
        ExtraSound.ApeMurmur => (cfg.apeMurmurGain, 40, .3f, 0),
        ExtraSound.Flutter => (cfg.flutterGain, 18, .3f, 0),
        ExtraSound.CellFire => (cfg.cellFireGain, 60, cfg.cellFireFade, 0),
        ExtraSound.CraneMotor => (cfg.craneGain, 70, .25f, 0),
        ExtraSound.HookShot => (cfg.hookGain, 70, .02f, 0),
        ExtraSound.DoorRip => (cfg.ripGain, 70, .02f, 0),
        _ => default
    };

    enum ExtraView { ImpactView, RescueView, RideView, RadioView, GiftView, MagicView, SpaceView, GroundView }
    (float distance, float height, float fov, float shake, float roll, float focus, float blend, float pan) Settings(ExtraView id) => id switch
    {
        ExtraView.ImpactView => (cfg.impactViewDistance, cfg.impactViewHeight, cfg.impactViewFov, cfg.impactViewShake, cfg.impactViewRoll, cfg.impactViewFocus, cfg.impactViewBlend, cfg.impactViewPan),
        ExtraView.RescueView => (cfg.rescueViewDistance, cfg.rescueViewHeight, cfg.rescueViewFov, cfg.rescueViewShake, cfg.rescueViewRoll, cfg.rescueViewFocus, cfg.rescueViewBlend, cfg.rescueViewPan),
        ExtraView.RideView => (cfg.rideViewDistance, cfg.rideViewHeight, cfg.rideViewFov, cfg.rideViewShake, cfg.rideViewRoll, cfg.rideViewFocus, cfg.rideViewBlend, cfg.rideViewPan),
        ExtraView.RadioView => (cfg.radioViewDistance, cfg.radioViewHeight, cfg.radioViewFov, cfg.radioViewShake, cfg.radioViewRoll, cfg.radioViewFocus, cfg.radioViewBlend, cfg.radioViewPan),
        ExtraView.GiftView => (cfg.giftViewDistance, cfg.giftViewHeight, cfg.giftViewFov, cfg.giftViewShake, cfg.giftViewRoll, cfg.giftViewFocus, cfg.giftViewBlend, cfg.giftViewPan),
        ExtraView.MagicView => (cfg.magicViewDistance, cfg.magicViewHeight, cfg.magicViewFov, cfg.magicViewShake, cfg.magicViewRoll, cfg.magicViewFocus, cfg.magicViewBlend, cfg.magicViewPan),
        ExtraView.SpaceView => (cfg.spaceViewDistance, cfg.spaceViewHeight, cfg.spaceViewFov, cfg.spaceViewShake, cfg.spaceViewRoll, cfg.spaceViewFocus, cfg.spaceViewBlend, cfg.spaceViewPan),
        ExtraView.GroundView => (cfg.groundViewDistance, cfg.groundViewHeight, cfg.groundViewFov, cfg.groundViewShake, cfg.groundViewRoll, cfg.groundViewFocus, cfg.groundViewBlend, cfg.groundViewPan),
        _ => default
    };

    enum ExtraFX { Mist, EmberFx, FrostFx, SteamFx, DustFx, ArcFx, PlumeFx }
    (float level, float hue, float reach, float duration, float budget) Settings(ExtraFX id) => id switch
    {
        ExtraFX.Mist => (cfg.mistLevel, cfg.mistHue, cfg.mistReach, cfg.mistDuration, cfg.mistBudget),
        ExtraFX.EmberFx => (cfg.emberFxLevel, cfg.emberFxHue, cfg.emberFxReach, cfg.emberFxDuration, cfg.emberFxBudget),
        ExtraFX.FrostFx => (cfg.frostFxLevel, cfg.frostFxHue, cfg.frostFxReach, cfg.frostFxDuration, cfg.frostFxBudget),
        ExtraFX.SteamFx => (cfg.steamFxLevel, cfg.steamFxHue, cfg.steamFxReach, cfg.steamFxDuration, cfg.steamFxBudget),
        ExtraFX.DustFx => (cfg.dustFxLevel, cfg.dustFxHue, cfg.dustFxReach, cfg.dustFxDuration, cfg.dustFxBudget),
        ExtraFX.ArcFx => (cfg.arcFxLevel, cfg.arcFxHue, cfg.arcFxReach, cfg.arcFxDuration, cfg.arcFxBudget),
        ExtraFX.PlumeFx => (cfg.plumeFxLevel, cfg.plumeFxHue, cfg.plumeFxReach, cfg.plumeFxDuration, cfg.plumeFxBudget),
        _ => default
    };


    Vector3 HeroPoint => new Vector3(x,y,z);
    float BetweenTimes(float lo,float hi) => UnityEngine.Random.Range(Min(lo,hi),Max(lo,hi));
    static float Smooth01(float k) => Mathf.SmoothStep(0,1,k);

    Matrix4x4 PropPose(string id)
    {
        switch (id)
        {
            case "fieldLens":
                return Matrix4x4.TRS(Vector3.zero,
                    Quaternion.Euler(cfg.fieldLensPitch, cfg.fieldLensYaw, cfg.fieldLensRoll),
                    Vector3.one * cfg.fieldLensFactor);
            case "fieldPad":
                return Matrix4x4.TRS(Vector3.zero,
                    Quaternion.Euler(cfg.fieldPadPitch, cfg.fieldPadYaw, cfg.fieldPadRoll),
                    Vector3.one * cfg.fieldPadFactor);
            case "fieldPen":
                return Matrix4x4.TRS(Vector3.zero,
                    Quaternion.Euler(cfg.fieldPenPitch, cfg.fieldPenYaw, cfg.fieldPenRoll),
                    Vector3.one * cfg.fieldPenFactor);
            case "shellSign":
                return Matrix4x4.TRS(new Vector3(cfg.shellSignShiftX, cfg.shellSignShiftY, cfg.shellSignShiftZ),
                    Quaternion.Euler(cfg.shellSignPitch, cfg.shellSignYaw, cfg.shellSignRoll),
                    Vector3.one * cfg.shellSignFactor);
            case "ruinRadio":
                return Matrix4x4.TRS(new Vector3(cfg.ruinRadioShiftX, cfg.ruinRadioShiftY, cfg.ruinRadioShiftZ),
                    Quaternion.Euler(cfg.ruinRadioPitch, cfg.ruinRadioYaw, cfg.ruinRadioRoll),
                    Vector3.one * cfg.ruinRadioFactor);
            case "ruinTape":
                return Matrix4x4.TRS(new Vector3(cfg.ruinTapeShiftX, cfg.ruinTapeShiftY, cfg.ruinTapeShiftZ),
                    Quaternion.Euler(cfg.ruinTapePitch, cfg.ruinTapeYaw, cfg.ruinTapeRoll),
                    Vector3.one * cfg.ruinTapeFactor);
            case "ruinCD":
                return Matrix4x4.TRS(new Vector3(cfg.ruinCDShiftX, cfg.ruinCDShiftY, cfg.ruinCDShiftZ),
                    Quaternion.Euler(cfg.ruinCDPitch, cfg.ruinCDYaw, cfg.ruinCDRoll),
                    Vector3.one * cfg.ruinCDFactor);
            case "ruinTube":
                return Matrix4x4.TRS(new Vector3(cfg.ruinTubeShiftX, cfg.ruinTubeShiftY, cfg.ruinTubeShiftZ),
                    Quaternion.Euler(cfg.ruinTubePitch, cfg.ruinTubeYaw, cfg.ruinTubeRoll),
                    Vector3.one * cfg.ruinTubeFactor);
            case "ruinMast":
                return Matrix4x4.TRS(new Vector3(cfg.ruinMastShiftX, cfg.ruinMastShiftY, cfg.ruinMastShiftZ),
                    Quaternion.Euler(cfg.ruinMastPitch, cfg.ruinMastYaw, cfg.ruinMastRoll),
                    Vector3.one * cfg.ruinMastFactor);
            case "rescueRadio":
                return Matrix4x4.TRS(new Vector3(cfg.rescueRadioShiftX, cfg.rescueRadioShiftY, cfg.rescueRadioShiftZ),
                    Quaternion.Euler(cfg.rescueRadioPitch, cfg.rescueRadioYaw, cfg.rescueRadioRoll),
                    Vector3.one * cfg.rescueRadioFactor);
            case "littleCar":
                return Matrix4x4.TRS(Vector3.zero,
                    Quaternion.Euler(cfg.littleCarPitch, cfg.littleCarYaw, cfg.littleCarRoll),
                    Vector3.one * cfg.littleCarFactor);
            case "bigRig":
                return Matrix4x4.TRS(Vector3.zero,
                    Quaternion.Euler(cfg.bigRigPitch, cfg.bigRigYaw, cfg.bigRigRoll),
                    Vector3.one * cfg.bigRigFactor);
            case "motorBike":
                return Matrix4x4.TRS(Vector3.zero,
                    Quaternion.Euler(cfg.motorBikePitch, cfg.motorBikeYaw, cfg.motorBikeRoll),
                    Vector3.one * cfg.motorBikeFactor);
            case "rideToy":
                return Matrix4x4.TRS(Vector3.zero,
                    Quaternion.Euler(cfg.rideToyPitch, cfg.rideToyYaw, cfg.rideToyRoll),
                    Vector3.one * cfg.rideToyFactor);
            default: return Matrix4x4.identity;
        }
    }

    MaterialPropertyBlock streetBlock;
    static readonly int StreetDistance = Shader.PropertyToID("_StreetDistance");

    void ExtraPiece(string id, Vector3 pos, Quaternion rotation, Vector3 scale)
    {
        Matrix4x4 old = parent;
        parent = Matrix4x4.TRS(pos,rotation,scale) * PropPose(id);
        MaterialPropertyBlock style = null;
        if (InYard && id.Length>=7 && id[0]=='c')
        {
            // Die Haeuserzeilen enthalten auch die Baum- und Laternenreihen.
            bool row = id.StartsWith("cityRow", System.StringComparison.Ordinal);
            float reach = row ? cfg.buildingReach : id switch
            {
                "cityDetail0L" or "cityDetail0R" or "cityDetail2L" or "cityDetail2R" => cfg.decorReach,
                "cityDetail1L" or "cityDetail1R" => cfg.advertReach,
                "cityLamp" => cfg.postReach,
                "cityPalace" => cfg.buildingReach,
                _ => 0
            };
            if (reach>0)
            {
                style = streetBlock ??= new MaterialPropertyBlock();
                style.SetVector(StreetDistance,new Vector4(reach*cfg.cityDrawFactor,cfg.cityBlend,
                    row ? cfg.treeReach*cfg.cityDrawFactor : 0, cfg.postReach*cfg.cityDrawFactor));
            }
        }
        Put(id,0,0,0,0,0,0,1,1,1,true,style);
        parent = old;
    }

    void Bar(string id, Vector3 a, Vector3 b, float radius)
    {
        Vector3 axis = b-a;
        if (axis.sqrMagnitude < .000001f) return;
        ExtraPiece(id,(a+b)*.5f,Quaternion.FromToRotation(Vector3.forward,axis),
            new Vector3(radius,radius,axis.magnitude));
    }

    // Effekte: feste Phasen statt Zufallsaufrufen in der Darstellung.
    void TrailFX(ExtraFX id,Vector3 centre,Vector3 drift, Color tint,float radius,float opacity)
    {
        var fx = Settings(id);
        if (fx.level<=0 || fx.duration<=0 || fx.budget<=0 || opacity<=0 ||
            (centre-new Vector3(cx,cy,cz)).sqrMagnitude > Sq(fx.reach)) return;
        Color.RGBToHSV(tint,out float hue,out float saturation,out float value);
        tint = Color.HSVToRGB(Mathf.Repeat(hue+fx.hue/360,1),saturation,value);
        int count = Mathf.RoundToInt(fx.budget*(liteGraphics?.35f:1));
        for (int i=0;i<count;i++)
        {
            float t = Mathf.Repeat(clock/fx.duration + Scatter(3*i+11),1);
            Vector3 offset = drift*t + radius*t*new Vector3(Sin(i*2.4f),Scatter(i),Cos(i*2.4f));
            DrawGlow(centre+offset, (.06f+radius*.42f*t), opacity*fx.level*Sin(3.14159f*t), tint);
        }
    }

    const int ExtraSounds = 32; // Plätze für alle Werte aus ExtraSound
    readonly AudioSource[] chapterVoices = new AudioSource[ExtraSounds];
    readonly float[] cueNext = new float[ExtraSounds];
    readonly float[] cueLife = new float[ExtraSounds];
    readonly Vector3[] cueAt = new Vector3[ExtraSounds];
    void Cue(ExtraSound id,string clip,Vector3 at,bool repeat=false)
    {
        int i = (int)id;
        cueAt[i] = at;
        AudioSource src = chapterVoices[i];
        if (repeat && src && src.isPlaying) { cueLife[i] = .05f; return; }
        if (clock < cueNext[i] || !clips.TryGetValue(clip,out AudioClip audio)) return;
        if (!src)
        {
            src = chapterVoices[i] = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0;
        }
        var gain = Settings(id);
        cueNext[i] = clock + gain.pause;
        src.loop = repeat;
        src.clip = audio;
        src.volume = 0;
        cueLife[i] = repeat ? .05f : audio.length;
        src.Play();
    }

    void MixChapter(float dt)
    {
        for (int i=0;i<chapterVoices.Length;i++)
        {
            AudioSource s = chapterVoices[i];
            if (!s || !s.isPlaying) continue;
            var mix = Settings((ExtraSound)i);
            cueLife[i] -= dt;
            float loudness = i==14 || i==15 ? bodySounds : effects;
            float vol = cueLife[i] <= 0 || state != StatePlaying ? 0 :
                QuietGain*loudness*mix.gain*Sat(1-Vector3.Distance(cueAt[i],HeroPoint)/mix.range);
            s.volume = Mathf.MoveTowards(s.volume,vol,dt/Max(.01f,Min(mix.fade,s.clip.length*.35f)));
            if (s.loop && vol <= 0 && s.volume <= 0) s.Stop();
        }
    }

    void ChapterView(ExtraView id,Vector3 focus,Vector3 offset,float weight=1,float jolt=0,float bank=0)
    {
        var lens = Settings(id);
        float blend = Smooth01(weight);
        float damp = mild ? 0 : 1;
        Vector3 goal = focus+Quaternion.Euler(0,lens.pan,0)*offset*lens.distance + Vector3.up*lens.height;
        Vector3 noise = new Vector3(Sin(clock*23),Cos(clock*33),Sin(clock*12));
        Vector3 eye = Vector3.Lerp(new Vector3(cx,cy,cz),goal+damp*noise*jolt*lens.shake,blend);
        float oldYaw = ang, oldPitch = pan;
        (cx,cy,cz) = (eye.x,eye.y,eye.z);
        LookAt(focus.x,focus.y+lens.focus,focus.z);
        ang = oldYaw + Delta(ang-oldYaw)*blend;
        pan = Lerp(oldPitch,pan,blend);
        roll = Lerp(roll,damp*(bank+lens.roll*Mathf.Deg2Rad),blend);
        fov = Lerp(fov,lens.fov,blend);
    }
    float EaseView(ExtraView view, float seconds) => Sat(seconds/Max(.01f,Settings(view).blend));
}
