using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using ShadowStrike.Editor;
using ShadowStrike.Endless;
using ShadowStrike.Guards;

namespace ShadowStrike.Tools;

/// <summary>A web page with a picture of every room: who stands where, what they see and the quickest unseen way.</summary>
internal static class Drawing
{
    private const float Scale = 18f;

    public static string Page(IEnumerable<LevelPlan> rooms, int zone, int seed)
    {
        var page = new StringBuilder();
        page.Append("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><title>Endless rooms</title><style>");
        page.Append("body{background:#0e111a;color:#dfe6f3;font:14px system-ui,sans-serif;margin:24px}main{display:flex;flex-wrap:wrap;gap:20px;align-items:flex-end}figure{margin:0}figcaption{margin-bottom:6px}small{color:#93a0b8}</style>");
        page.Append($"<h1>Endless rooms, zone {zone}</h1><p>S warden, G gunner, H hunter, N sniper, W lookout, J ninja, M bomber, P spitter. A white rim is armour, a gold one a champion. ");
        page.Append("Lines are the quickest unseen ways, one for each side of a fork. Faint shapes are dangers this filling left switched off.</p><main>");
        foreach (LevelPlan room in rooms) page.Append(Figure(room, Math.Max(zone, room.MinZone), seed));
        return page.Append("</main></html>").ToString();
    }

