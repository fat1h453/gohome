$ErrorActionPreference = 'Stop'

$source = @'
using System;
using System.IO;
using System.Collections.Generic;

public static class AmbienceBuilder
{
    private sealed class Call
    {
        public double Start, Length, F0, F1, Gain, Vibrato;
        public int Shape;
    }

    private static double Clamp(double x) { return x < -1 ? -1 : (x > 1 ? 1 : x); }
    private static double Smooth(double x) { x = Math.Max(0, Math.Min(1, x)); return x*x*(3-2*x); }
    private static double Envelope(double t, double len, double attack, double release)
    {
        if (t < 0 || t >= len) return 0;
        return Smooth(t / attack) * Smooth((len - t) / release);
    }
    private static void AddCalls(List<Call> calls, Random rng, int kind)
    {
        if (kind == 0) // humid jungle canopy, vines, birds, frogs, apes and wildlife movement
        {
            for (double t=1.0; t<29; t+=.55+rng.NextDouble()*.82)
                calls.Add(new Call{Start=t,Length=.11+rng.NextDouble()*.2,F0=1250+rng.NextDouble()*1250,F1=1850+rng.NextDouble()*1500,Gain=.043+rng.NextDouble()*.035,Vibrato=5+rng.NextDouble()*5,Shape=0});
            for (double t=2.2; t<29; t+=2.8+rng.NextDouble()*2.2)
                calls.Add(new Call{Start=t,Length=.48+rng.NextDouble()*.35,F0=390+rng.NextDouble()*140,F1=270+rng.NextDouble()*90,Gain=.075,Vibrato=2,Shape=1});
            for (double t=4.0; t<29; t+=6+rng.NextDouble()*5)
                calls.Add(new Call{Start=t,Length=.65+rng.NextDouble()*.65,F0=340+rng.NextDouble()*80,F1=180+rng.NextDouble()*50,Gain=.075,Vibrato=1.5,Shape=2});
            for (double t=2.7; t<29; t+=3.5+rng.NextDouble()*4.8)
                calls.Add(new Call{Start=t,Length=.32+rng.NextDouble()*.3,F0=190+rng.NextDouble()*100,F1=520+rng.NextDouble()*180,Gain=.045,Vibrato=1.5,Shape=1});
            for (double t=3.8; t<29; t+=8+rng.NextDouble()*7)
                calls.Add(new Call{Start=t,Length=.42+rng.NextDouble()*.34,F0=145+rng.NextDouble()*45,F1=92+rng.NextDouble()*35,Gain=.12,Vibrato=1.1,Shape=2});
            for (double t=1.6; t<29; t+=3.1+rng.NextDouble()*3.8)
                calls.Add(new Call{Start=t,Length=.10+rng.NextDouble()*.035,F0=62+rng.NextDouble()*28,F1=43+rng.NextDouble()*20,Gain=.09,Vibrato=0,Shape=3});
        }
        else if (kind == 1) // autumn: sparse canopy creaks and leaf movement
        {
            for (double t=1.4; t<29; t+=4.4+rng.NextDouble()*4.6)
                calls.Add(new Call{Start=t,Length=.45+rng.NextDouble()*.55,F0=240+rng.NextDouble()*120,F1=175+rng.NextDouble()*65,Gain=.11,Vibrato=1.7,Shape=2});
        }
        else if (kind == 2) // blizzard: wind resonances
        {
            for (double t=2; t<29; t+=6.2+rng.NextDouble()*6.5)
                calls.Add(new Call{Start=t,Length=2.0+rng.NextDouble()*2.4,F0=142+rng.NextDouble()*42,F1=116+rng.NextDouble()*34,Gain=.052,Vibrato=.55,Shape=2});
        }
        else // rainy pond: gulls, seal-like barks, soft bubble calls
        {
            for (double t=1.2; t<29; t+=4.5+rng.NextDouble()*5.4)
                calls.Add(new Call{Start=t,Length=.65+rng.NextDouble()*.5,F0=690+rng.NextDouble()*240,F1=980+rng.NextDouble()*420,Gain=.12,Vibrato=4,Shape=1});
            for (double t=3.0; t<29; t+=7+rng.NextDouble()*6)
                calls.Add(new Call{Start=t,Length=.36+rng.NextDouble()*.22,F0=260+rng.NextDouble()*120,F1=210+rng.NextDouble()*80,Gain=.12,Vibrato=5,Shape=1});
            for (double t=1.5; t<29; t+=.72+rng.NextDouble()*.9)
                calls.Add(new Call{Start=t,Length=.055+rng.NextDouble()*.055,F0=650+rng.NextDouble()*650,F1=350+rng.NextDouble()*240,Gain=.055,Vibrato=0,Shape=0});
        }
    }
    private static double CallSample(Call c, double time)
    {
        double local=time-c.Start, env=Envelope(local,c.Length,.06,Math.Max(.07,c.Length*.32));
        if (env<=0) return 0;
        double p=local/c.Length, f=c.F0+(c.F1-c.F0)*p;
        f*=1+Math.Sin(local*2*Math.PI*c.Vibrato)*.018;
        double phase=2*Math.PI*(c.F0*local+(c.F1-c.F0)*local*local/(2*c.Length));
        double wave=Math.Sin(phase);
        if(c.Shape==1) wave=.72*wave+.2*Math.Sin(phase*1.51)+.08*Math.Sin(phase*2.03);
        if(c.Shape==2) wave=.65*wave+.24*Math.Sin(phase*.51)+.11*Math.Sin(phase*1.97);
        if(c.Shape==3) wave=.7*wave+.2*Math.Sin(phase*2.7)+.1*Math.Sin(phase*4.1);
        return wave*env*c.Gain;
    }
    public static void Build(string path, int kind)
    {
        const int rate=22050, seconds=30, crossfade=2;
        int count=rate*seconds;
        Random rng=new Random(98731+kind*7919);
        List<Call> calls=new List<Call>(); AddCalls(calls,rng,kind);
        short[] pcm=new short[count];
        double low=0, mid=0, high=0;
        for(int i=0;i<count;i++)
        {
            double t=(double)i/rate;
            double n=rng.NextDouble()*2-1;
            low += .0028*(n-low); mid += .045*(n-mid); high += .24*(n-high);
            double gust=.58+.25*Math.Sin(2*Math.PI*t/8.7+kind)+.12*Math.Sin(2*Math.PI*t/3.1+kind*.7);
            double sample=0;
            if(kind==0)
            {
                double canopyGust=.68+.19*Math.Sin(2*Math.PI*t/9.1)+.09*Math.Sin(2*Math.PI*t/4.3+1.4);
                double canopy=(.12*low+.065*(mid-low))*canopyGust;
                double leaves=.027*(high-mid)*(.45+.35*Math.Sin(t*.83+Math.Sin(t*.21)));
                double leafSwish=0, pulse=Math.Sin(t*.71+Math.Sin(t*.17))*Math.Sin(t*.39+1.1);
                if(pulse>.70) leafSwish=(pulse-.70)*.19*(high-mid);
                double pond=.021*(mid-low)+.012*low*(.5+.5*Math.Sin(2*Math.PI*t/6.4));
                sample=canopy+leaves+leafSwish+pond;
            }
            else if(kind==1)
            {
                double wind=(.20*low+.12*(mid-low))*gust;
                double rustle=.018*(n-mid);
                double leafBurst=0;
                double pulse=Math.Sin(t*1.71+Math.Sin(t*.19))*Math.Sin(t*.47+1.3);
                if(pulse>.79) leafBurst=(pulse-.79)*.34*(n-mid);
                sample=wind+rustle+leafBurst;
            }
            else if(kind==2)
            {
                double gusting=.40+.23*Math.Sin(2*Math.PI*t/11.9+Math.Sin(t*.09))+.18*Math.Sin(2*Math.PI*t/5.8+1.8)+.11*Math.Sin(2*Math.PI*t/3.3+.7);
                gusting=Math.Max(.10,gusting);
                double galeBody=(.34*low+.20*(mid-low))*gusting;
                double blownSnowHiss=(.19*(n-mid)+.065*(mid-low))*(.56+.44*Math.Sin(2*Math.PI*t/8.6+1.2));
                double gustFront=0;
                double swirl=Math.Sin(t*.77+Math.Sin(t*.13)*2.1)*Math.Sin(t*.23+2.4);
                if(swirl>.42)gustFront=(swirl-.42)*.29*(n-mid);
                double distantRoar=.085*low*(.5+.5*Math.Sin(2*Math.PI*t/17.5));
                double powderRush=.035*(high-mid)*(.45+.55*Math.Sin(2*Math.PI*t/4.2+Math.Sin(t*.31)));
                sample=galeBody+blownSnowHiss+gustFront+distantRoar+powderRush;
            }
            else
            {
                double rain=.085*(n-mid)+.04*(mid-low);
                double swell=.05*low*(.55+.45*Math.Sin(2*Math.PI*t/5.8));
                double drops=0;
                double dropPhase=(t*31.7+Math.Sin(t*2.11)*3)%1.0;
                if(dropPhase<.018) drops=.11*(1-dropPhase/.018)*(n-mid);
                sample=rain+swell+drops;
            }
            for(int j=0;j<calls.Count;j++) sample+=CallSample(calls[j],t);
            sample=Clamp(sample*.82);
            pcm[i]=(short)(sample*32767);
        }
        int fade=rate*crossfade;
        for(int i=0;i<fade;i++)
        {
            double a=(double)i/fade;
            int tail=count-fade+i;
            pcm[tail]=(short)(pcm[tail]*(1-a)+pcm[i]*a);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using(BinaryWriter w=new BinaryWriter(File.Create(path)))
        {
            int dataBytes=count*2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+dataBytes);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(dataBytes);for(int i=0;i<count;i++)w.Write(pcm[i]);
        }
    }
}
'@

Add-Type -TypeDefinition $source
$resourceDir = Join-Path $PSScriptRoot '..\Unity\Assets\Resources'
[AmbienceBuilder]::Build((Join-Path $resourceDir 'ambience_jungle.wav'), 0)
[AmbienceBuilder]::Build((Join-Path $resourceDir 'ambience_autumn.wav'), 1)
[AmbienceBuilder]::Build((Join-Path $resourceDir 'ambience_blizzard.wav'), 2)
[AmbienceBuilder]::Build((Join-Path $resourceDir 'ambience_rainwater.wav'), 3)
