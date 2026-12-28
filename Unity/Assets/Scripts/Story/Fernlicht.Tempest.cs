using UnityEngine;

public sealed partial class Fernlicht
{
    bool mastBroken, greenDragonLost;
    float flashAge, strikeAge, nextFlash, thunderDue, coldDue;
    Vector3 boltEnd, mastAtBreak;
    float SkyCold => story == StoryFlight ? Smooth01((DuelPart-DuelStarts)/(DuelClose-DuelStarts)) : 0;
    float RescueBlend
    {
        get
        {
            if (story != StoryFlight) return 0;
            float grip = Min((SlipPart-ReachPart)*.6f,cfg.riderHold*dragonPace/Max(1,PathLength));
            return Smooth01((DuelPart-ReachPart)/((SlipPart-ReachPart-grip)*.65f))
                 * Smooth01((SlipPart-DuelPart)/((SlipPart-ReachPart-grip)*.35f));
        }
    }
    Vector3 RescueHand => HeroPoint + Rotation(dragonDir,0,0) * new Vector3(.69f,1.52f,.18f);
    float RescueRecoil => story == StoryFlight ? Sin(Sat((DuelPart-SlipPart)/(DuelFalls-SlipPart))*Mathf.PI) : 0;
    void ClearSky()
    {
        flashAge = strikeAge = 99;
        nextFlash = coldDue = 0;
        thunderDue = -1;
    }

    void BreakMast()
    {
        mastBroken = true;
        antennaDropped = antennaOwned = false;
        dragonWait = -1;
    }

    void StormStep(float dt,float part)
    {
        flashAge += dt;
        strikeAge += dt;
        if (part < DuelStarts) return;
        Cue(ExtraSound.RainLoop,"ambience_rainwater",HeroPoint,true);
        coldDue -= dt;
        if (coldDue<=0)
        {
            Cue(ExtraSound.DuelCold,"shiver",HeroPoint);
            coldDue = cfg.skyBreath;
        }
        nextFlash -= dt;
        if (part >= StrikePart && !mastBroken)
        {
            mastAtBreak = HeroPoint + Rotation(dir,0,0)*new Vector3(.1f,2.1f,-.35f);
            if (Vector3.Distance(beaconAt,mastAtBreak)<1.9f)
                mastAtBreak=beaconAt;
            boltEnd = mastAtBreak;
            BreakMast();
            strikeAge = flashAge = thunderDue = 0;
            nextFlash = 1.5f;
            Burst(boltEnd.x,boltEnd.y,boltEnd.z,"kitGlowSpark",Whole(cfg.mastSparks),.07f);
            Cue(ExtraSound.MastSnap,"hookSnap",HeroPoint);
            if (!mild) shake = Max(shake,cfg.mastRecoil);
        }
        else if (nextFlash<=0 && thunderDue<0 && cfg.skyBoltMax>0)
        {
            boltEnd = dragonAt + Rotation(dragonDir,0,0)*new Vector3(Sin(clock*8)*14,-6,9);
            flashAge = 0;
            thunderDue = cfg.skyThunderDelay;
            nextFlash = Max(.2f,BetweenTimes(cfg.skyBoltMin,cfg.skyBoltMax));
        }
        if (thunderDue>=0 && (thunderDue-=dt)<=0)
        {
            Cue(ExtraSound.StormHit,"thunder1",HeroPoint);
            thunderDue = -1;
        }
        if (flashAge<cfg.skyBoltLife && flashes)
            storyVeil = new Color(.73f,.83f,1,cfg.stormFlash*(1-flashAge/cfg.skyBoltLife)*screenEffects);
    }

    void DrawDuelWeather()
    {
        float cold = SkyCold;
        if (cold<=0) return;
        Vector3 eye = new Vector3(cx,cy,cz);
        Quaternion turn = Rotation(ang,0,0);
        for (int layer=0;layer<2;layer++)
        {
            bool rain = layer==0;
            int n = Whole((rain ? cfg.skyRain : cfg.skySnow)*cold*(liteGraphics ? 40 : 110));
            for (int i=0;i<n;i++)
            {
                float t = clock*(rain?cfg.skyRainPace:cfg.skySnowPace);
                Vector3 p = eye+turn*new Vector3(
                    Mathf.Repeat(18*Scatter(i+14)+t*cfg.skyWind*3,18)-9,
                    6-Mathf.Repeat(12*Scatter(i+74)+12*t,12),
                    1+Mathf.Repeat(17*Scatter(i*7)-clock*6,17));
                if (rain) Bar("rainLine",p,p+turn*new Vector3(.08f*cfg.skyWind,-cfg.skyStreak,-.13f),.012f);
                else Obj("flake",p.x,p.y,p.z,t,cfg.skyFlake);
            }
        }
        TrailFX(ExtraFX.Mist,HeroPoint+Vector3.up*1.65f,turn*new Vector3(.3f,.25f,-.65f),
            Color.white,.2f,cold*cfg.coldMist*(.5f+.5f*Sin(clock*6.28f/cfg.skyBreath)));
        if (strikeAge<cfg.mastLife)
        {
            Vector3 at = mastAtBreak + turn*new Vector3(strikeAge*cfg.mastVelocity,-4.9f*strikeAge*strikeAge,0);
            ExtraPiece("kitMastNew",at,Quaternion.Euler(0,0,cfg.mastSpin*strikeAge),Vector3.one);
            TrailFX(ExtraFX.EmberFx,at,Vector3.down,Color.yellow,.25f,1-strikeAge/cfg.mastLife);
        }
        if (flashAge>=cfg.skyBoltLife) return;
        Vector3 end = boltEnd;
        for (int i=1;i<=12;i++)
        {
            Vector3 next = boltEnd+new Vector3(Sin(i*12.23f)*1.3f,i*1.7f,Cos(i*3.7f));
            Bar("ionRay",end,next,cfg.boltWidth*(flashes?1:.25f));
            end = next;
        }
        TrailFX(ExtraFX.ArcFx,boltEnd,Vector3.up,Color.cyan,.55f,flashes?1:.15f);
    }
}
