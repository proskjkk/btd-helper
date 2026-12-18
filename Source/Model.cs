global using static Helper.Ui;
using System.Text.Json.Serialization;
namespace Helper;

class Options
{
    public string Theme = "Graphite", Accent = "Muted gold", Density = "Compact", Size = "Compact", Position = "Top right", OverlayTheme = "Graphite";
    public bool Show, Locked, Through, Follow = true;
    public int Opacity = 92, Speed = 900, Interval = 300, Reserve;
    public double Left = -1, Top = -1;
    public string Input = Methods[0], Mode = Modes[0], Rounds = Progression[0], Stop = "F8", Recovery = "F9", Record = "F7";

}
class Plan
{
    public int Version = 1;
    public string Name = "Meadow — Hard (Demo)", Map = "Monkey Meadow", Mode = "Sequential", Image = "";
    public List<Step> Actions = new();
    public static Plan Sample() => new()
    {
        Actions = [
        new(){Target="Dart A",Item="Dart",X=.35,Y=.2,Price=215,Money=215},
        new(){Target="Ninja A",Item="Ninja",X=.45,Y=.53,Price=425,Money=425},
        new(){Target="Ninja A",Kind=Kinds[1],Item="Top",Price=510,Money=510},
        new(){Target="Alchemist A",Item="Alchemist",X=.77,Y=.74,Price=550,Money=550},
        new(){Target="Ninja A",Kind=Kinds[1],Item="Top",Price=935,Money=935}]
    };
}
class Step
{
    public string Id = Guid.NewGuid().ToString("N"), Kind = Kinds[0], Target = "Dart A", Item = "Dart", After = "", Method = Methods[0];
    public int Money, Round, Price, Priority, Group = 1;
    public double X = .5, Y = .5;
    public bool Review;
    public string Note = "";
    [JsonIgnore] public bool Place => Kind == Kinds[0] || Kind == Kinds[5];
    [JsonIgnore] public bool Buy => Place || Kind == Kinds[1];
    [JsonIgnore] public string Label => Kinds.Contains(Kind) ? Short[Array.IndexOf(Kinds, Kind)] : Kind;
    [JsonIgnore] public string Condition => string.Join(" · ", new[] { Review ? "Review" : null, Money > 0 ? "Money ≥ " + Money : null, Round > 0 ? "Round ≥ " + Round : null, After != "" ? "Linked" : null }.Where(x => x != null)) is { Length: > 0 } s ? s : Buy ? "When affordable" : "When ready";
}
static partial class Ui
{
    public static string[] Kinds = ["Place monkey", "Upgrade monkey", "Sell monkey", "Change targeting", "Activate ability", "Place hero", "Change game speed"],
        Short = ["Place", "Upgrade", "Sell", "Targeting", "Ability", "Place hero", "Speed"],
        Modes = ["Sequential", "Flexible", "Mixed"], Methods = ["Prefer keyboard shortcuts", "Mouse only", "Custom per action"],
        Progression = ["Game auto-start", "Helper starts rounds"], Maps = ["Monkey Meadow", "Tree Stump", "Town Center", "Resort", "Logs", "Cubism", "End of the Road", "In the Loop", "Scrapyard", "Dark Castle"],
        Themes = ["Graphite", "Light", "System"], Tabs = ["Editor", "Recorder", "Player", "Assist", "Settings"],
        Icons = ["\uE70F", "\uEA3A", "\uE768", "\uE80A", "\uE713"];
    public static JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true, MaxDepth = 24, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    public static T Copy<T>(T obj) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(obj, Json), Json);
}


