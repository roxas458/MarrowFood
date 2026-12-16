using MarrowFood.Core;

static void Assert(bool value, string name)
{
    if (!value) throw new Exception(name);
    Console.WriteLine("PASS: " + name);
}
static bool Eq(double x, double y) => Math.Abs(x-y) < 1e-8;

var bottle = new Vessel(500, .03, Liquid.Water, 500);
var glass = new Vessel(200, .15, Liquid.Milk, 100);
double before = bottle.VolumeMl + glass.VolumeMl;
double massBefore = bottle.MassKg + glass.MassKg;
Assert(Eq(bottle.PourInto(glass, 50), 0), "transfer without overflow");
Assert(Eq(bottle.VolumeMl + glass.VolumeMl, before), "volume conservation");
Assert(Eq(bottle.MassKg + glass.MassKg, massBefore), "mass conservation");
Assert(Eq(glass.Contents.R, (100*Liquid.Milk.R+50*Liquid.Water.R)/150), "color mixing");
Assert(Eq(bottle.PourInto(glass, 100), 50) && Eq(glass.Fill, 1), "overflow and capacity");
Assert(Eq(bottle.PourInto(null, 1000), 350) && Eq(bottle.Fill, 0), "spill and empty clamp");
Assert(Eq(bottle.MassKg, .03), "empty mass");
Assert(Eq(glass.PourInto(glass, 10), 0) && Eq(glass.VolumeMl, 200), "self transfer");
Assert(Eq(Flow.RequestedMl(false,-1,100,1),0), "closed cap");
Assert(Eq(Flow.RequestedMl(true,1,100,1),0), "upright");
Assert(Eq(Flow.RequestedMl(true,-.5,100,.1),5), "tilted flow");
var cap = new CapState();
Assert(cap.Update(35) && cap.Update(20) && !cap.Update(5), "cap hysteresis");
var food = new BiteState(2);
Assert(!food.Step(false,true,1), "must be held");
Assert(food.Step(true,true,0) && !food.Step(true,true,1), "single bite per approach");
food.Step(true,false,0);
Assert(food.Step(true,true,1) && food.Remaining == 0, "last bite");
Assert(!food.Step(true,false,1) && !food.Step(true,true,1), "consumed item");
try { glass.Drain(double.NaN); throw new Exception("NaN accepted"); }
catch (ArgumentOutOfRangeException) { Console.WriteLine("PASS: invalid volume rejected"); }
Assert(Eq(FoodRules.AvatarScale(.2), .55), "small avatar clamp");
Assert(Eq(FoodRules.AvatarScale(5), 2.2), "large avatar clamp");
Assert(FoodRules.MouthRadius(1,true)>FoodRules.MouthRadius(1,false), "mouth hysteresis");
Assert(Eq(FoodRules.RemainingMass(.3,2,3),.2), "food mass reduction");
Assert(Eq(FoodRules.RemainingMass(.3,0,3),.01), "positive physics mass");
Console.WriteLine("All simulation checks passed.");