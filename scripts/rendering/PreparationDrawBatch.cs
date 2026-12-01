namespace BlastCircuit.Rendering;

/// <summary>Sequential preparation fences. One forced draw skips further
/// callback deadlines in this owner's batch.</summary>
public sealed class PreparationDrawBatch:IDisposable
{
    // Overlay1 + two effect poses with3 draws each; every miniature has one
    // loading draw and3 content draws. The probe independently pins this contract.
    public const int FixedPreparationDraws=7,DrawsPerMiniature=4;
    public static int ExpectedDraws(int miniatures)=>miniatures>=0
        ?checked(FixedPreparationDraws+DrawsPerMiniature*miniatures):throw new ArgumentOutOfRangeException(nameof(miniatures));
    private bool _disposed;
    public bool ForceRendering {get;private set;}
    public int NormalWaits {get;private set;}
    public int ForcedDraws {get;private set;}
    public bool Completed=>_disposed;

    public async Task CompleteAsync(Task normalDraw,Func<Task> deadline,Func<Task> forceRender,CancellationToken stopping,
        Func<Task>? beforeForce=null)
    {
        ObjectDisposedException.ThrowIf(_disposed,this);
        stopping.ThrowIfCancellationRequested();
        if(!ForceRendering)
        {
            NormalWaits++;
            await Task.WhenAny(normalDraw,deadline());
        }
        stopping.ThrowIfCancellationRequested();
        if(!normalDraw.IsCompleted&&beforeForce is not null)await beforeForce();
        stopping.ThrowIfCancellationRequested();
        // A slow renderer can still complete the draw before the engine thread
        // reaches the fallback. Only force a draw while the fence is missing.
        if(normalDraw.IsCompleted)
        {
            await normalDraw;
            return;
        }
        ForceRendering=true;
        await forceRender();
        ForcedDraws++;
        stopping.ThrowIfCancellationRequested();
    }

    public void Dispose(){ForceRendering=false;_disposed=true;}
}
