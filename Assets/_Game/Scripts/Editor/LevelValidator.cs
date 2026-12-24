using System;
using System.Collections.Generic;
using System.Text;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Catches floor-plan mistakes before they become a scene: overlapping rooms, narrow doors,
    /// patrols through walls, anything unreachable and guards that can see the spawn point.
    /// Free of UnityEngine, like LevelPlan.
    /// </summary>
    public static class LevelValidator
    {
        private const float Cell = 0.25f;
        private const float Body = 0.4f;

        public static List<string> Check(LevelPlan plan)
        {
            var problems = new List<string>();
            CheckShape(plan, problems);
            CheckPatrols(plan, problems);
            CheckReachable(plan, problems);
            CheckSpawnUnseen(plan, problems);
            return problems;
        }

        private static void CheckShape(LevelPlan plan, List<string> problems)
        {
            for (int i = 0; i < plan.Rooms.Count; i++)
            {
                for (int j = i + 1; j < plan.Rooms.Count; j++)
                {
                    LevelPlan.Room a = plan.Rooms[i], b = plan.Rooms[j];
                    if (a.X0 < b.X1 && b.X0 < a.X1 && a.Z0 < b.Z1 && b.Z0 < a.Z1) problems.Add($"rooms {a.Name} and {b.Name} overlap");
                }
            }

            foreach (LevelPlan.Door d in plan.Doors)
            {
                if (d.Width < 2f) problems.Add($"door {d.A}-{d.B} is narrower than 2 m");
                LevelPlan.Room a = plan.FindRoom(d.A), b = plan.FindRoom(d.B);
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

            if (plan.Vault == null) problems.Add("there is no room called vault");
        }

        private static void CheckPatrols(LevelPlan plan, List<string> problems)
        {
            foreach (LevelPlan.Guard g in plan.Guards)
            {
                var points = new List<float[]> { new[] { g.X, g.Z } };
                points.AddRange(g.Waypoints);
                for (int i = 0; i < points.Count; i++)
                {
                    float[] from = points[i], to = points[(i + 1) % points.Count];
                    for (int s = 0; s <= 100; s++)
                    {
                        float x = from[0] + (to[0] - from[0]) * s / 100f, z = from[1] + (to[1] - from[1]) * s / 100f;
                        if (plan.RoomAt(x, z) == null && !InDoorway(plan, x, z) || Blocked(plan, x, z, Body, null))
                        {
                            problems.Add($"{g.Kind} at ({g.X}, {g.Z}) hits a wall or box near ({x:0.0}, {z:0.0})");
                            i = points.Count;
                            break;
                        }
                    }
                }
            }
        }

        private static bool InDoorway(LevelPlan plan, float x, float z)
        {
            return plan.RoomAt(x + 0.05f, z + 0.05f) != null || plan.RoomAt(x - 0.05f, z - 0.05f) != null;
        }

        /// <summary>Walls, boxes and any locked door whose colour is not in <paramref name="keys"/>.</summary>
        private static bool Blocked(LevelPlan plan, float x, float z, float radius, HashSet<string> keys)
        {
            foreach (LevelPlan.Wall w in plan.Walls)
            {
                if (x > w.X0 - radius && x < w.X1 + radius && z > w.Z0 - radius && z < w.Z1 + radius) return true;
            }
            foreach (LevelPlan.Box b in plan.Boxes)
            {
                if (Math.Abs(x - b.X) < b.SizeX * 0.5f + radius && Math.Abs(z - b.Z) < b.SizeZ * 0.5f + radius) return true;
            }
            foreach (LevelPlan.LockedDoorway d in plan.LockedDoors)
            {
                if ((keys == null || !keys.Contains(d.Colour))
                    && x > d.X0 - radius && x < d.X1 + radius && z > d.Z0 - radius && z < d.Z1 + radius) return true;
            }
            return false;
        }

        // Flood from the spawn, picking up keys as they are reached, until nothing new opens.
        private static void CheckReachable(LevelPlan plan, List<string> problems)
        {
            var keys = new HashSet<string>();
            HashSet<long> seen;
            while (true)
            {
                seen = Flood(plan, keys);
                int before = keys.Count;
                foreach (LevelPlan.Item key in plan.Keys)
                {
                    if (Near(seen, key.X, key.Z)) keys.Add(key.Colour);
                }
                if (keys.Count == before) break;
            }

            foreach (LevelPlan.Guard g in plan.Guards) Require(seen, g.X, g.Z, g.Kind.ToString(), problems);
            foreach (LevelPlan.Item k in plan.Keys) Require(seen, k.X, k.Z, k.Colour + " key", problems);
            foreach (LevelPlan.Item c in plan.Coins) Require(seen, c.X, c.Z, "coin", problems);
            foreach (LevelPlan.Item h in plan.HidingSpots) Require(seen, h.X, h.Z, "hiding spot", problems);
            foreach (LevelPlan.Item s in plan.Switches)
            {
                Require(seen, s.X, s.Z, "switch", problems);
                if (!plan.Turrets.Exists(t => t.Id == s.Colour)) problems.Add($"switch {s.Colour} has no turret");
            }
            foreach (LevelPlan.Turret t in plan.Turrets)
            {
                if (plan.RoomAt(t.X, t.Z) == null) problems.Add($"turret at ({t.X}, {t.Z}) is outside the rooms");
                if (t.Id != null && !plan.Switches.Exists(s => s.Colour == t.Id)) problems.Add($"turret {t.Id} has no switch");
            }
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

        private static HashSet<long> Flood(LevelPlan plan, HashSet<string> keys)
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
                    if (x <= minX || x >= maxX || z <= minZ || z >= maxZ || seen.Contains(Id(i, j)) || Blocked(plan, x, z, Body, keys)) continue;
                    seen.Add(Id(i, j));
                    queue.Enqueue(new[] { i, j });
                }
            }
            return seen;
        }

        private static void CheckSpawnUnseen(LevelPlan plan, List<string> problems)
        {
            foreach (LevelPlan.Guard g in plan.Guards)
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

                LevelPlan.Vision(g.Kind, out float range, out float half);
                if (g.Kind == LevelPlan.GuardKind.Sniper && g.Headings.Count == 0) half += LevelPlan.SniperSweep;
                foreach (float[] p in poses)
                {
                    if (Sees(plan, p[0], p[1], p[2], range, half))
                    {
                        problems.Add($"{g.Kind} at ({g.X}, {g.Z}) can see the spawn point");
                        break;
                    }
                }
            }

            foreach (LevelPlan.Turret t in plan.Turrets)
            {
                if (Sees(plan, t.X, t.Z, t.Yaw, LevelPlan.TurretRange, LevelPlan.TurretHalfAngle + LevelPlan.TurretSweep))
                {
                    problems.Add($"turret at ({t.X}, {t.Z}) can see the spawn point");
                }
            }
        }

        private static bool Sees(LevelPlan plan, float x, float z, float yaw, float range, float half)
        {
            double dx = plan.SpawnX - x, dz = plan.SpawnZ - z, distance = Math.Sqrt(dx * dx + dz * dz);
            double off = Math.Abs(Math.IEEERemainder(Math.Atan2(dx, dz) * 180.0 / Math.PI - yaw, 360.0));
            return distance <= range && off <= half && LineOfSight(plan, x, z, plan.SpawnX, plan.SpawnZ);
        }

        private static bool LineOfSight(LevelPlan plan, float ax, float az, float bx, float bz)
        {
            for (int s = 1; s < 200; s++)
            {
                float x = ax + (bx - ax) * s / 200f, z = az + (bz - az) * s / 200f;
                foreach (LevelPlan.Wall w in plan.Walls)
                {
                    if (!w.Glass && x > w.X0 && x < w.X1 && z > w.Z0 && z < w.Z1) return false;
                }
                foreach (LevelPlan.Box b in plan.Boxes)
                {
                    if (Math.Abs(x - b.X) < b.SizeX * 0.5f && Math.Abs(z - b.Z) < b.SizeZ * 0.5f) return false;
                }
            }
            return true;
        }

        /// <summary>A text picture of the plan, north at the top, one character per half metre.</summary>
        public static string Map(LevelPlan plan)
        {
            plan.Bounds(out float minX, out float maxX, out float minZ, out float maxZ);
            var map = new StringBuilder();
            for (float z = maxZ; z >= minZ; z -= 1f)
            {
                for (float x = minX; x <= maxX; x += 0.5f)
                {
                    char c = plan.RoomAt(x, z) != null ? '.' : ' ';
                    foreach (LevelPlan.Wall w in plan.Walls)
                    {
                        if (x >= w.X0 && x <= w.X1 && z >= w.Z0 && z <= w.Z1) c = w.Glass ? ':' : '#';
                    }
                    foreach (LevelPlan.Box b in plan.Boxes)
                    {
                        if (Math.Abs(x - b.X) <= b.SizeX * 0.5f && Math.Abs(z - b.Z) <= 0.5f) c = 'o';
                    }
                    foreach (LevelPlan.Guard g in plan.Guards)
                    {
                        if (Math.Abs(x - g.X) < 0.3f && Math.Abs(z - g.Z) < 0.6f) c = g.IsBoss ? 'B' : "SGH??NWJMP"[(int)g.Kind];
                    }
                    map.Append(c);
                }
                map.Append('\n');
            }
            return map.ToString();
        }
    }
}
