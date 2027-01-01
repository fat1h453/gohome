using UnityEngine;

// Die tiefe, feste Barriere vor der Arena und alles, was zum eigenen Sprung des Motorrads gehört. Sie hebt sich nie:
// Man springt darüber, wer dagegen fährt, wird abgebremst und zurückgeworfen. Regler: Debug-Seite "Road".
public sealed partial class Fernlicht
{
    const float HurdleOut = 46, // Abstand der Barriere vom Arenamittelpunkt (Stadtmaß)
        HurdleHalf = .85f; // halbe Tiefe samt Motorrad

    bool bikeLeapt; // in der Luft durch den eigenen Sprung
    float bikeAirTime, jumpPose, hurdleSide, hurdleKick;

    void ResetHurdle() => (bikeLeapt, bikeAirTime, jumpPose, hurdleSide, hurdleKick) = (false, 0, 0, 0, 0);

    /// <summary>Zusätzliche Sitzhöhe der Figur: aufgestanden in der Luft, tief beim Einfedern.</summary>
    float JumpStance => cfg.jumpStance * jumpPose - .5f * Mathf.Clamp(bikeSag, 0, .12f);

    void TickHurdle(float dt)
    {
        jumpPose = Mathf.MoveTowards(jumpPose, bikeAir && bikeLeapt ? 1 : 0, dt * 6);
        Vector2 v = BikeInCity - Bowl;
        float d = v.x - HurdleOut;
        if (Abs(v.y) > 6 || Abs(d) > 8)
        {
            (hurdleSide, hurdleKick) = (0, 0);
            return;
        }
        if (hurdleKick != 0)
        {
            bikeAt.x += hurdleKick * dt;
            hurdleKick = Mathf.MoveTowards(hurdleKick, 0, 14 * dt);
        }
        bool over = bikeAt.y >= cfg.hurdleHigh;
        if (over || Abs(d) >= HurdleHalf || hurdleSide == 0)
        {
            // In der Luft darüber oder daneben: die Seite merken, auf die es beim Aufsetzen gehört
            hurdleSide = d >= 0 ? 1 : -1;
            if (over || Abs(d) >= HurdleHalf)
                return;
        }
        bikeAt.x = cfg.bikeSpotX + (BowlX + HurdleOut + hurdleSide * HurdleHalf) * CityScale;
        float into = -Sin(bikeTurn * Mathf.Deg2Rad) * bikeSpeed * hurdleSide; // Tempo in die Barriere hinein
        if (into <= .3f)
            return;
        hurdleKick = hurdleSide * Max(2, into * cfg.hurdleRecoil);
        bikeSpeed = 0;
        shake = Max(shake, mild ? .06f : .22f);
        BikeSound("knock", cfg.gateThud);
        if (!bikeJumps || raceState == Heat.Locked)
            Remark("race.jump", 2);
    }
}
