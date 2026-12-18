namespace Helper;

enum ReadStatus { Valid, Changed, Uncertain, Unavailable }
record Observation<T>(Evidence Frames, ReadStatus Status, T Value, string Reason)
{
    public T Require()
    {
        Files.Check(Status==ReadStatus.Valid,Reason);
        Frames.CheckFresh();
        return Value;
    }
}
record Evidence(long First,long Second,DateTimeOffset FirstAt,DateTimeOffset SecondAt)
{
    static long sequence;
    public static long Next() => Interlocked.Increment(ref sequence);
    public void CheckFresh()
    {
        var now=DateTimeOffset.UtcNow;
        Files.Check(First<Second && FirstAt<=SecondAt && SecondAt<=now && now-FirstAt<TimeSpan.FromSeconds(3),
            "Screen check expired. Capture again.");
    }
    public Observation<int?> Number(int? a,int? b,string field,bool positive=false)
    {
        if(a==null || b==null) return new(this,ReadStatus.Unavailable,null,field+" is not visible.");
        if(a<0 || b<0 || positive && (a==0||b==0)) return new(this,ReadStatus.Uncertain,null,field+" is invalid.");
        if(a!=b) return new(this,ReadStatus.Changed,null,field+" changed. Wait for a steady value.");
        return new(this,ReadStatus.Valid,b,field+" agrees.");
    }
    public Observation<int?> Observe(Func<int> first,Func<int> second,string name,bool positive=false)
    {
        try { return Number(first(),second(),name,positive); }
        catch(Exception e) when(e is InvalidDataException or OverflowException)
        { return new(this,ReadStatus.Uncertain,null,name+" needs review. "+e.Message); }
        catch(InvalidOperationException) { return new(this,ReadStatus.Unavailable,null,name+" needs setup."); }
    }
    public Observation<string> Compare(string a,string b,string field) =>
        a==b ? new(this,ReadStatus.Valid,b,field+" agrees.") : new(this,ReadStatus.Changed,null,field+" changed between captures.");
    public static Evidence For(Frame a,Frame b) => new(a.Identity,b.Identity,a.At,b.At);
}