    private static string Figure(LevelPlan room, int zone, int seed)
    {
        (List<GuardOrder> guards, List<int> hazards) = Program.Fill(room, zone, seed);
        room.Bounds(out float minX, out float maxX, out _, out float maxZ);
        float left = minX - 1f, top = maxZ + 1f;
        string N(float v) => v.ToString("0.#", CultureInfo.InvariantCulture);
        float X(float x) => (x - left) * Scale;
        float Y(float z) => (top - z) * Scale;
        var svg = new StringBuilder();
        void Area(float x0, float x1, float z0, float z1, string fill, float opacity = 1f) =>
            svg.Append($"<rect x=\"{N(X(x0))}\" y=\"{N(Y(z1))}\" width=\"{N((x1 - x0) * Scale)}\" height=\"{N((z1 - z0) * Scale)}\" fill=\"{fill}\" opacity=\"{opacity.ToString(CultureInfo.InvariantCulture)}\"/>");
        void Middle(float x, float z, float sizeX, float sizeZ, string fill, float opacity = 1f) =>
            Area(x - sizeX / 2, x + sizeX / 2, z - sizeZ / 2, z + sizeZ / 2, fill, opacity);

        foreach (LevelPlan.Room part in room.Rooms) Area(part.X0, part.X1, part.Z0, part.Z1, "#2e3648");
        foreach (LevelPlan.Area plate in room.Plates) Middle(plate.X, plate.Z, plate.SizeX - 0.1f, plate.SizeZ - 0.1f, "#4c62a0");
        foreach (LevelPlan.Area pool in room.Pools) Middle(pool.X, pool.Z, pool.SizeX, pool.SizeZ, "#4f9a32");
        foreach (LevelPlan.Laser beam in room.Lasers) Middle(beam.X, beam.Z, beam.Length, 0.16f, "#ff2d45");
        foreach (LevelPlan.Turret gun in room.Turrets) Middle(gun.X, gun.Z, 0.7f, 0.7f, "#5a96ff");
        for (int i = 0; i < room.HazardSlots.Count; i++)
        {
            LevelPlan.HazardSlot slot = room.HazardSlots[i];
            float shown = hazards.Contains(i) ? 1f : 0.2f;
            if (slot.Pool != null) Middle(slot.Pool.X, slot.Pool.Z, slot.Pool.SizeX, slot.Pool.SizeZ, "#4f9a32", shown);
            if (slot.Beam != null) Middle(slot.Beam.X, slot.Beam.Z, slot.Beam.Length, 0.16f, "#ff2d45", shown);
            if (slot.Gun != null) Middle(slot.Gun.X, slot.Gun.Z, 0.7f, 0.7f, "#5a96ff", shown);
        }
        foreach (LevelPlan.Wall wall in room.Walls)
        {
            bool glass = wall.Glass || wall.GlassSlot != null && hazards.Exists(i => room.HazardSlots[i].Side == wall.GlassSlot);
            Area(wall.X0, wall.X1, wall.Z0, wall.Z1, glass ? "#6cc0e6" : "#8291ac");
        }
        foreach (LevelPlan.Box crate in room.Boxes) Middle(crate.X, crate.Z, crate.SizeX, crate.SizeZ, "#8c6239");
        foreach (LevelPlan.Item bush in room.HidingSpots) Middle(bush.X, bush.Z, 1.5f, 1.5f, "#2e7d52");
        foreach (LevelPlan.Item plate in room.Switches) Middle(plate.X, plate.Z, 1f, 1f, "#4c8bff");
        foreach (LevelPlan.Item gold in new[] { room.Lever, room.Altar }) if (gold != null) Middle(gold.X, gold.Z, 1f, 1f, "#ffc93f");
        Middle(room.Out, room.Length, LevelPlan.PassageWidth, 0.4f, "#ff5a5a");

        foreach (GuardOrder guard in guards)
        {
            LevelPlan.Vision(guard.Kind, out float range, out float half);
            float[] route = guard.Route(), turns = guard.Headings();
            float x = route[0], z = route[1];
            foreach (float turn in turns.Length == 0 ? new[] { 0f } : turns)
            {
                (float ax, float az) = Reach(guard.Yaw() + turn - half);
                (float bx, float bz) = Reach(guard.Yaw() + turn + half);
                svg.Append($"<path d=\"M{N(X(x))} {N(Y(z))}L{N(X(ax))} {N(Y(az))}A{N(range * Scale)} {N(range * Scale)} 0 0 1 {N(X(bx))} {N(Y(bz))}Z\" fill=\"{Colour(guard.Kind)}\" opacity=\"0.14\"/>");
            }
            (float, float) Reach(float yaw) => (x + range * MathF.Sin(yaw * MathF.PI / 180f), z + range * MathF.Cos(yaw * MathF.PI / 180f));
            if (!guard.Walks) continue;
            string round = string.Join(" ", Enumerable.Range(0, route.Length / 2).Select(i => $"{N(X(route[i * 2]))},{N(Y(route[i * 2 + 1]))}"));
            svg.Append($"<polygon points=\"{round}\" fill=\"none\" stroke=\"#9aa6be\" stroke-width=\"1\"/>");
        }

        var times = new List<string>();
        for (int lane = 0; Program.HasRoutes(room) && lane < Program.LanesOf(room); lane++)
        {
            RouteSearch.Result way = new RouteSearch(room, guards, hazards, lane, Program.PatrolSpeed(zone), 0f) { KeepPath = true }.Find();
            times.Add(way.Found ? $"{way.Seconds.ToString("0.0", CultureInfo.InvariantCulture)} s" : way.Problem);
            if (!way.Found) continue;
            svg.Append($"<polyline points=\"{string.Join(" ", way.Path.Select((Vector2 p) => $"{N(X(p.X))},{N(Y(p.Y))}"))}\" fill=\"none\" stroke=\"{(lane == 0 ? "#7fffff" : "#ffff8c")}\" stroke-width=\"2\"/>");
        }
        foreach (GuardOrder guard in guards)
        {
            float[] route = guard.Route();
            string rim = guard.Elite ? "#ffd54a" : guard.Armoured ? "#ffffff" : "#000000";
            svg.Append($"<circle cx=\"{N(X(route[0]))}\" cy=\"{N(Y(route[1]))}\" r=\"{(guard.Elite ? 11 : 9)}\" fill=\"{Colour(guard.Kind)}\" stroke=\"{rim}\" stroke-width=\"2\"/>");
            svg.Append($"<text x=\"{N(X(route[0]))}\" y=\"{N(Y(route[1]) + 4.5f)}\" text-anchor=\"middle\" font-size=\"12\" font-weight=\"700\">{RoomFiller.Letter(guard.Kind)}</text>");
        }

        string width = N((maxX - minX + 2f) * Scale), height = N((top + 0.5f) * Scale);
        string seal = room.Seal > 0 ? $", seal {room.Seal}" : string.Empty;
        return $"<figure><figcaption><b>{room.Id}</b><br><small>{room.Kind.ToString().ToLowerInvariant()}{seal}, zone {zone}{(times.Count > 0 ? ", " + string.Join(" / ", times) : "")}</small></figcaption>"
            + $"<svg width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\">{svg}</svg></figure>";
    }

    private static string Colour(GuardKind kind) => kind switch
    {
        GuardKind.Gunner => "#e65050",
        GuardKind.Lookout => "#ff78c8",
        GuardKind.Hunter => "#ff8c28",
        GuardKind.Spitter => "#5adc5a",
        GuardKind.Bomber => "#f0821e",
        GuardKind.Sniper => "#aa78ff",
        GuardKind.Ninja => "#3cdcdc",
        _ => "#ebbe3c"
    };
}
