namespace Bomber.Game.Simulation.Ai;

/// <summary>Decision policy only. Every level uses the same authority physics and visible observations.</summary>
internal sealed record BotDifficultyProfile(float ReactionSeconds,int TacticalDepth,float PreferredEnemyDistance,
    float BombCooldown,float ItemUtilityScale,int EscapeDepth,float TrapPenalty,
    float PressureWeight,float GoalCommitmentBonus,float EngagementSeconds,float LeadSeconds,
    float ThrowCooldown,int ThrowPumps,float ThrowCookSeconds,float ThrowAimError,float ThrowLead,float ThrowChance,
    int InterceptExits,bool FollowUpIntercept)
{
    // InterceptExits counts open neighbors before attempting an immediate drop.
    // A follow-up with one live bomb needs one more exit. Both require a timed escape.
    // Throws: ThrowCooldown seconds between lobbed attacks (0 disables them); ThrowPumps
    // charge levels before release; a burning carried fuse is held until it would end
    // ThrowCookSeconds after landing; ThrowAimError cells of fixed per-throw offset;
    // ThrowLead scales how far ahead a walking target is led; ThrowChance scales the
    // chance of taking a good opportunity, drawn once per look (a declined look waits 2 s).
    // LeadSeconds: how far ahead a rival's visible movement is extrapolated when
    // choosing where to stand; trailing a walking target never reaches blast range.
    public static readonly BotDifficultyProfile Easy = new(.24f,6,4f,1.2f,1.15f,8,0, .65f,.4f,6,.15f,
        ThrowCooldown:25,ThrowPumps:0,ThrowCookSeconds:9,ThrowAimError:1.1f,ThrowLead:0,ThrowChance:.25f,
        InterceptExits:1,FollowUpIntercept:false);
    public static readonly BotDifficultyProfile Medium = new(.12f,12,1f,.75f,1f,10,.8f, .8f,1.2f,4,.35f,
        ThrowCooldown:13,ThrowPumps:1,ThrowCookSeconds:.9f,ThrowAimError:.55f,ThrowLead:.6f,ThrowChance:.35f,
        InterceptExits:2,FollowUpIntercept:false);
    public static readonly BotDifficultyProfile Hard = new(.08f,24,.8f,.55f,.95f,14,1.8f, 1.2f,2f,2.5f,.5f,
        ThrowCooldown:8,ThrowPumps:1,ThrowCookSeconds:.5f,ThrowAimError:.25f,ThrowLead:1,ThrowChance:.45f,
        InterceptExits:3,FollowUpIntercept:true);
    public static BotDifficultyProfile For(string? difficulty) => difficulty switch
    {
        "easy" => Easy,
        "hard" => Hard,
        // Preserve existing saved games and lobby clients using the original wire name.
        "normal" or "medium" or null => Medium,
        _ => Medium
    };
}
