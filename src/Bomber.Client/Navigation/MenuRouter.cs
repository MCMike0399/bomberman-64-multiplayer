namespace Bomber.Client.Navigation;

/// <summary>Where a frame sits in the trail. Layers only ever stack in this order.</summary>
public enum RouteLayer {Page,Session,Overlay}

/// <summary>One frame of the trail: a screen name and the layer that owns it.</summary>
public sealed record MenuRoute(string Screen,RouteLayer Layer);

/// <summary>The result of one Back press: the frame that closed, the frame now shown, and whether a session ended.</summary>
public sealed record MenuStep(MenuRoute From,MenuRoute To,bool LeftSession);

/// <summary>
/// A layered navigation stack: <c>Page+ Session? Overlay*</c>.
/// Pages are the menu trail from the root, a session (lobby, match, results) sits on the
/// page that launched it, and overlays (pause, settings, quit prompt) sit on whatever is
/// below. Back pops exactly one frame, leaving a session returns to its origin page in one
/// step, and Back at the root asks to quit instead of doing nothing. Opening a page already
/// in the trail truncates to it, so Continue/Save round trips never build a Back loop.
/// </summary>
public sealed class MenuRouter
{
    private readonly List<MenuRoute> _frames=[];

    public MenuRouter(string root="Modes",string quitPrompt="Quit")
    {
        if(string.IsNullOrWhiteSpace(root)||string.IsNullOrWhiteSpace(quitPrompt)||root==quitPrompt)
            throw new ArgumentException("The root page and quit prompt need distinct names.");
        Root=root;QuitPrompt=quitPrompt;_frames.Add(new(root,RouteLayer.Page));
    }

    public string Root {get;}
    public string QuitPrompt {get;}
    public MenuRoute Top=>_frames[^1];
    /// <summary>The menu page currently under any session or overlays.</summary>
    public string Page=>_frames[PageCount-1].Screen;
    public bool InSession=>SessionIndex>=0;
    /// <summary>The page a live session returns to when it is left.</summary>
    public string? Origin=>InSession?Page:null;
    public string? Session=>InSession?_frames[SessionIndex].Screen:null;
    public IReadOnlyList<MenuRoute> Trail=>_frames;
    public bool HasOverlay(string screen)=>_frames.Any(f=>f.Layer==RouteLayer.Overlay&&f.Screen==screen);

    private int PageCount=>_frames.FindLastIndex(f=>f.Layer==RouteLayer.Page)+1;
    private int SessionIndex=>_frames.FindIndex(f=>f.Layer==RouteLayer.Session);
    private void Truncate(int count){if(count<_frames.Count)_frames.RemoveRange(count,_frames.Count-count);}

    /// <summary>
    /// Shows a menu page. Any session and overlays close first. A page already in the trail
    /// becomes the top again; <paramref name="replace"/> swaps the current page instead of
    /// stacking on it, for Save actions that finish an editor.
    /// </summary>
    public MenuRoute Open(string page,bool replace=false)
    {
        Truncate(PageCount);
        int existing=_frames.FindIndex(f=>f.Screen==page);
        if(existing>=0){Truncate(existing+1);return Top;}
        if(replace&&_frames.Count>1)_frames.RemoveAt(_frames.Count-1);
        _frames.Add(new(page,RouteLayer.Page));return Top;
    }

    /// <summary>
    /// Starts a session on the current page, replacing any running session and its overlays.
    /// An explicit <paramref name="origin"/> (Tutorial for lessons, Online for rooms) is opened
    /// first so leaving returns somewhere meaningful even when play was started directly.
    /// </summary>
    public MenuRoute BeginSession(string screen,string? origin=null)
    {
        Truncate(PageCount);
        if(origin is not null&&Page!=origin)Open(origin);
        _frames.Add(new(screen,RouteLayer.Session));return Top;
    }

    /// <summary>Shows a different session screen (lobby, match, results) and closes overlays above it.</summary>
    public MenuRoute EnterSession(string screen)
    {
        if(!InSession)return BeginSession(screen);
        int index=SessionIndex;Truncate(index+1);_frames[index]=new(screen,RouteLayer.Session);return Top;
    }

    /// <summary>Changes the session screen underneath open overlays, so closing them reveals it.</summary>
    public void RetargetSession(string screen)
    {
        int index=SessionIndex;
        if(index>=0)_frames[index]=new(screen,RouteLayer.Session);
    }

    /// <summary>Opens an overlay. Reopening one already open closes everything above it instead of stacking a copy.</summary>
    public MenuRoute ShowOverlay(string screen)
    {
        int existing=_frames.FindIndex(f=>f.Layer==RouteLayer.Overlay&&f.Screen==screen);
        if(existing>=0)Truncate(existing+1);
        else _frames.Add(new(screen,RouteLayer.Overlay));
        return Top;
    }

    /// <summary>Closes an overlay and anything opened from it; returns the frame now shown.</summary>
    public MenuRoute Dismiss(string screen)
    {
        int existing=_frames.FindIndex(f=>f.Layer==RouteLayer.Overlay&&f.Screen==screen);
        if(existing>=0)Truncate(existing);
        return Top;
    }

    /// <summary>Ends the session and its overlays, returning the page it was started from.</summary>
    public MenuRoute LeaveSession(){Truncate(PageCount);return Top;}

    /// <summary>One Back press. At the root page this opens the quit prompt rather than doing nothing.</summary>
    public MenuStep Back()
    {
        var from=Top;
        if(_frames.Count==1){_frames.Add(new(QuitPrompt,RouteLayer.Overlay));return new(from,Top,false);}
        _frames.RemoveAt(_frames.Count-1);
        return new(from,Top,from.Layer==RouteLayer.Session);
    }

    public override string ToString()=>string.Join(" > ",_frames.Select(f=>f.Layer switch
    {RouteLayer.Session=>$"[{f.Screen}]",RouteLayer.Overlay=>$"({f.Screen})",_=>f.Screen}));
}
