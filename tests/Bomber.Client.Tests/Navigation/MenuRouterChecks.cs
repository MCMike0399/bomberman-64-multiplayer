using Bomber.Client.Navigation;

/// <summary>Back, leave and quit routes that playtesters walk through the menus.</summary>
internal static class MenuRouterChecks
{
    internal static int Run()
    {
        int checks=0;
        void Check(bool condition,string name){if(!condition)throw new Exception(name+" — trail was not as expected");checks++;}
        static MenuRouter Trail(params string[] pages){var router=new MenuRouter();foreach(var page in pages)router.Open(page);return router;}

        // Root: Back used to do nothing on Mode Select, leaving Alt+F4 as the only exit.
        var root=new MenuRouter();
        var quit=root.Back();
        Check(quit.To==new MenuRoute("Quit",RouteLayer.Overlay)&&!quit.LeftSession,"Back at Mode Select opens the quit prompt");
        Check(root.Back().To.Screen=="Modes"&&root.Trail.Count==1,"Back from the quit prompt returns to Mode Select");
        root.ShowOverlay("Quit");root.ShowOverlay("Quit");
        Check(root.Trail.Count==2,"Reopening the quit prompt never stacks a second copy");

        // Leaving a local battle returns to the setup that launched it, not Mode Select.
        var local=Trail("Roster","Setup");
        local.BeginSession("Match");local.ShowOverlay("Pause");
        Check(local.Origin=="Setup"&&local.Session=="Match","A battle remembers the setup page that launched it");
        Check(local.LeaveSession().Screen=="Setup"&&!local.InSession,"Leave game returns to match setup in one step");
        Check(local.Back().To.Screen=="Roster"&&local.Back().To.Screen=="Modes","The menu trail below the battle survives the match");

        // Pause and settings are overlays on the session; Back peels them one at a time.
        var paused=Trail("Roster","Setup");
        paused.BeginSession("Match");paused.ShowOverlay("Pause");paused.ShowOverlay("Settings");
        Check(paused.Back().To==new MenuRoute("Pause",RouteLayer.Overlay),"Settings returns to the pause menu that opened it");
        var resume=paused.Back();
        Check(resume.To==new MenuRoute("Match",RouteLayer.Session)&&!resume.LeftSession,"Back from pause resumes the same match");
        var leave=paused.Back();
        Check(leave.LeftSession&&leave.To.Screen=="Setup","Back from a running match leaves to its origin");

        // Quitting from inside a match: the prompt sits above pause and returns to it.
        var quitting=Trail("Practice");
        quitting.BeginSession("Match");quitting.ShowOverlay("Pause");quitting.ShowOverlay("Quit");
        Check(quitting.Back().To.Screen=="Pause"&&quitting.InSession,"Keep playing returns to the pause menu without ending the match");

        // Lessons are always left to the lesson browser, even when started directly.
        var lesson=new MenuRouter();
        lesson.BeginSession("Match",origin:"Tutorial");
        Check(lesson.Origin=="Tutorial"&&lesson.LeaveSession().Screen=="Tutorial","A lesson started anywhere leaves to the lesson browser");
        lesson.BeginSession("Match",origin:"Tutorial");lesson.BeginSession("Match",origin:"Tutorial");
        Check(lesson.Trail.Count(f=>f.Screen=="Tutorial")==1&&lesson.Trail.Count(f=>f.Layer==RouteLayer.Session)==1,"Retry and Next replace the lesson instead of stacking sessions");

        // Online: lobby, match, results and the rematch picker are one session left to Online.
        var online=Trail("Online");
        online.BeginSession("Lobby",origin:"Online");online.EnterSession("Match");online.ShowOverlay("Pause");
        online.RetargetSession("Lobby");
        Check(online.Back().To==new MenuRoute("Lobby",RouteLayer.Session),"A round that ends under pause reveals the lobby when pause closes");
        online.EnterSession("Results");online.EnterSession("RematchSetup");online.ShowOverlay("Advanced");
        Check(online.Back().To.Screen=="RematchSetup","Advanced rules return to the rematch picker");
        var leaveRoom=online.Back();
        Check(leaveRoom.LeftSession&&leaveRoom.To.Screen=="Online"&&online.Back().To.Screen=="Modes","Leaving a room returns to Online, then Mode Select");
        online.Open("Online");online.BeginSession("Lobby",origin:"Online");online.ShowOverlay("Settings");online.EnterSession("Match");
        Check(online.Top==new MenuRoute("Match",RouteLayer.Session),"A match that starts closes overlays above the lobby");

        // Continue and Save round trips do not build Back loops.
        var roster=Trail("Roster","Setup","Roster","Setup");
        Check(roster.Trail.Select(f=>f.Screen).SequenceEqual(new[]{"Modes","Roster","Setup"}),"Change players then Continue truncates to the existing setup");
        var save=Trail("Online","HostSetup");save.Open("Online",replace:true);
        Check(save.Trail.Count==2&&save.Back().To.Screen=="Modes","Save from room settings returns to Online without a loop");
        var direct=Trail("HostSetup");direct.Open("Online",replace:true);
        Check(direct.Trail.Select(f=>f.Screen).SequenceEqual(new[]{"Modes","Online"}),"Save replaces a room editor opened directly from Mode Select");
        Check(Trail("Roster","Setup").Open("Modes")==new MenuRoute("Modes",RouteLayer.Page),"Mode Select resets the trail to the root");

        // Opening a page ends any session and its overlays.
        var ended=Trail("Roster","Setup");ended.BeginSession("Results");ended.ShowOverlay("Settings");
        Check(ended.Open("Modes").Screen=="Modes"&&ended.Trail.Count==1,"Mode Select from results ends the session in one step");
        var stale=new MenuRouter();stale.EnterSession("Lobby");
        Check(stale.Session=="Lobby"&&stale.Origin=="Modes","Entering a session screen without a session starts one on the current page");
        Check(new MenuRouter().Dismiss("Pause").Screen=="Modes","Dismissing an overlay that is not open is harmless");
        Check(local.ToString()=="Modes","Trail text is readable in QA receipts");
        var described=Trail("Roster");described.BeginSession("Match");described.ShowOverlay("Pause");
        Check(described.ToString()=="Modes > Roster > [Match] > (Pause)","Trail text marks sessions and overlays");
        bool rejected=false;
        try{_=new MenuRouter("Modes","Modes");}catch(ArgumentException){rejected=true;}
        Check(rejected,"Router rejects a quit prompt named like the root");
        return checks;
    }
}
