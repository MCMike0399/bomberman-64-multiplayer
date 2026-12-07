using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;

internal static class UpAndDownNetworkChecks
{
    public static async Task Run(Uri origin)
    {
        await RunMode(origin,"server");
        await RunMode(origin,"peer");
    }
    private static async Task RunMode(Uri origin,string hosting)
    {
        var settings=new SessionSettings(Stage:BlastStages.UpAndDown,Bots:0,SuddenDeath:false)
            {Hosting=hosting,Advanced=new AdvancedRules {BlockPercent=0}};
        await using var host=await NetworkSession.ConnectAsync(origin,"Up & Down host",settings);
        await using var peer=await NetworkSession.ConnectAsync(origin,"Up & Down observer",settings,NetworkMode.JoinCode,host.JoinCode);
        await PartyNetworkChecks.Start(host);
        JsonElement? stage=null,state=null;
        async Task Pump(Func<bool> ready)
        {
            var clock=Stopwatch.StartNew();
            while(clock.Elapsed.TotalSeconds<20)
            {
                host.Advance(.015);host.DrainMessages();peer.Advance(.015);
                foreach(var message in peer.DrainMessages())
                {
                    string? kind=message.GetProperty("t").GetString();
                    if(kind=="stage")stage=message.GetProperty("d").Clone();
                    if(kind=="state")state=message.GetProperty("d").Clone();
                }
                if(ready())return;
                if(peer.IsEnded)throw new Exception(peer.Status);
                await Task.Delay(15);
            }
            throw new TimeoutException("Up & Down network state did not arrive.");
        }
        await Pump(()=>host.Party?.Hosting==(hosting=="server"?"cluster":"peer")&&stage is not null&&state is {} s&&s.GetProperty("phase").GetInt32()==1);
        var data=stage!.Value;int width=data.GetProperty("width").GetInt32();
        var cells = data.GetProperty("cells");
        Check(cells[21*width+18].GetProperty("below").GetProperty("t").GetInt32()==2,"live network stage carries the middle-pier underpass");
        Check(cells[22*width+18].GetProperty("t").GetInt32()==4 &&
            cells[22*width+18].GetProperty("below").GetProperty("t").GetInt32()==2,
            "live network stage carries both floors of the widened front rail");
        Check(data.GetProperty("cells")[12*width+3].GetProperty("t").GetInt32()==2&&
            data.GetProperty("cells")[12*width+20].GetProperty("t").GetInt32()==2,"live network stage carries both side-drop landing edges");
        foreach (int x in new[] { 12, 13 })
        {
            var link = cells[16*width+x];
            Check(link.GetProperty("t").GetInt32()==4 &&
                link.GetProperty("below").GetProperty("k").GetInt32()==(int)CellKind.Floor &&
                link.GetProperty("below").GetProperty("t").GetInt32()==0,
                "live network stage carries both lanes of the aligned south link above the low deck");
        }
        Check(cells[14*width+14].GetProperty("t").GetInt32()<4,
            "live network stage leaves no shoulder east of the crown join");
        for (int z = 6; z < 11; z++)
            Check(cells[z*width+10].GetProperty("t").GetInt32()==4 && cells[z*width+11].GetProperty("t").GetInt32()==4 &&
                cells[z*width+12].GetProperty("t").GetInt32()<4,
                "live network stage aligns the extended rear link with the west side of the crown");
        Check(cells[11*width+12].GetProperty("below").GetProperty("k").GetInt32()==(int)CellKind.Floor &&
            cells[11*width+12].GetProperty("below").GetProperty("t").GetInt32()==0,
            "live network stage carries the low stair landing underneath the crown");
        JsonElement Player()=>state!.Value.GetProperty("players").EnumerateArray().Single(p=>p.GetProperty("id").GetString()==host.PlayerId);
        async Task Go(float x,float z,float y)
        {
            await Pump(()=>{
                var p=Player();float dx=x-p.GetProperty("x").GetSingle(),dz=z-p.GetProperty("z").GetSingle();
                host.SendInput(0,new PlayerInput(Math.Clamp(dx*3,-1,1),Math.Clamp(dz*3,-1,1)));
                return Math.Abs(dx)<.13f&&Math.Abs(dz)<.13f;
            });
            host.SendInput(0,default);
            Check(Math.Abs(Player().GetProperty("y").GetSingle()-y)<.04f,$"live peer observes route {x},{z} at height {y}");
        }
        float rearRail=MathF.Floor(Player().GetProperty("z").GetSingle())+.5f;
        await Go(2.5f,rearRail-1,4);
        await Go(5.5f,rearRail-1,4);
        await Go(5.5f,rearRail,4);
        host.SendInput(0,new PlayerInput(0,1));
        await Pump(()=>Player().GetProperty("falling").GetBoolean());
        await Pump(()=>!Player().GetProperty("airborne").GetBoolean());
        host.SendInput(0,default);
        Check(Player().GetProperty("alive").GetBoolean()&&Math.Abs(Player().GetProperty("y").GetSingle()-2)<.04f,
            "live peer observes an ordinary inward rear-rail drop land on the middle pier");
        await Go(5.5f,13.5f,2);
        await Go(11.5f,13.5f,4);await Go(18.5f,13.5f,2);
        await Go(18.5f,22.5f,2);await Go(18.5f,21.5f,2);
        host.SendInput(0,new PlayerInput(0,0,A:true));
        await Pump(()=>state!.Value.GetProperty("bombs").GetArrayLength()>0);
        host.SendInput(0,default);
        Check(state!.Value.GetProperty("bombs")[0].GetProperty("y").GetSingle()==2,"network placement under the ring stays on the pier");
        Console.WriteLine($"PASS {hosting} Up & Down layered stage transport, real route traversal and below-ring bomb placement");
    }
    private static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
}
