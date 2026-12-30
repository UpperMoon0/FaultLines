namespace FaultLines;

// Each pad touches two edges. Generate from an attainable setting so the
// three target sums always have a unique whole-number solution.
internal sealed class PolishPlan
{
    private readonly int[] pads = { 2, 2, 2 };
    private readonly int[] targets;
    internal PolishPlan(Random rng)
    {
        int a, b, c;
        do { a = rng.Next(5); b = rng.Next(5); c = rng.Next(5); }
        while (a == b && b == c || a+b+c > 10);
        targets = new[] { a+b, b+c, c+a };
    }

    public int Pad(int i) => pads[i];
    public int Target(int i) => targets[i];
    public int Pressure(int i) => pads[i] + pads[(i+1)%3];
    public void Adjust(int i, int delta) => pads[i] = Math.Clamp(pads[i]+delta, 0, 4);
    private int Error => Math.Abs(Pressure(0)-Target(0)) + Math.Abs(Pressure(1)-Target(1)) + Math.Abs(Pressure(2)-Target(2));
    private int Excess => Math.Max(0, pads.Sum()-targets.Sum()/2);
    public int Success => Math.Max(20, 85 - 8*Error);
    public int Leap => Math.Min(Success, Math.Max(0, 15 + 17*Math.Min(2,Excess) - 3*Error));
    public int Result(int from, int to, int roll) => roll >= Success ? from :
        roll < Leap && to < 4 ? to*2 : to;
    public int Minutes(int hours, bool fast) => fast ? hours*30 : hours*(60 + 10*Math.Min(6, Error));
}
