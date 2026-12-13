namespace BlastCircuit.Audio;

/// <summary>Original mono PCM cues. Pure synthesis makes the shipped assets deterministic and inspectable.</summary>
public sealed record SynthClip(int SampleRate, byte[] Pcm16, double DurationSeconds, double Peak, double Rms);

public static class SoundSynth
{
    public const int SampleRate = 44100;
    private static readonly Lazy<IReadOnlyDictionary<string,SynthClip>> Clips = new(CreateClips);
    public static IReadOnlyDictionary<string,SynthClip> GenerateAll() => Clips.Value;

    private static IReadOnlyDictionary<string,SynthClip> CreateClips()
    {
        var clips = new Dictionary<string,SynthClip>();
        // A hollow shell and a much shorter, higher rim strike give the toys a hard finish.
        Add("bomb", .16, (t,noise) =>
            Bend(t,460,138,.018,22) + .36*Bend(t,1240,760,.008,60)
            + .28*Bend(t-.042,300,190,.012,40) + .21*noise.Air*Decay(t,95));
        Add("kick", .22, (t,noise) =>
            Bend(t,310,74,.014,18) + .53*Bend(t,890,210,.018,38)
            + noise.Air*(.44*Decay(t,80) + .17*Puff(t,.061,.036)));
        Add("knockdown", .32, (t,noise) =>
            Bend(t,480,97,.014,19) + .29*noise.Breath*Decay(t,36)
            + .66*Bend(t-.047,275,630,.032,16) + .48*Bend(t-.127,535,205,.057,14));
        Add("lift", .19, (t,noise) =>
            .48*Bend(t,240,155,.012,35) + Bend(t-.023,255,690,.052,15)
            + .23*noise.Breath*Puff(t,.052,.038));
        Add("throw", .26, (t,noise) =>
            .53*Bend(t,350,840,.029,23) + .45*Bend(t-.048,790,180,.09,13)
            + (.41*noise.Breath + .14*noise.Air)*Puff(t,.083,.058));

        // A puff of air, a rising squeak and the valve snapping shut. Even Focus
        // can pump every 200 ms, so the accent lands well before the next stroke.
        void Pump(int charge, double pitch) => Add("pump-"+charge, .2, (t,noise) =>
            .34*noise.Breath*Puff(t,.033,.022) + Bend(t,pitch*.48,pitch,.043,9)
            + .24*Bend(t,pitch*.96,pitch*2,.043,16) + .38*Bend(t-.105,pitch*1.25,pitch,.01,35));
        Pump(1,440);
        Pump(2,554);
        Pump(3,659);

        // The flash stays quick at every size. The low shell and rolling noise
        // open out behind it as the fireball grows, then cool into soft puffs.
        void Blast(string size, double duration, double pitch) => Add("blast-"+size, duration, (t,noise) =>
        {
            double age=t/duration;
            double flash=Bend(t,760,130,.009,45) + .65*noise.Air*Decay(t,55);
            double shell=Bend(t,255,pitch,.022,4/duration) + .42*Bend(t,510,pitch*2,.022,6/duration);
            double roll=(.64*noise.Rumble + .28*noise.Breath)*Decay(age,3.5);
            double bloom=Puff(age,.24,.12) + .5*Puff(age,.49,.11);
            return Math.Tanh(.64*(flash + shell + roll + bloom*(.25*noise.Rumble + .095*noise.Air)));
        });
        Blast("small", .32, 99);
        Blast("medium", .54, 73);
        Blast("large", .81, 54);

        // The knockout follows the flash. Water answers the first impact with
        // bubbles at irregular intervals as the splash falls back down.
        Add("death", .58, (t,_) =>
            Bend(t-.04,580,920,.028,15) + Bend(t-.14,740,370,.058,10)
            + .84*Bend(t-.275,390,115,.115,8) + .24*Bend(t-.275,780,230,.115,13));
        Add("splash", .5, (t,noise) =>
            Bend(t,420,96,.02,21) + .45*noise.Breath*Puff(t,.068,.059) + .19*noise.Air*Puff(t,.105,.091)
            + .63*Bend(t-.106,315,710,.05,20) + .55*Bend(t-.19,515,1060,.04,22)
            + .31*Bend(t-.322,730,1340,.026,28));

        // Each pickup starts with the same stamped coin. The answer follows
        // the badge family, with the hindrances sliding down out of tune.
        void Coin(string name, Func<double,double> answer) => Add(name, .35, (t,_) =>
            Mallet(t,880,24) + answer(t-.054));
        Coin("pickup", t => Mallet(t,1175,12) + .48*Mallet(t-.06,1760,18));
        Coin("pickup-ability", t => Mallet(t,740,14) + .82*Mallet(t-.075,1109,12));
        Coin("pickup-equipment", t => Mallet(t,440,20) + Mallet(t-.047,659,19) + Mallet(t-.094,880,16));
        Coin("pickup-boost", t => Bend(t,440,1175,.066,10) + .54*Mallet(t-.111,1480,16));
        Coin("pickup-hindrance", t => Bend(t,660,180,.108,7) + .29*Bend(t,1320,340,.108,9));
        Add("recover", .18, (t,_) => Bend(t,190,410,.036,19) + .68*Bend(t-.063,330,590,.027,21));

        // The menu's D–A interval comes back in the start and finish signals.
        Add("menu-confirm", .15, (t,_) => Mallet(t,587,36) + .81*Mallet(t-.041,880,29));
        Add("menu-back", .15, (t,_) => Mallet(t,587,36) + .81*Mallet(t-.041,392,29));
        Add("round-ready", .46, (t,_) => Mallet(t,294,16) + Mallet(t-.171,440,14));
        Add("fight", .36, (t,noise) =>
            Bend(t,295,110,.027,14) + .23*noise.Air*Decay(t,62)
            + Mallet(t,587,12) + .61*Mallet(t-.028,880,11) + .54*Mallet(t-.057,1175,12));
        Add("hurry", .68, (t,_) => Alarm(t) + Alarm(t-.212) + Alarm(t-.424));
        Add("round-win", 1.04, (t,_) =>
            Mallet(t,587,15) + Mallet(t-.093,740,15) + Mallet(t-.186,880,11)
            + .86*Mallet(t-.36,740,17) + Mallet(t-.46,1175,6)
            + .63*Mallet(t-.46,587,6) + .55*Mallet(t-.50,880,8) + .4*Mallet(t-.63,1760,10));
        Add("round-draw", .74, (t,_) =>
            Mallet(t,587,14) + Mallet(t-.153,494,14) + Mallet(t-.315,440,8)
            + .44*Bend(t-.315,330,291,.1,7));
        return new System.Collections.ObjectModel.ReadOnlyDictionary<string,SynthClip>(clips);

        void Add(string name,double duration,Func<double,Noise,double> wave)
        {
            // Seed is explicitly stable; the platform's string hash must never affect rendered PCM.
            uint seed=2166136261; foreach(var character in name)seed=(seed^character)*16777619;
            var samples=new double[(int)(SampleRate*duration)];double fast=0,mid=0,low=0,sub=0,mean=0;
            for(var i=0;i<samples.Length;i++)
            {
                seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
                var white=seed/(double)uint.MaxValue*2-1;
                fast+=.44*(white-fast);
                mid+=.105*(fast-mid);
                low+=.038*(mid-low);
                sub+=.006*(low-sub);
                // Adjacent filter differences keep the hiss out of the softer layers.
                var noise=new Noise((fast-mid)*3.8,(mid-low)*10,(low-sub)*15);
                var t=i/(double)SampleRate;
                // Taper the complete clip as well as each individual note.
                var edge=Math.Min(1,t/.002)*Math.Min(1,(duration-t)/.018);
                samples[i]=wave(t,noise)*edge;mean+=samples[i];
            }
            mean/=samples.Length;
            double maximum=0;
            for(var i=0;i<samples.Length;i++)
            {
                // Taper the DC correction so the first/last sample stay at zero.
                var edge=Math.Min(1,i/(SampleRate*.002))*Math.Min(1,(samples.Length-1-i)/(SampleRate*.018));
                samples[i]-=mean*edge;maximum=Math.Max(maximum,Math.Abs(samples[i]));
            }
            var pcm=new byte[samples.Length*2];double square=0,peak=0;
            for(var i=0;i<samples.Length;i++)
            {
                var value=(short)Math.Round(samples[i]/Math.Max(maximum,1e-9)*.82*32767);
                pcm[i*2]=(byte)(value&255);pcm[i*2+1]=(byte)((value>>8)&255);
                var normalized=value/32768d;square+=normalized*normalized;peak=Math.Max(peak,Math.Abs(normalized));
            }
            // Explicit zeros prevent clicks when a player is recycled after the clip finishes.
            pcm[0]=pcm[1]=pcm[^1]=pcm[^2]=0;
            clips[name]=new SynthClip(SampleRate,pcm,duration,peak,Math.Sqrt(square/samples.Length));
        }
    }
    private readonly record struct Noise(double Air, double Breath, double Rumble);

    // Integrate the exponential pitch glide so the phase stays continuous.
    private static double Bend(double t,double from,double to,double glide,double decay)
    {
        if(t<=0)return 0;
        double cycles=to*t+(from-to)*glide*(1-Math.Exp(-t/glide));
        return Math.Sin(Math.Tau*cycles)*Math.Min(1,t/.002)*Decay(t,decay);
    }

    private static double Puff(double t,double center,double width)
    {
        double distance=(t-center)/width;
        return Math.Exp(-distance*distance);
    }

    private static double Mallet(double t,double pitch,double decay)
    {
        if(t<=0)return 0;
        double phase=Math.Tau*t*pitch;
        double body=Math.Sin(phase) + .29*Math.Sin(2.01*phase)*Decay(t,12);
        double strike=.23*Math.Sin(4.13*phase)*Decay(t,55);
        return (body+strike)*Math.Min(1,t/.002)*Decay(t,decay);
    }

    private static double Alarm(double t) =>
        Mallet(t,440,25) + Bend(t-.082,554,740,.035,19);

    private static double Decay(double t,double rate)=>Math.Exp(-t*rate);
}
