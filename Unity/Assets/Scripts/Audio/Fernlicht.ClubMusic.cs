using UnityEngine;

public sealed partial class Fernlicht
{
    AudioSource clubSong;
    bool clubPaused;

    float ClubMix
    {
        get
        {
            if (!InYard || bike!=Bike.City) return 0;
            if (OnParty) return 1;
            float street=.24f*Smooth01(Sat(1-(BikeInCity-ShaftSpot).magnitude/65f));
            return Lerp(street,1,Sat(CabinHigh/DeckHigh));
        }
    }

    void MixClub()
    {
        if (!InYard || bike!=Bike.City || state!=StatePlaying)
        {
            if (clubSong && (clubSong.isPlaying || clubPaused))
            {
                clubPaused=InYard && bike==Bike.City && state==StatePaused;
                if (clubPaused) clubSong.Pause();
                else clubSong.Stop();
            }
            return;
        }
        if (!clubSong)
        {
            clubSong=gameObject.AddComponent<AudioSource>();
            clubSong.playOnAwake=false;
            clubSong.loop=true;
            clubSong.spatialBlend=0;
            clubSong.clip=ClubLoop();
        }
        clubSong.volume=Sat(music*cfg.clubMusic*.55f)*ClubMix;
        clubSong.pitch=cfg.discoBpm/120;
        if (!clubSong.isPlaying)
        {
            if (clubPaused) clubSong.UnPause();
            else clubSong.Play();
            clubPaused=false;
        }
    }

    // Vier Takte bei 120 BPM. Viertelkick, synkopierter Bass, offene Hi-Hat und kurze Akkorde.
    AudioClip ClubLoop()
    {
        const int rate=24000;
        float[] data=new float[8*rate];
        int[] roots={38,41,43,36};
        uint noise=1981;
        for (int i=0;i<data.Length;i++)
        {
            float t=(i%(rate/2))/(float)rate, u=t%.25f;
            int beat=i/(rate/2);
            float hz=440*Mathf.Pow(2,(roots[beat/4]-69)/12f);
            float bass=hz*(t<.25f?1:beat%2==0?2:1.5f);
            float env=Min(1,u*180)*Mathf.Exp(-14*u)*Sat((.25f-u)*120);
            float phase=2*Mathf.PI*u;
            float chord=Sin(phase*hz*4)+Sin(phase*hz*(beat/4==0?4.757f:5.04f))+Sin(phase*hz*6);
            noise=unchecked(noise*1664525u+1013904223u);
            float hiss=(noise>>8)/8388608f-1;
            data[i]=.46f*Sin(6.283185f*(47*t+3*(1-Mathf.Exp(-32*t))))*Mathf.Exp(-18*t)
                +env*(.32f*Sin(phase*bass)+(t>.24f ? .084f*chord:0))
                +hiss*((t>.24f ? .16f:.045f)*Mathf.Exp(-34*u)+(beat%2)*.24f*Mathf.Exp(-26*t));
        }
        AudioClip clip=AudioClip.Create("Skyline Disco",data.Length,1,rate,false);
        clip.SetData(data,0);
        return clip;
    }
}
