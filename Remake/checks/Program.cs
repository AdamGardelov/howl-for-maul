using System;
using FrostMaze.Tests;
class Program
{
    static int Main(string[] args)
    {
        if(args.Length>0)switch(args[0])
        {
            case "--balance":return Balance.Run(args);              // a bot plays every order and difficulty
            case "--tune":return Balance.Tune(args);                // fit creep health and tower damage to those matches
            case "--power":return Balance.Power(args);              // what each boon, path and further player is worth
            case "--refine":return Balance.Refine(args);
            case "--advice":return Balance.Advice(args);            // how often the scout judges a wave right
            case "--counsel":return Balance.Counsel(args);          // a player who does only what the scout says
            case "--capacity":return Balance.Survey(args);
            case "--roster":return Balance.Roster(args);
            case "--worth":return Balance.Worth(args);
            case "--rows":return Balance.Rows(args);
            case "--layout":return Balance.Layout(args);
            case "--chief":return Balance.Chief(args);
            case "--stuck":return Balance.Stuck(args);              // creeps that stop making way
            case "--maze-probe":return MazeProbe.Run();
            case "--navigation-benchmark":return NavigationBenchmark.Run();
            case "--habits":return Habits.Run(args);
            case "--network-check":return NetworkChecks.Run();
            case "--network-peer":return NetworkChecks.Peer(int.Parse(args[1]));
        }
        int failed = 0;var all=SimulationCases.All;
        if(args.Length>1&&args[0]=="--part"){var cut=Array.ConvertAll(args[1].Split('/'),int.Parse);all=Array.FindAll(all,t=>Array.IndexOf(SimulationCases.All,t)%cut[1]==cut[0]);}
        foreach (var test in all)
        {
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                test.Run();
                Console.WriteLine("PASS  " + test.Name + " (" + watch.ElapsedMilliseconds + " ms)");
            }
            catch (Exception e) { failed++; Console.WriteLine("FAIL  " + test.Name + ": " + e.Message); }
        }
        Console.WriteLine($"{all.Length - failed}/{all.Length} passed");
        return failed == 0 ? 0 : 1;
    }
}
