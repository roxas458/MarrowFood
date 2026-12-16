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
var waterDef=PackageDefinition.For(DrinkKind.Water);
var water=waterDef.CreateFull();
Assert(Eq(water.VolumeMl,500)&&Eq(water.MassKg,.534), "water package full mass");
Assert(Eq(PackageDefinition.For(DrinkKind.Juice).CapacityMl,330), "juice capacity");
Assert(Eq(PackageDefinition.For(DrinkKind.Milk).CreateFull().MassKg,1.075), "milk full mass");
var latch=new CapLatch();
Assert(latch.Update(0,true)&&latch.IsHeld, "cap drive released while held");
Assert(latch.Update(70,false)&&Eq(latch.TargetDegrees,105), "cap latches open");
Assert(!latch.Update(90,false)&&Eq(latch.TargetDegrees,105), "stable open target");
latch.Update(80,true); latch.Update(20,false);
Assert(Eq(latch.TargetDegrees,0), "cap latches closed");
latch.Reset(); Assert(!latch.IsHeld&&Eq(latch.TargetDegrees,0), "latch reset");
Assert(Eq(PackageFlow.Request(water,waterDef,false,-1,1),0), "closed inverted package");
Assert(Eq(PackageFlow.Request(water,waterDef,true,0,1),0), "horizontal package");
Assert(Eq(PackageFlow.Request(water,waterDef,true,-1,.1),12), "inverted flow");
water.Drain(495);
Assert(Eq(PackageFlow.Request(water,waterDef,true,-1,1),5), "flow clamped to remaining liquid");
Assert(Eq(water.PourInto(null,5),5)&&Eq(water.MassKg,.035), "drained package mass");
var src=new Vessel(500,.04,Liquid.Juice,500);
var dst=new Vessel(250,.16,Liquid.Milk,200);
var tx=LiquidRules.Transfer(src,dst,80);
Assert(Eq(tx.RemovedMl,80)&&Eq(tx.ReceivedMl,50)&&Eq(tx.SpilledMl,30), "transfer and overflow accounting");
Assert(Eq(src.VolumeMl+dst.VolumeMl+tx.SpilledMl,700), "global volume accounting");
Assert(Eq(dst.Contents.DensityKgPerL,(200*1.03+50*1.05)/250), "mixed density");
var sipResult=LiquidRules.Transfer(dst,null,LiquidRules.SipRequest(dst,true,true,0,.1),true);
Assert(Eq(sipResult.DrunkMl,4.5)&&Eq(sipResult.SpilledMl,0), "drinking accounting");
Assert(Eq(LiquidRules.SipRequest(dst,false,true,0,1),0), "unheld cup not drinking");
Assert(Eq(LiquidRules.SipRequest(dst,true,false,0,1),0), "distant cup not drinking");
Assert(Eq(LiquidRules.SipRequest(dst,true,true,1,1),0), "upright not drinking");
Assert(Eq(LiquidRules.SpillThreshold(1,.4),1), "upright cup threshold");
Assert(Eq(LiquidRules.SpillThreshold(-1,.4),0), "inverted cup threshold");
Assert(Eq(LiquidRules.CupRequest(dst,1,.4,100,1),0), "upright cup no spill");
Assert(Eq(LiquidRules.CupRequest(dst,-1,.4,100,.1),10), "inverted cup spills");
var almostEmpty=new Vessel(250,.16,Liquid.Water,2);
Assert(Eq(LiquidRules.CupRequest(almostEmpty,-1,.4,100,1),2), "spill clamped to available");
Assert(Eq(LiquidRules.Transfer(src,src,20).RemovedMl,0), "no self transfer");
Assert(Eq(SurfaceMath.Offset(0,1,.25),-.5), "upright plane");
Assert(Math.Abs(SurfaceMath.Offset(1,0,.5))<.00001,"horizontal half plane");
Assert(Eq(SurfaceMath.Fraction(1,1,0),.5),"tilted symmetry");
foreach(double a in new[]{0.0,.01,.3,1.0})
foreach(double b in new[]{0.0,.01,.5,1.0})
{
    if(a+b==0)continue;
    foreach(double fill in new[]{.02,.25,.5,.75,.98})
    {
        double offset=SurfaceMath.Offset(a,b,fill);
        Assert(Math.Abs(SurfaceMath.Fraction(a,b,offset)-fill)<.0001,"plane volume roundtrip");
    }
}
var registry=new ActiveRegistry<object>();var one=new object();var two=new object();var three=new object();
registry.Add(one);registry.Add(two);registry.Add(one);
Assert(registry.Count==2,"registry deduplicates");
int snapshot=registry.Count;registry.Remove(one);registry.Add(three);
Assert(snapshot==2&&registry.At(0)==null&&ReferenceEquals(registry.At(1),two),"stable slots while iterating");
registry.Compact();
Assert(registry.Count==2&&ReferenceEquals(registry.At(1),three),"registry compaction");
var budget=new QueryBudget();budget.Reset(2);
Assert(budget.TrySpend()&&budget.TrySpend()&&!budget.TrySpend()&&budget.Used==2,"bounded query budget");
budget.Reset(1);Assert(budget.Remaining==1&&budget.Used==0,"budget reset");
Assert(!RuntimePolicy.NeedsCupWork(false,true,100,false,false),"sleeping stable cup");
Assert(RuntimePolicy.NeedsCupWork(false,true,100,false,true),"sleeping spilling cup");
Assert(!RuntimePolicy.NeedsCupWork(true,false,0,true,true),"empty cup idle");
Assert(RuntimePolicy.NeedsPackageWork(false,true,true,true,false),"sleeping inverted open package");
Assert(!RuntimePolicy.NeedsPackageWork(false,true,false,false,false),"closed sleeping package");
Assert(Eq(RuntimePolicy.ClampDelta(1),.15),"long frame bounded");
Console.WriteLine("All simulation checks passed.");