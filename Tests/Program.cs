using JustHelpMeMilira;

int checks = 0;
var young = new Unit("young", 350, true);
var veteran = new Unit("veteran", 500, true);
var pawn = new Unit("pawn", 144, false);
var knight = new Unit("knight", 216, false);
var rook = new Unit("rook", 408, false);
Unit[] all = [young, veteran, pawn, knight, rook];

List<Unit> Plan(float budget, int cap, int seed = 0, bool cheapest = false)
{
    var random = new Random(seed);
    return BudgetPlanner.Plan<Unit>(budget, cap, Pick, unit => unit.Cost);
    bool Pick(float remaining, List<Unit> chosen, bool human, out Unit unit)
    {
        Unit[] valid = all.Where(unit => unit.Human == human && unit.Cost <= remaining).ToArray();
        if (valid.Length == 0) { unit = null!; return false; }
        unit = cheapest ? valid.MinBy(unit => unit.Cost)! : valid[random.Next(valid.Length)];
        return true;
    }
}
void Check(bool condition, string name)
{
    checks++;
    if (!condition) throw new Exception("FAIL: " + name);
}

Check(Plan(0, 5).Count == 0, "zero budget");
Check(Plan(349, 5).All(unit => !unit.Human), "below cheapest human");
Check(Plan(350, 5).Count(unit => unit.Human) == 1, "exact human cost");
Check(Plan(1000, 0).All(unit => !unit.Human), "zero cap: mechs only");
Check(Plan(1000, 5, cheapest: true).Count(unit => unit.Human) == 2, "1000 budget bypasses vanilla single-unit curve");
Check(Plan(1500, 5, cheapest: true).Count(unit => unit.Human) == 4, "default max initial budget can afford four young warriors");
Check(Plan(3000, 5, cheapest: true).Count(unit => unit.Human) == 5, "human count capped at five");
Check(Plan(1500, 1, cheapest: true).Any(unit => !unit.Human), "remaining budget used for mechs");

foreach (int cap in Enumerable.Range(0, 6))
for (int budget = 0; budget <= 9000; budget += 17)
for (int seed = 0; seed < 8; seed++)
{
    List<Unit> plan = Plan(budget, cap, seed);
    float spent = plan.Sum(unit => unit.Cost);
    float remaining = budget - spent;
    Check(spent <= budget, "never overspend");
    Check(plan.Count(unit => unit.Human) <= cap, "respect count limit");
    int firstMech = plan.FindIndex(unit => !unit.Human);
    Check(firstMech < 0 || plan.Skip(firstMech).All(unit => !unit.Human), "humans first");
    Check(!all.Any(unit => !unit.Human && unit.Cost <= remaining), "spend affordable mechanical remainder");
    Check(plan.Count(unit => unit.Human) == cap || remaining < 350, "fill affordable human slots first");
}

bool rejectsFreeUnit = false;
try { BudgetPlanner.Plan<Unit>(1000, 1, FreePick, unit => unit.Cost); }
catch (InvalidOperationException) { rejectsFreeUnit = true; }
Check(rejectsFreeUnit, "zero-cost guard prevents infinite loop");
Console.WriteLine($"PASS: {checks} allocation checks.");

bool FreePick(float remaining, List<Unit> chosen, bool human, out Unit unit)
{ unit = new Unit("invalid", 0, human); return true; }
record Unit(string Name, float Cost, bool Human);
