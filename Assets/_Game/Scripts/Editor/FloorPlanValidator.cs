using System;
using System.Collections.Generic;
using ShadowStrike.Endless;
using ShadowStrike.Guards;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Catches floor-plan mistakes before they become a scene: overlapping rooms, narrow doors,
    /// patrols through walls, anything unreachable and guards that can see the spawn point.
    /// Free of UnityEngine, like FloorPlan.
    /// </summary>
    public static class FloorPlanValidator
    {
        private const float Cell = 0.25f;
        private const float Body = 0.4f;

        public static List<string> Check(FloorPlan plan)
        {
            var problems = new List<string>();
            CheckShape(plan, problems);
            if (plan.IsEndless) CheckEndless(plan, problems);
            CheckPatrols(plan, problems);
            CheckReachable(plan, problems);
            CheckSpawnUnseen(plan, problems);
            return problems;
        }

        // An endless room has to hold whoever may stand on its marked spots, so all of them are tried.
        private static IEnumerable<FloorPlan.Guard> Everyone(FloorPlan plan)
        {
            foreach (FloorPlan.Guard g in plan.Guards) yield return g;
            foreach (RoomSlot slot in plan.Slots)
            {
                foreach (GuardKind kind in Enum.GetValues(typeof(GuardKind)))
                {
                    if (!RoomFiller.MayStand(kind, slot)) continue;
                    foreach (bool backwards in new[] { false, true })
                    {
                        if (backwards && slot.route.Length <= 4) continue; // there and back is the same either way
                        var order = new GuardOrder { Slot = slot, Kind = kind, Backwards = backwards };
                        float[] route = order.Route();
                        var guard = new FloorPlan.Guard { Kind = kind, X = route[0], Z = route[1], Yaw = order.Yaw() };
                        guard.Headings.AddRange(order.Headings());
                        for (int i = 0; order.Walks && i < route.Length; i += 2) guard.Waypoints.Add(new[] { route[i], route[i + 1] });
                        yield return guard;
                    }
                }
            }
        }

        private static void CheckEndless(FloorPlan plan, List<string> problems)
        {
            const float Half = FloorPlan.PassageWidth * 0.5f;
            FloorPlan.Room first = plan.RoomAt(plan.In, FloorPlan.PorchLength + 0.01f), last = plan.RoomAt(plan.Out, plan.Length - 0.01f);
            if (first == null || plan.In - Half < first.X0 || plan.In + Half > first.X1) problems.Add("the entrance does not fit its wall");
            if (last == null || plan.Out - Half < last.X0 || plan.Out + Half > last.X1) problems.Add("the gate does not fit its wall");

            plan.Bounds(out float minX, out float maxX, out _, out _);
            if (maxX - minX > 16f) problems.Add($"{maxX - minX} m wide; 16 is the most");
            if (plan.Shape == null) problems.Add("no shape");

            bool sealedBy = plan.Seal == 0 || plan.Slots.FindAll(s => s.lane == 0).Count >= plan.Seal;
            foreach (FloorPlan.Lane lane in plan.Lanes)
            {
                int index = plan.Lanes.IndexOf(lane);
                sealedBy &= plan.Slots.FindAll(s => s.lane == index).Count >= lane.Seal;
            }
            if (!sealedBy) problems.Add("fewer spots than kills needed");
            if (plan.Kind == RoomKind.Fork && plan.Lanes.Count != 2) problems.Add("a fork needs two lanes");
            if (plan.Kind == RoomKind.Shrine && plan.Altar == null) problems.Add("a shrine needs an altar");

            foreach (FloorPlan.Door d in plan.Doors)
            {
                FloorPlan.Room a = plan.FindRoom(d.A), b = plan.FindRoom(d.B);
                if (a == null || b == null) continue;
                bool across = a.Z1 == b.Z0 || b.Z1 == a.Z0;
                float x = across ? d.At : a.X1 == b.X0 ? a.X1 : b.X1, z = across ? (a.Z1 == b.Z0 ? a.Z1 : b.Z1) : d.At;
                float clearX = across ? d.Width * 0.5f - 0.1f : 1f, clearZ = across ? 1f : d.Width * 0.5f - 0.1f;
                foreach (FloorPlan.Box box in plan.Boxes)
                {
                    if (Math.Abs(box.X - x) < clearX + box.SizeX * 0.5f && Math.Abs(box.Z - z) < clearZ + box.SizeZ * 0.5f)
                    {
                        problems.Add($"a box at ({box.X}, {box.Z}) crowds the door {d.A}-{d.B}");
                    }
                }
            }
            foreach (RoomSlot slot in plan.Slots)
            {
                if (slot.type != SlotType.Walk && !CanBeReachedFromBehind(plan, slot)) problems.Add($"nobody can get behind the {slot.type} spot at ({slot.route[0]}, {slot.route[1]})");
            }

            foreach (FloorPlan.Item h in plan.HidingSpots)
            {
                foreach (FloorPlan.Wall w in plan.Walls)
                {
                    if (h.X > w.X0 - 0.7f && h.X < w.X1 + 0.7f && h.Z > w.Z0 - 0.7f && h.Z < w.Z1 + 0.7f)
                    {
                        problems.Add($"the vent at ({h.X}, {h.Z}) runs into a wall");
                        break;
                    }
                }
                foreach (FloorPlan.Box b in plan.Boxes)
                {
                    if (Math.Abs(h.X - b.X) < 0.7f + b.SizeX * 0.5f && Math.Abs(h.Z - b.Z) < 0.7f + b.SizeZ * 0.5f) problems.Add($"the vent at ({h.X}, {h.Z}) runs into a box");
                }
            }
        }

        // Room to stand behind it for at least one way it faces, or a vent at arm's length.
        private static bool CanBeReachedFromBehind(FloorPlan plan, RoomSlot slot)
        {
            float x = slot.route[0], z = slot.route[1];
            foreach (FloorPlan.Item vent in plan.HidingSpots)
            {
                if (Math.Max(Math.Abs(vent.X - x), Math.Abs(vent.Z - z)) < 2f && LineOfSight(plan, x, z, vent.X, vent.Z)) return true;
            }
            foreach (float facing in slot.facings)
            {
                double back = (facing + 180f) * Math.PI / 180.0;
                float bx = x + (float)Math.Sin(back) * 1.1f, bz = z + (float)Math.Cos(back) * 1.1f;
                if (plan.RoomAt(bx, bz) != null && !Blocked(plan, bx, bz, Body)) return true;
            }
            return false;
        }

        private static void CheckShape(FloorPlan plan, List<string> problems)
        {
            for (int i = 0; i < plan.Rooms.Count; i++)
            {
                for (int j = i + 1; j < plan.Rooms.Count; j++)
                {
                    FloorPlan.Room a = plan.Rooms[i], b = plan.Rooms[j];
                    if (a.X0 < b.X1 && b.X0 < a.X1 && a.Z0 < b.Z1 && b.Z0 < a.Z1) problems.Add($"rooms {a.Name} and {b.Name} overlap");
                }
            }

            foreach (FloorPlan.Door d in plan.Doors)
            {
                if (d.Width < 2f) problems.Add($"door {d.A}-{d.B} is narrower than 2 m");
                FloorPlan.Room a = plan.FindRoom(d.A), b = plan.FindRoom(d.B);
                if (a == null || b == null)
                {
                    problems.Add($"door {d.A}-{d.B} names a missing room");
                    continue;
                }
                float lo = d.At - d.Width * 0.5f, hi = d.At + d.Width * 0.5f;
                bool across = (a.Z1 == b.Z0 || b.Z1 == a.Z0) && lo >= Math.Max(a.X0, b.X0) && hi <= Math.Min(a.X1, b.X1);
                bool along = (a.X1 == b.X0 || b.X1 == a.X0) && lo >= Math.Max(a.Z0, b.Z0) && hi <= Math.Min(a.Z1, b.Z1);
                if (!across && !along) problems.Add($"door {d.A}-{d.B} at {d.At} is not on a shared wall");
            }
        }

        private static void CheckPatrols(FloorPlan plan, List<string> problems)
        {
            var told = new HashSet<string>();
            foreach (FloorPlan.Guard g in Everyone(plan))
            {
                if (!told.Add($"{g.X} {g.Z} {g.Waypoints.Count}")) continue; // one look at each spot will do
                var points = new List<float[]> { new[] { g.X, g.Z } };
                points.AddRange(g.Waypoints);
                for (int i = 0; i < points.Count; i++)
                {
                    float[] from = points[i], to = points[(i + 1) % points.Count];
                    for (int s = 0; s <= 100; s++)
                    {
                        float x = from[0] + (to[0] - from[0]) * s / 100f, z = from[1] + (to[1] - from[1]) * s / 100f;
                        if (plan.RoomAt(x, z) == null && !InDoorway(plan, x, z) || Blocked(plan, x, z, Body))
                        {
                            problems.Add($"{g.Kind} at ({g.X}, {g.Z}) hits a wall or box near ({x:0.0}, {z:0.0})");
                            i = points.Count;
                            break;
                        }
                    }
                }
            }
        }

        private static bool InDoorway(FloorPlan plan, float x, float z)
        {
            return plan.RoomAt(x + 0.05f, z + 0.05f) != null || plan.RoomAt(x - 0.05f, z - 0.05f) != null;
        }

        private static bool Blocked(FloorPlan plan, float x, float z, float radius)
        {
            foreach (FloorPlan.Wall w in plan.Walls)
            {
                if (x > w.X0 - radius && x < w.X1 + radius && z > w.Z0 - radius && z < w.Z1 + radius) return true;
            }
            foreach (FloorPlan.Box b in plan.Boxes)
            {
                if (Math.Abs(x - b.X) < b.SizeX * 0.5f + radius && Math.Abs(z - b.Z) < b.SizeZ * 0.5f + radius) return true;
            }
            return false;
        }

        // Everything must be reachable on foot from the spawn.
        private static void CheckReachable(FloorPlan plan, List<string> problems)
        {
            HashSet<long> seen = Flood(plan);
            foreach (FloorPlan.Guard g in plan.Guards) Require(seen, g.X, g.Z, g.Kind.ToString(), problems);
            foreach (FloorPlan.Item h in plan.HidingSpots) Require(seen, h.X, h.Z, "hiding spot", problems);
            foreach (RoomSlot s in plan.Slots)
            {
                for (int i = 0; i < s.route.Length; i += 2) Require(seen, s.route[i], s.route[i + 1], s.type + " spot", problems);
            }
            if (plan.Lever != null) Require(seen, plan.Lever.X, plan.Lever.Z, "lever", problems);
            if (plan.Altar != null) Require(seen, plan.Altar.X, plan.Altar.Z, "altar", problems);
            if (plan.IsEndless) Require(seen, plan.Out, plan.Length - 0.5f, "gate", problems);
            foreach (FloorPlan.Item s in plan.Switches)
            {
                Require(seen, s.X, s.Z, "switch", problems);
                if (!AllTurrets(plan).Exists(t => t.Id == s.Colour)) problems.Add($"switch {s.Colour} has no turret");
            }
            foreach (FloorPlan.Turret t in AllTurrets(plan))
            {
                if (plan.RoomAt(t.X, t.Z) == null) problems.Add($"turret at ({t.X}, {t.Z}) is outside the rooms");
                if (t.Id != null && !plan.Switches.Exists(s => s.Colour == t.Id)) problems.Add($"turret {t.Id} has no switch");
            }
        }

        private static List<FloorPlan.Turret> AllTurrets(FloorPlan plan)
        {
            var turrets = new List<FloorPlan.Turret>(plan.Turrets);
            foreach (FloorPlan.HazardSlot h in plan.HazardSlots) if (h.Gun != null) turrets.Add(h.Gun);
            return turrets;
        }

        private static void Require(HashSet<long> seen, float x, float z, string what, List<string> problems)
        {
            if (!Near(seen, x, z)) problems.Add($"{what} at ({x}, {z}) cannot be reached");
        }

        private static long Id(int i, int j) => ((long)i << 32) ^ (uint)j;

        private static bool Near(HashSet<long> seen, float x, float z)
        {
            int ci = (int)Math.Round(x / Cell), cj = (int)Math.Round(z / Cell);
            for (int i = -3; i <= 3; i++)
            {
                for (int j = -3; j <= 3; j++)
                {
                    if (seen.Contains(Id(ci + i, cj + j))) return true;
                }
            }
            return false;
        }

        private static HashSet<long> Flood(FloorPlan plan)
        {
            plan.Bounds(out float minX, out float maxX, out float minZ, out float maxZ);
            var seen = new HashSet<long>();
            var queue = new Queue<int[]>();
            queue.Enqueue(new[] { (int)Math.Round(plan.SpawnX / Cell), (int)Math.Round(plan.SpawnZ / Cell) });
            int[] di = { 1, -1, 0, 0 }, dj = { 0, 0, 1, -1 };
            while (queue.Count > 0)
            {
                int[] at = queue.Dequeue();
                for (int k = 0; k < 4; k++)
                {
                    int i = at[0] + di[k], j = at[1] + dj[k];
                    float x = i * Cell, z = j * Cell;
                    if (x <= minX || x >= maxX || z <= minZ || z >= maxZ || seen.Contains(Id(i, j)) || Blocked(plan, x, z, Body)) continue;
                    if (plan.IsEndless && plan.RoomAt(x, z) == null && !InDoorway(plan, x, z)) continue;
                    seen.Add(Id(i, j));
                    queue.Enqueue(new[] { i, j });
                }
            }
            return seen;
        }

        private static void CheckSpawnUnseen(FloorPlan plan, List<string> problems)
        {
            var told = new HashSet<string>();
            foreach (FloorPlan.Guard g in Everyone(plan))
            {
                var poses = new List<float[]>(); // x, z, yaw
                if (g.Waypoints.Count > 1)
                {
                    for (int i = 0; i < g.Waypoints.Count; i++)
                    {
                        float[] a = g.Waypoints[i], b = g.Waypoints[(i + 1) % g.Waypoints.Count];
                        float yaw = (float)(Math.Atan2(b[0] - a[0], b[1] - a[1]) * 180.0 / Math.PI);
                        for (int s = 0; s <= 10; s++) poses.Add(new[] { a[0] + (b[0] - a[0]) * s / 10f, a[1] + (b[1] - a[1]) * s / 10f, yaw });
                    }
                }
                else
                {
                    poses.Add(new[] { g.X, g.Z, g.Yaw });
                    foreach (float heading in g.Headings) poses.Add(new[] { g.X, g.Z, g.Yaw + heading });
                }

                FloorPlan.Vision(g.Kind, out float range, out float half);
                if (g.Kind == GuardKind.Sniper && g.Headings.Count == 0) half += FloorPlan.SniperSweep;
                foreach (float[] p in poses)
                {
                    if (Sees(plan, p[0], p[1], p[2], range, half))
                    {
                        if (told.Add($"{g.Kind} {g.X} {g.Z}")) problems.Add($"{g.Kind} at ({g.X}, {g.Z}) can see the spawn point");
                        break;
                    }
                }
            }

            foreach (FloorPlan.Turret t in AllTurrets(plan))
            {
                if (Sees(plan, t.X, t.Z, t.Yaw, FloorPlan.TurretRange, FloorPlan.TurretHalfAngle + FloorPlan.TurretSweep))
                {
                    problems.Add($"turret at ({t.X}, {t.Z}) can see the spawn point");
                }
            }
        }

        private static bool Sees(FloorPlan plan, float x, float z, float yaw, float range, float half)
        {
            double dx = plan.SpawnX - x, dz = plan.SpawnZ - z, distance = Math.Sqrt(dx * dx + dz * dz);
            double off = Math.Abs(Math.IEEERemainder(Math.Atan2(dx, dz) * 180.0 / Math.PI - yaw, 360.0));
            return distance <= range && off <= half && LineOfSight(plan, x, z, plan.SpawnX, plan.SpawnZ);
        }

        private static bool LineOfSight(FloorPlan plan, float ax, float az, float bx, float bz)
        {
            for (int s = 1; s < 200; s++)
            {
                float x = ax + (bx - ax) * s / 200f, z = az + (bz - az) * s / 200f;
                foreach (FloorPlan.Wall w in plan.Walls)
                {
                    if (!w.Glass && w.GlassSlot == null && x > w.X0 && x < w.X1 && z > w.Z0 && z < w.Z1) return false;
                }
                foreach (FloorPlan.Box b in plan.Boxes)
                {
                    if (Math.Abs(x - b.X) < b.SizeX * 0.5f && Math.Abs(z - b.Z) < b.SizeZ * 0.5f) return false;
                }
            }
            return true;
        }
    }
}
