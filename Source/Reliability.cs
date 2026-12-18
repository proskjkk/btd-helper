namespace Helper;

// Called from the dispatcher. Each replacement joins the entire previous chain.
sealed class SessionOwner
{
    CancellationTokenSource current;
    public Task Completion {get; private set;} = Task.CompletedTask;
    public CancellationTokenSource Source => current;
    public void Cancel()
    {
        var old = current;
        current = null;
        old?.Cancel();
    }
    public void Replace(Func<CancellationToken, Task> run)
    {
        Cancel();
        var next = current = new CancellationTokenSource();
        Completion = Follow(Completion, next, run);
    }
    async Task Follow(Task previous, CancellationTokenSource source, Func<CancellationToken, Task> run)
    {
        try {
            await previous;
            if (!source.IsCancellationRequested) await run(source.Token);
        }
        catch(OperationCanceledException) when(source.IsCancellationRequested) {}
        finally {
            if (current == source) current = null;
            source.Dispose();
        }
    }
}

enum Eligibility { Eligible, Waiting, Uninspected, Uncertain, Invalid, Complete }
record Inspection(Eligibility Status, int? Price, string Reason);
record Decision(Eligibility Status, Step Step, string Reason);
sealed class GameEnded(string result) : InvalidOperationException(result);

