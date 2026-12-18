namespace Helper;

static partial class Tests
{
    static void ReliabilityChecks()
    {
        var clock = DateTimeOffset.UtcNow;
        var pair = new Evidence(1,2,clock,clock);
        Assert(pair.Number(123,123,"Money").Status==ReadStatus.Valid,"Short balance diagnostic");
        Assert(pair.Number(123,125,"Money").Status==ReadStatus.Changed,"Cash movement classified separately");
        Reject(()=>pair.Number(123,125,"Cash").Require(),"Changing cash cannot authorize spend");
        Reject(()=>pair.Number(100,101,"Price").Require(),"Price change blocked");
        Reject(()=>pair.Number(2,1,"Stock").Require(),"Stock change blocked");
        Assert(pair.Number(null,12,"Money").Status==ReadStatus.Unavailable,"Missing reading");
        Reject(()=>pair.Number(-1,-1,"Money").Require(),"Identical invalid observations rejected");
        Reject(()=>pair.Number(0,0,"Round",true).Require(),"Identical zero rounds rejected");
        Reject(()=>pair.Number(4,5,"Round",true).Require(),"Round transition blocked");
        Reject(()=>(pair with { FirstAt=clock.AddSeconds(-20) }).Number(3,3,"Money").Require(),"Stale frame blocks");
        Reject(()=>(pair with { Second=1 }).Number(3,3,"Money").Require(),"Duplicate capture identity blocked");
        var plan = Plan.Sample();
        var queue = new Planner(plan, Modes[1]);
        plan.Actions[0].Round = 5;
        var result = queue.Decide(500, 1, 0, a => {
            if (a == plan.Actions[0]) throw new Exception("Inspected blocked row");
            return new(Eligibility.Eligible, 425, "");
        });
        Assert(result.Step == plan.Actions[1], "Flexible skips gated head without reading its price");
        plan.Actions[0].Round = 0;
        Assert(queue.Decide(500,1,0,_=>new(Eligibility.Eligible,null,"")).Status == Eligibility.Uncertain,"Unknown price never treated as free");
        Assert(queue.Decide(500,1,0,_=>new(Eligibility.Eligible,1,"")).Step == plan.Actions[0],"Stable priority ties");
        Assert(queue.Decide(500,1,0,_=>new(Eligibility.Uninspected,null,"Inspect")).Status == Eligibility.Uninspected,"Uninspected is not eligible");
        Assert(queue.Decide(500,1,0,_=>new(Eligibility.Invalid,null,"Bad")).Status == Eligibility.Invalid,"Invalid candidate blocks input");
        queue.Done.UnionWith(plan.Actions.Select(a=>a.Id));
        Assert(queue.Decide(0,1,0,_=>throw new Exception()).Status == Eligibility.Complete,"Empty queue requires no inspection");
        var sold = Plan.Sample();
        sold.Actions[2].Kind=Kinds[2];
        Reject(()=>Planner.Validate(sold), "Reject upgrade after sale");
        Task.Run(async () => {
            var owner = new SessionOwner();
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            int count=0;
            owner.Replace(async ct=>{ await release.Task; if(!ct.IsCancellationRequested) count++; });
            for(int i=0;i<8;i++) owner.Replace(ct=>{ count++; return Task.CompletedTask; });
            Assert(count==0,"Replacement waits for canceled worker");
            release.SetResult();
            await owner.Completion;
            Assert(count==1,"Rapid replacements suppress stale work");
            owner.Cancel();
            var p = new PointerFake();
            var gate = new InputCoordinator();
            using var stop = new CancellationTokenSource();
            p.OnMove=stop.Cancel;
            try { await gate.Run(p,500,stop.Token,async l=>{await l.Move(new(100,100));l.Tap();}); }
            catch(OperationCanceledException) {}
            Assert(p.Moves==1 && p.Taps==0 && !gate.Busy,"Stop during movement releases gate before click");
        }).GetAwaiter().GetResult();
        new Shell(true).QueueChecks();
        new Shell(true).SimultaneousChecks();
    }
}
partial class Shell
{
    public void SimultaneousChecks()
    {
        ControlRun("Start");
        active[1]=true;
        cycle=4;
        Cycle(null,assist,default).GetAwaiter().GetResult();
        Tests.Assert(run.Done.Count==1 && usage.LastAbility<0,"Player purchase takes precedence over Assist on same simulation cycle");
        EndAll();
        Tests.Assert(!active.Any(x=>x) && !engaged && !review,"Emergency stop releases combined session");
        Navigate(1);
        Record("Record");
        EndAll();
        Tests.Assert(recStatus=="Stopped" && recorder==null,"Emergency stop also cancels recording");
    }
    public void QueueChecks()
    {
        rounds=Progression[1]; continueRounds=true;
        ControlRun("Start");
        for(int i=0;i<60 && !queueComplete;i++) Cycle(null,assist,default).GetAwaiter().GetResult();
        AssertQueue();
        void AssertQueue(){
            Tests.Assert(queueComplete && running && state!="Victory","Queue completion can leave round control running");
            Tests.Assert(ShouldStartRound("Between rounds") && !ShouldStartRound("Playing"),"Mock round control checks between-round state");
            rounds=Progression[0];
            Tests.Assert(!ShouldStartRound("Between rounds"),"Game auto-start sends no round input");
        }
        pendingInput=true;
        Pause("Result not verified");
        Tests.Assert(review && state=="Needs review" && !running,"Unverified action locks resume");
        ControlRun("Start");
        Tests.Assert(!running,"Start cannot bypass review");
        ControlRun("Stop");
        Tests.Assert(!review && run==null,"Explicit stop clears review");
    }
}
