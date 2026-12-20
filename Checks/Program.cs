using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

if (args.Length != 1) throw new ArgumentException("Pass the authorized RimWorld game directory.");
string project = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
string references = Path.Combine(project, "References");
string game = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    foreach (string root in new[] { references, game })
    {
        string path = Path.Combine(root, name.Name + ".dll");
        if (File.Exists(path)) return context.LoadFromAssemblyPath(path);
    }
    return null;
};

var gameAssembly = Assembly.LoadFrom(Path.Combine(references, "Assembly-CSharp.dll"));
var modAssembly = Assembly.LoadFrom(Path.Combine(project, "Assemblies", "JustHelpMeMilira.dll"));
var harmonyAssembly = Assembly.LoadFrom(Path.Combine(references, "0Harmony.dll"));
const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
int checks = 0;
void Check(bool condition, string description)
{
    checks++;
    if (!condition) throw new Exception("FAIL: " + description);
}
Type GameType(string name) => gameAssembly.GetType(name, throwOnError: true)!;
Type ModType(string name) => modAssembly.GetType("JustHelpMeMilira." + name, throwOnError: true)!;
object Empty(Type type) => RuntimeHelpers.GetUninitializedObject(type);

Check(GameType("RimWorld.FactionDialogMaker").GetMethod("CallForAid", Static) != null, "comms scope target exists");
Check(GameType("RimWorld.IncidentWorker_RaidFriendly").GetMethod("ResolveRaidPoints", Instance | BindingFlags.DeclaredOnly) != null, "point scaling target exists");
var chooser = GameType("RimWorld.PawnGroupMakerUtility").GetMethod("ChoosePawnGenOptionsByPoints", Static)!;
Check(chooser.GetParameters().Select(parameter => parameter.Name).SequenceEqual(new[] { "pointsTotal", "options", "groupParms" }), "selection patch parameter names match");

// No map, save, user configuration, or game world is opened by these tests.
Type factionType = GameType("RimWorld.Faction");
object MakeFaction(string name)
{
    object faction = Empty(factionType);
    object def = Empty(GameType("RimWorld.FactionDef"));
    def.GetType().GetField("defName", Instance)!.SetValue(def, name);
    factionType.GetField("def", Instance)!.SetValue(faction, def);
    return faction;
}
object milira = MakeFaction("Milira_Faction");
object other = MakeFaction("OtherFaction");
var contextField = ModType("AidContext").GetField("Current", Static)!;
var scopePrefix = ModType("CallForAidPatch").GetMethod("Prefix", Static)!;
var scopeFinalizer = ModType("CallForAidPatch").GetMethod("Finalizer", Static)!;
var pointsPostfix = ModType("AidPointsPatch").GetMethod("Postfix", Static)!;
var settings = ModType("MiliraAidMod").GetField("Settings", Static)!.GetValue(null)!;
Type settingsType = settings.GetType();
object Parms(object faction, float points)
{
    object parms = Empty(GameType("RimWorld.IncidentParms"));
    parms.GetType().GetField("faction", Instance)!.SetValue(parms, faction);
    parms.GetType().GetField("points", Instance)!.SetValue(parms, points);
    return parms;
}
float Points(object parms) => (float)parms.GetType().GetField("points", Instance)!.GetValue(parms)!;

object outside = Parms(milira, 1000);
pointsPostfix.Invoke(null, [outside]);
Check(Points(outside) == 1000, "random friendly incidents unchanged outside comms scope");

object?[] scopeArgs = [milira, null];
scopePrefix.Invoke(null, scopeArgs);
Check(contextField.GetValue(null) != null, "Milira comms enables context");
object activeScope = contextField.GetValue(null)!;
object request = Parms(milira, 1000);
pointsPostfix.Invoke(null, [request]);
Check(Points(request) == 1500, "default multiplier is 1.5");
pointsPostfix.Invoke(null, [request]);
Check(Points(request) == 1500, "budget multiplied once per request");
object foreignRequest = Parms(other, 1000);
pointsPostfix.Invoke(null, [foreignRequest]);
Check(Points(foreignRequest) == 1000, "other factions never scaled");

object?[] nestedArgs = [other, null];
scopePrefix.Invoke(null, nestedArgs);
Check(contextField.GetValue(null) == null, "nested foreign request suspends Milira context");
scopeFinalizer.Invoke(null, [null, nestedArgs[1]]);
Check(ReferenceEquals(contextField.GetValue(null), activeScope), "nested request restores prior context");
var error = new InvalidOperationException("synthetic failure");
Check(ReferenceEquals(scopeFinalizer.Invoke(null, [error, scopeArgs[1]]), error), "finalizer preserves exceptions");
Check(contextField.GetValue(null) == null, "exception cleanup leaves no context leak");

settingsType.GetField("AidMultiplier")!.SetValue(settings, float.NaN);
settingsType.GetField("MaxMilira")!.SetValue(settings, 999);
settingsType.GetMethod("Normalize")!.Invoke(settings, null);
Check((float)settingsType.GetField("AidMultiplier")!.GetValue(settings)! == 1.5f, "NaN multiplier repaired");
Check((int)settingsType.GetField("MaxMilira")!.GetValue(settings)! == 5, "human limit clamped");
settingsType.GetField("AidMultiplier")!.SetValue(settings, 9f);
settingsType.GetField("MaxMilira")!.SetValue(settings, -1);
settingsType.GetMethod("Normalize")!.Invoke(settings, null);
Check((float)settingsType.GetField("AidMultiplier")!.GetValue(settings)! == 3f, "multiplier capped at three");
Check((int)settingsType.GetField("MaxMilira")!.GetValue(settings)! == 0, "human limit floored at zero");

// Exercise real Harmony binding against the installed game assembly, without starting the game.
Type harmonyType = harmonyAssembly.GetType("HarmonyLib.Harmony", true)!;
object harmony = Activator.CreateInstance(harmonyType, "echo121.justhelpme.milira.checks")!;
harmonyType.GetMethod("PatchAll", [typeof(Assembly)])!.Invoke(harmony, [modAssembly]);
var patched = ((IEnumerable)harmonyType.GetMethod("GetPatchedMethods")!.Invoke(harmony, null)!).Cast<MethodBase>().ToList();
Check(patched.Count == 3, "all three Harmony targets bind");
Check(patched.Any(method => method.Name == "CallForAid"), "comms method patched");
Check(patched.Any(method => method.Name == "ResolveRaidPoints"), "points method patched");
Check(patched.Any(method => method.Name == "ChoosePawnGenOptionsByPoints"), "selection method patched");
Console.WriteLine($"PASS: {checks} game API, context, settings and Harmony binding checks.");
