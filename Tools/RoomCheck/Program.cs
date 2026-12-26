using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ShadowStrike.Editor;
using ShadowStrike.Endless;
using ShadowStrike.Guards;

namespace ShadowStrike.Tools;

/// <summary>
/// Checks the endless rooms without opening Unity. Run it from this folder after editing EndlessRooms.cs:
///
///   dotnet run -c Release                     every plan, 20 fillings of every room in each zone, 1,000 runs
///   dotnet run -c Release -- 100              the same with 100 fillings
///   dotnet run -c Release -- draw rooms.html  a page showing every room, filled, with its quickest unseen way
///   dotnet run -c Release -- draw rooms.html 4 12   the same for zone 4 with another roll of the dice (12)
/// </summary>
internal static class Program
{
    private static readonly List<FloorPlan> Rooms = EndlessRooms.Load();

    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "draw")
        {
            string file = args.Length > 1 ? args[1] : "rooms.html";
            int zone = args.Length > 2 ? int.Parse(args[2]) : 1, seed = args.Length > 3 ? int.Parse(args[3]) : 0;
            File.WriteAllText(file, Drawing.Page(Rooms, zone, seed));
            Console.WriteLine($"Drew {Rooms.Count} rooms in {Path.GetFullPath(file)}");
            return 0;
        }

        int fillings = args.Length > 0 ? int.Parse(args[0]) : 20;
        int faults = CheckPlans() + SearchRoutes(fillings) + DealRuns(1000);
        Console.WriteLine(faults == 0 ? "\nEverything is sound." : $"\n{faults} faults.");
        return faults == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------------------- what the game does

    public static int LanesOf(FloorPlan room) => Math.Max(1, room.Lanes.Count);
    public static bool HasRoutes(FloorPlan room) => room.Kind != RoomKind.Shrine && room.Kind != RoomKind.Boss;

    // Guards walk faster as the zones go by: EndlessRunManager.
    public static float PatrolSpeed(int zone) => 2.5f * Math.Min(1.4f, 1f + 0.08f * (zone - 1));

    private static int NumberOf(FloorPlan room, int zone)
    {
        int step = room.Kind switch { RoomKind.Opener => 0, RoomKind.Stealth => 1, RoomKind.Fork => 2, RoomKind.Shrine => 4, RoomKind.Boss => 5, _ => 3 };
        return (zone - 1) * RoomDeck.RoomsPerZone + step;
    }

    /// <summary>Fills a room as EndlessChunkInstance does: dangers first, then the guards of each lane.</summary>
    public static (List<GuardOrder> Guards, List<int> Hazards) Fill(FloorPlan room, int zone, int seed)
    {
        var rng = new Random(seed);
        ZoneTheme theme = EndlessZones.Themes[Math.Min(zone, EndlessZones.Themes.Length) - 1];
        List<int> hazards = RoomFiller.Hazards(room.HazardSlots.ConvertAll(h => h.Type), room.Kind, theme, rng);
        var guards = new List<GuardOrder>();
        for (int lane = 0; lane < LanesOf(room); lane++)
        {
            int least = room.Lanes.Count > 0 ? room.Lanes[lane].Seal : room.Seal;
            guards.AddRange(RoomFiller.Guards(room.Slots, lane, room.Kind, NumberOf(room, zone), zone, theme, least, rng));
        }
        return (guards, hazards);
    }

    // ----------------------------------------------------------------------------------------- the checks

    private static int CheckPlans()
    {
        int faults = 0;
        foreach (FloorPlan room in Rooms)
        {
            foreach (string problem in FloorPlanValidator.Check(room))
            {
                faults++;
                Console.WriteLine($"{room.Id}: {problem}");
            }
        }
        Console.WriteLine($"{Rooms.Count} plans checked, {faults} problems.\n");
        return faults;
    }

    // Zone 5 needs no upper end: later zones are filled no harder, only their guards last longer.
    private static int SearchRoutes(int fillings)
    {
        const int Zones = 5;
        var jobs = new List<(FloorPlan Room, int Lane, int Zone, int Seed)>();
        foreach (FloorPlan room in Rooms.Where(HasRoutes))
            for (int lane = 0; lane < LanesOf(room); lane++)
                for (int zone = room.MinZone; zone <= Zones; zone++)
                    for (int seed = 0; seed < fillings; seed++) jobs.Add((room, lane, zone, seed));

        var found = new ConcurrentBag<(FloorPlan Room, int Lane, int Zone, int Seed, RouteSearch.Result Way)>();
        Parallel.ForEach(Partitioner.Create(jobs, loadBalance: true), job =>
        {
            (List<GuardOrder> guards, List<int> hazards) = Fill(job.Room, job.Zone, job.Seed);
            float offset = new Random(job.Seed * 31 + 7).Next(100) * 0.2f; // the guards were there first
            found.Add((job.Room, job.Lane, job.Zone, job.Seed, new RouteSearch(job.Room, guards, hazards, job.Lane, PatrolSpeed(job.Zone), offset).Find()));
        });

        Console.WriteLine("Quickest unseen way, in seconds   par   zone 1  zone 2  zone 3  zone 4  zone 5");
        int faults = 0;
        foreach (var group in found.GroupBy(f => (f.Room, f.Lane)).OrderBy(g => Rooms.IndexOf(g.Key.Room)).ThenBy(g => g.Key.Lane))
        {
            (FloorPlan room, int lane) = group.Key;
            string name = room.Lanes.Count > 0 ? $"{room.Id} ({"ab"[lane]})" : room.Id;
            IEnumerable<string> medians = Enumerable.Range(1, Zones).Select(zone =>
            {
                List<float> times = group.Where(f => f.Zone == zone && f.Way.Found).Select(f => f.Way.Seconds).Order().ToList();
                return times.Count == 0 ? "     - " : $"{times[times.Count / 2],6:0.0} ";
            });
            Console.WriteLine($"{name,-32}{room.Par,5:0.#}  {string.Join(" ", medians)}");
            foreach (var miss in group.Where(f => !f.Way.Found).OrderBy(f => f.Zone).ThenBy(f => f.Seed))
            {
                if (faults++ < 20) Console.WriteLine($"    zone {miss.Zone}, seed {miss.Seed}: {miss.Way.Problem}");
            }
        }
        Console.WriteLine($"{jobs.Count} filled rooms searched, {faults} without an unseen way.\n");
        return faults;
    }

    // Deals whole runs and checks the rules of order: nothing twice in a zone, no shape twice in a row,
    // nothing before its zone, doorways near the middle, and never more guards than allowed.
    private static int DealRuns(int runs)
    {
        const int Zones = 9;
        List<RoomCard> cards = Rooms.ConvertAll(r => new RoomCard { Id = r.Id, Shape = r.Shape, Kind = r.Kind, MinZone = r.MinZone, In = r.In, Out = r.Out });
        int faults = 0;
        float furthest = 0f;
        var guardsBy = new int[Zones + 1];
        for (int run = 0; run < runs; run++)
        {
            var rng = new Random(run);
            var deck = new RoomDeck(cards, rng);
            float x = 0f;
            string lastShape = null;
            var thisZone = new HashSet<string>();
            for (int number = 0; number < Zones * RoomDeck.RoomsPerZone; number++)
            {
                int zone = RoomDeck.ZoneOf(number);
                if (number % RoomDeck.RoomsPerZone == 0) thisZone.Clear();
                RoomCard card = deck.Next(number, x, out bool mirrored);
                x += (mirrored ? -1f : 1f) * (card.Out - card.In);
                furthest = Math.Max(furthest, Math.Abs(x));
                if (!thisZone.Add(card.Id) || card.Shape == lastShape || card.MinZone > zone || Math.Abs(x) > 20f) faults++;
                lastShape = card.Shape;

                FloorPlan room = Rooms.Find(r => r.Id == card.Id);
                int most = 0;
                for (int lane = 0; lane < LanesOf(room); lane++)
                {
                    int least = room.Lanes.Count > 0 ? room.Lanes[lane].Seal : room.Seal;
                    List<GuardOrder> guards = RoomFiller.Guards(room.Slots, lane, room.Kind, number, zone, EndlessZones.Themes[deck.ThemeOf(zone)], least, rng);
                    int Count(GuardKind kind) => guards.Count(g => g.Kind == kind);
                    if (guards.Count < least || guards.Count > RoomFiller.MaxGuards || Count(GuardKind.Sniper) > 1 || Count(GuardKind.Bomber) > 1 || Count(GuardKind.Ninja) > 2) faults++;
                    if (EndlessZones.IsNightmare(zone) && guards.Count > 0 && !guards.Exists(g => g.Elite)) faults++;
                    most = Math.Max(most, guards.Count);
                }
                guardsBy[zone] += most;
            }
        }
        Console.WriteLine($"{runs} runs of {Zones} zones dealt, {faults} broken rules. Doorways stray at most {furthest:0} m from the middle.");
        Console.WriteLine($"Guards met in a zone: {string.Join("  ", guardsBy.Skip(1).Select(g => $"{(float)g / runs:0.0}"))}");
        return faults;
    }
}
