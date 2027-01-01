using System.Collections.Generic;

public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float skyClub;
        public float glassOn = 1f;
        public float glassPixels = 384f;
        public float glassRate = 60f;
        public float glassReach = 32f;
        public float glassLight = 1f;
        public float botApproach = 1.2f;
        public float botFlash = 1f;
        public float botClick = .85f;
        public float compareAngle = 0f;
        public float photoSize = 3f;
        public float galleryCount = 4f;
        public float adStandX = -11.65f;
        public float adStandZ = 24.7f;
        public float placeTime = 3f;
        public float adCount = 4f;
        public float photoReaction = 7f;
        public float dancers = 4f;
        public float tuxes = 4f;
        public float servers = 2f;
        public float bathers = 2f;
        public float clubMusic = .7f;
        public float discoBpm = 120f;
        public float clubSpin = 32f;
        public float clubHueA = .93f;
        public float clubHueB = .51f;
        public float clubWave = .07f;
        public float gazeRange = 28f;
        public float partyPace = 4f;
        public float clubDelay = .55f;
        public float mockShare = .65f;
        public float clownOn=1,clownCycle=19;
        public float clubLaugh = .65f;
        public float clubFoam = 22f;
        public float spraySeconds = 1.5f;
        public float corkHeight = 2.4f;
        public float clubPop = .8f;
        public float clubHiss = .58f;
        public float clubSip = .7f;
        public float sipSeconds = 2f;
        public float strokeSeconds = 2.5f;
    }

    IEnumerable<Tool> ClubTools()
    {
        yield return Cfg("City Photos", nameof(Tuning.glassOn), "Live mirrors", "", 0f, 1f, whole: true);
        yield return Cfg("City Photos", nameof(Tuning.glassPixels), "Mirror width (px)", "", 128f, 768f, whole: true);
        yield return Cfg("City Photos", nameof(Tuning.glassRate), "Mirror rate limit (Hz)", "", 5f, 60f, whole: true);
        yield return Cfg("City Photos", nameof(Tuning.glassReach), "Mirror distance (m)", "", 10f, 70f);
        yield return Cfg("City Photos", nameof(Tuning.glassLight), "Mirror brightness", "", .2f, 2f);
        yield return Cfg("City Photos", nameof(Tuning.botApproach), "Camera robot arrival (s)", "", .3f, 5f);
        yield return Cfg("City Photos", nameof(Tuning.botFlash), "Shutter flash", "", 0f, 2f);
        yield return Cfg("City Photos", nameof(Tuning.botClick), "Shutter sound", "", 0f, 2f);
        yield return Cfg("City Photos", nameof(Tuning.compareAngle), "Comparison angle (degrees)", "", -12f, 12f);
        yield return Cfg("City Photos", nameof(Tuning.photoSize), "Print width (m)", "", .9f, 3.3f);
        yield return Cfg("City Photos", nameof(Tuning.galleryCount), "Number of collages", "", 1f, 6f, whole: true);
        yield return Cfg("City Photos", nameof(Tuning.adStandX), "Roadside podium X", "", -12.4f, -10.6f);
        yield return Cfg("City Photos", nameof(Tuning.adStandZ), "Roadside podium Z", "", 24f, 25f);
        yield return Cfg("City Photos", nameof(Tuning.placeTime), "Delivery time (s)", "", .5f, 9f);
        yield return Cfg("City Photos", nameof(Tuning.adCount), "Roadside ads", "", 0f, 6f, whole: true);
        yield return Cfg("City Photos", nameof(Tuning.photoReaction), "Time between remarks (s)", "", 2f, 30f);
        yield return Cfg("Sky Party", nameof(Tuning.skyClub), "Use large club deck", "", 0, 1, whole: true);
        yield return Cfg("Sky Party", nameof(Tuning.dancers), "Dancers", "", 0f, 4f, whole: true);
        yield return Cfg("Sky Party", nameof(Tuning.tuxes), "Tuxedos", "", 0f, 4f, whole: true);
        yield return Cfg("Sky Party", nameof(Tuning.servers), "Waiters", "", 0f, 3f, whole: true);
        yield return Cfg("Sky Party", nameof(Tuning.bathers), "Swimmers", "", 0f, 2f, whole: true);
        yield return Cfg("Sky Party", nameof(Tuning.clubMusic), "Disco volume", "", 0f, 2f);
        yield return Cfg("Sky Party", nameof(Tuning.discoBpm), "Tempo (BPM)", "", 90f, 155f, whole: true);
        yield return Cfg("Sky Party", nameof(Tuning.clubSpin), "Light rotation (degrees per second)", "", 0f, 80f);
        yield return Cfg("Sky Party", nameof(Tuning.clubHueA), "Light A hue", "", 0f, 1f);
        yield return Cfg("Sky Party", nameof(Tuning.clubHueB), "Light B hue", "", 0f, 1f);
        yield return Cfg("Sky Party", nameof(Tuning.clubWave), "Pool waves", "", 0f, .11f);
        yield return Cfg("Sky Party", nameof(Tuning.gazeRange), "Gaze range (m)", "", 1f, 55f);
        yield return Cfg("Sky Party", nameof(Tuning.partyPace), "Party speed limit", "m/s", 1, 15);
        yield return Cfg("Sky Party", nameof(Tuning.clubDelay), "Reaction delay (s)", "", 0f, 4f);
        yield return Cfg("Sky Party", nameof(Tuning.mockShare), "Mocking guests (fraction)", "", 0f, 1f);
        yield return Cfg("Sky Party",nameof(Tuning.clownOn),"Scrapyard clown","",0,1,whole:true);
        yield return Cfg("Sky Party",nameof(Tuning.clownCycle),"Clown act interval","s",14,60);
        yield return Cfg("Sky Party", nameof(Tuning.clubLaugh), "Laughter volume", "", 0f, 2f);
        yield return Cfg("Sky Party", nameof(Tuning.clubFoam), "Foam bubbles", "", 0f, 50f, whole: true);
        yield return Cfg("Sky Party", nameof(Tuning.spraySeconds), "Spray duration (s)", "", .5f, 4f);
        yield return Cfg("Sky Party", nameof(Tuning.corkHeight), "Cork height (m)", "", .3f, 4f);
        yield return Cfg("Sky Party", nameof(Tuning.clubPop), "Cork volume", "", 0f, 2f);
        yield return Cfg("Sky Party", nameof(Tuning.clubHiss), "Fizz volume", "", 0f, 2f);
        yield return Cfg("Sky Party", nameof(Tuning.clubSip), "Sip volume", "", 0f, 2f);
        yield return Cfg("Sky Party", nameof(Tuning.sipSeconds), "Drinking time (s)", "", .5f, 5f);
        yield return Cfg("Sky Party", nameof(Tuning.strokeSeconds), "Wiper time (s)", "", .6f, 6f);
    }
}
