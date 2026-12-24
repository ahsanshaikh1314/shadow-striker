using System;
using System.Collections.Generic;
using System.Globalization;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// A level as a floor plan: rectangular rooms, the doors between them and what stands inside.
    /// Walls are worked out from the rooms, so a building can be any shape.
    /// Deliberately free of UnityEngine so it can also be checked outside the editor.
    /// </summary>
    public sealed class LevelPlan
    {
        public const float WallThickness = 0.5f;
        public const float InteriorHeight = 1.5f;
        public const float SouthExteriorHeight = 0.8f; // low so the angled camera sees over it
        public const float ExteriorHeight = 2.5f;

        public enum GuardKind { Sentinel, Gunner, Hunter, SentinelBoss, GunnerBoss, Sniper, Lookout, Ninja, Bomber, Spitter }

        public sealed class Room { public string Name; public float X0, X1, Z0, Z1; }
        public sealed class Door { public string A, B, Colour; public float At, Width; }
        public sealed class Wall { public float X0, X1, Z0, Z1, Height; public bool Glass; }
        public sealed class LockedDoorway { public string Colour; public float X0, X1, Z0, Z1; }
        public sealed class Box { public float X, Z, SizeX, SizeZ; }
        public sealed class Item { public float X, Z; public string Colour; }
        public sealed class Turret { public float X, Z, Yaw; public string Id; }
        public sealed class Laser { public float X, Z, Length, Period, Phase; public bool Sweeps; }

        public sealed class Guard
        {
            public GuardKind Kind;
            public float X, Z, Yaw;
            public int Hits = 1;
            public readonly List<float> Headings = new List<float>(); // offsets from Yaw; empty = never turns
            public readonly List<float[]> Waypoints = new List<float[]>();
            public bool IsBoss => Kind == GuardKind.SentinelBoss || Kind == GuardKind.GunnerBoss;
        }

        public int Number;
        public string Title = string.Empty;
        public string Hint = string.Empty;
        public float SpawnX, SpawnZ = 2f;

        public readonly List<Room> Rooms = new List<Room>();
        public readonly List<Door> Doors = new List<Door>();
        public readonly List<Box> Boxes = new List<Box>();
        public readonly List<Guard> Guards = new List<Guard>();
        public readonly List<Laser> Lasers = new List<Laser>();
        public readonly List<Item> HidingSpots = new List<Item>();
        public readonly List<Item> Keys = new List<Item>();
        public readonly List<Item> Coins = new List<Item>();
        public readonly List<Turret> Turrets = new List<Turret>();
        public readonly List<Item> Switches = new List<Item>(); // Colour holds the turret id
        public readonly List<Wall> Walls = new List<Wall>();
        public readonly List<LockedDoorway> LockedDoors = new List<LockedDoorway>();

        private readonly HashSet<string> _glassSides = new HashSet<string>();

        /// <summary>Sight range and half-angle in degrees, shared with the prefabs' settings.</summary>
        public static void Vision(GuardKind kind, out float range, out float halfAngle)
        {
            switch (kind)
            {
                case GuardKind.Sniper: range = 10.4f; halfAngle = 9f; break;
                case GuardKind.Lookout: range = 3.6f; halfAngle = 63f; break;
                case GuardKind.Ninja: range = 4.8f; halfAngle = 45f; break;
                case GuardKind.Bomber: range = 6.4f; halfAngle = 40.5f; break;
                case GuardKind.Spitter: range = 6.4f; halfAngle = 27f; break;
                case GuardKind.Hunter: range = 5.6f; halfAngle = 31.5f; break;
                case GuardKind.SentinelBoss:
                case GuardKind.GunnerBoss: range = 8.5f; halfAngle = 40f; break;
                default: range = 6.4f; halfAngle = 31.5f; break; // Warden and Gunner
            }
        }

        public const float TurretRange = 6.5f;
        public const float TurretHalfAngle = 22f;
        public const float TurretSweep = 45f;
        public const float SniperSweep = 35f;

        /// <summary>The boss room, which every plan names "vault".</summary>
        public Room Vault => FindRoom("vault");

        public Room FindRoom(string name) => Rooms.Find(r => r.Name == name);

        public Room RoomAt(float x, float z) => Rooms.Find(r => x > r.X0 && x < r.X1 && z > r.Z0 && z < r.Z1);

        public void Bounds(out float minX, out float maxX, out float minZ, out float maxZ)
        {
            minX = minZ = float.MaxValue;
            maxX = maxZ = float.MinValue;
            foreach (Room r in Rooms)
            {
                minX = Math.Min(minX, r.X0);
                maxX = Math.Max(maxX, r.X1);
                minZ = Math.Min(minZ, r.Z0);
                maxZ = Math.Max(maxZ, r.Z1);
            }
        }

        /// <summary>
        /// Reads the plan notation, one item per line (metres, north is +z):
        /// room name x0 x1 z0 z1 / door a b at [width] [colour] / glass room N|S|E|W /
        /// box x z [sizeX sizeZ] / look KIND x z N/E/.. / walk KIND x z x z .. / laser x z length /
        /// sweep x z period phase / hide x z / key x z colour / coin x z / spawn x z / title .. / hint ..
        /// turret x z facing [id] / switch x z id. look and walk may end in hp2 (armoured).
        /// KIND is S (warden), G (gunner), H (hunter), N (sniper), W (lookout), J (ninja), M (bomber),
        /// P (spitter), SB (warden boss) or B (gunner boss).
        /// </summary>
        public static LevelPlan Parse(int number, string text)
        {
            var plan = new LevelPlan { Number = number };
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                string[] a = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                int hits = 1;
                if ((a[0] == "look" || a[0] == "walk") && a[a.Length - 1].StartsWith("hp"))
                {
                    hits = (int)F(a[a.Length - 1].Substring(2));
                    Array.Resize(ref a, a.Length - 1);
                }
                switch (a[0])
                {
                    case "title": plan.Title = line.Substring(6).Trim(); break;
                    case "hint": plan.Hint = line.Substring(5).Trim(); break;
                    case "spawn": plan.SpawnX = F(a[1]); plan.SpawnZ = F(a[2]); break;
                    case "room": plan.Rooms.Add(new Room { Name = a[1], X0 = F(a[2]), X1 = F(a[3]), Z0 = F(a[4]), Z1 = F(a[5]) }); break;
                    case "door":
                        var door = new Door { A = a[1], B = a[2], At = F(a[3]), Width = 2f };
                        for (int i = 4; i < a.Length; i++)
                        {
                            if (char.IsDigit(a[i][0])) door.Width = F(a[i]);
                            else door.Colour = a[i];
                        }
                        plan.Doors.Add(door);
                        break;
                    case "glass": plan._glassSides.Add(a[1] + " " + a[2]); break;
                    case "box":
                        plan.Boxes.Add(new Box { X = F(a[1]), Z = F(a[2]), SizeX = a.Length > 3 ? F(a[3]) : 1.2f, SizeZ = a.Length > 4 ? F(a[4]) : 1.2f });
                        break;
                    case "look":
                        var lookout = new Guard { Kind = Kind(a[1]), X = F(a[2]), Z = F(a[3]), Hits = hits };
                        string[] facings = a[4].Split('/');
                        lookout.Yaw = Yaw(facings[0]);
                        if (facings.Length > 1)
                        {
                            foreach (string facing in facings) lookout.Headings.Add(Yaw(facing) - lookout.Yaw);
                        }
                        plan.Guards.Add(lookout);
                        break;
                    case "walk":
                        var walker = new Guard { Kind = Kind(a[1]), X = F(a[2]), Z = F(a[3]), Hits = hits };
                        for (int i = 2; i + 1 < a.Length; i += 2) walker.Waypoints.Add(new[] { F(a[i]), F(a[i + 1]) });
                        float dx = walker.Waypoints[1][0] - walker.X, dz = walker.Waypoints[1][1] - walker.Z;
                        walker.Yaw = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
                        plan.Guards.Add(walker);
                        break;
                    case "laser": plan.Lasers.Add(new Laser { X = F(a[1]), Z = F(a[2]), Length = F(a[3]) }); break;
                    case "sweep": plan.Lasers.Add(new Laser { X = F(a[1]), Z = F(a[2]), Length = 2.6f, Period = F(a[3]), Phase = F(a[4]), Sweeps = true }); break;
                    case "hide": plan.HidingSpots.Add(new Item { X = F(a[1]), Z = F(a[2]) }); break;
                    case "key": plan.Keys.Add(new Item { X = F(a[1]), Z = F(a[2]), Colour = a[3] }); break;
                    case "turret": plan.Turrets.Add(new Turret { X = F(a[1]), Z = F(a[2]), Yaw = Yaw(a[3]), Id = a.Length > 4 ? a[4] : null }); break;
                    case "switch": plan.Switches.Add(new Item { X = F(a[1]), Z = F(a[2]), Colour = a[3] }); break;
                    case "coin": plan.Coins.Add(new Item { X = F(a[1]), Z = F(a[2]) }); break;
                    default: throw new FormatException($"Level {number}: unknown line '{line}'");
                }
            }

            plan.BuildWalls();
            return plan;
        }

        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        private static float Yaw(string facing)
        {
            switch (facing)
            {
                case "N": return 0f;
                case "E": return 90f;
                case "S": return 180f;
                case "W": return 270f;
                default: throw new FormatException("Unknown facing " + facing);
            }
        }

        private static GuardKind Kind(string s)
        {
            switch (s)
            {
                case "S": return GuardKind.Sentinel;
                case "G": return GuardKind.Gunner;
                case "H": return GuardKind.Hunter;
                case "SB": return GuardKind.SentinelBoss;
                case "B": return GuardKind.GunnerBoss;
                case "N": return GuardKind.Sniper;
                case "W": return GuardKind.Lookout;
                case "J": return GuardKind.Ninja;
                case "M": return GuardKind.Bomber;
                case "P": return GuardKind.Spitter;
                default: throw new FormatException("Unknown guard kind " + s);
            }
        }

        private void BuildWalls()
        {
            BuildLines(horizontal: true);
            BuildLines(horizontal: false);
        }

        // Walks every line that carries a room edge and puts a wall wherever its two sides differ.
        private void BuildLines(bool horizontal)
        {
            var lines = new SortedSet<float>();
            foreach (Room r in Rooms)
            {
                lines.Add(horizontal ? r.Z0 : r.X0);
                lines.Add(horizontal ? r.Z1 : r.X1);
            }

            foreach (float line in lines)
            {
                var cuts = new SortedSet<float>();
                foreach (Room r in Rooms)
                {
                    float lo = horizontal ? r.Z0 : r.X0, hi = horizontal ? r.Z1 : r.X1;
                    if (lo != line && hi != line) continue;
                    cuts.Add(horizontal ? r.X0 : r.Z0);
                    cuts.Add(horizontal ? r.X1 : r.Z1);
                }
                foreach (Door d in Doors)
                {
                    cuts.Add(d.At - d.Width * 0.5f);
                    cuts.Add(d.At + d.Width * 0.5f);
                }

                var points = new List<float>(cuts);
                var pieces = new List<Wall>(); // X0/X1 hold the run along the line while collecting
                var gaps = new HashSet<float>();
                var opened = new HashSet<Door>();
                for (int i = 0; i + 1 < points.Count; i++)
                {
                    float from = points[i], to = points[i + 1], mid = (from + to) * 0.5f;
                    Room low = horizontal ? RoomAt(mid, line - 0.01f) : RoomAt(line - 0.01f, mid);
                    Room high = horizontal ? RoomAt(mid, line + 0.01f) : RoomAt(line + 0.01f, mid);
                    if (low == high) continue;

                    Door door = DoorBetween(low, high, mid);
                    if (door != null)
                    {
                        gaps.Add(from);
                        gaps.Add(to);
                        if (door.Colour != null && opened.Add(door)) AddLockedDoor(door, line, horizontal);
                        continue;
                    }

                    bool glass = IsGlass(low, horizontal ? "N" : "E") || IsGlass(high, horizontal ? "S" : "W");
                    float height = glass || (low != null && high != null) ? InteriorHeight
                        : horizontal && low == null ? SouthExteriorHeight
                        : ExteriorHeight;

                    Wall last = pieces.Count > 0 ? pieces[pieces.Count - 1] : null;
                    if (last != null && last.X1 == from && last.Height == height && last.Glass == glass)
                    {
                        last.X1 = to;
                    }
                    else
                    {
                        pieces.Add(new Wall { X0 = from, X1 = to, Height = height, Glass = glass });
                    }
                }

                const float half = WallThickness * 0.5f;
                foreach (Wall p in pieces)
                {
                    // Overlap the ends to close corners, but never narrow a doorway.
                    float from = gaps.Contains(p.X0) ? p.X0 : p.X0 - half;
                    float to = gaps.Contains(p.X1) ? p.X1 : p.X1 + half;
                    Walls.Add(horizontal
                        ? new Wall { X0 = from, X1 = to, Z0 = line - half, Z1 = line + half, Height = p.Height, Glass = p.Glass }
                        : new Wall { X0 = line - half, X1 = line + half, Z0 = from, Z1 = to, Height = p.Height, Glass = p.Glass });
                }
            }
        }

        private void AddLockedDoor(Door d, float line, bool horizontal)
        {
            const float half = WallThickness * 0.5f;
            float from = d.At - d.Width * 0.5f, to = d.At + d.Width * 0.5f;
            LockedDoors.Add(horizontal
                ? new LockedDoorway { Colour = d.Colour, X0 = from, X1 = to, Z0 = line - half, Z1 = line + half }
                : new LockedDoorway { Colour = d.Colour, X0 = line - half, X1 = line + half, Z0 = from, Z1 = to });
        }

        private Door DoorBetween(Room a, Room b, float along)
        {
            if (a == null || b == null) return null;
            return Doors.Find(d => ((d.A == a.Name && d.B == b.Name) || (d.A == b.Name && d.B == a.Name))
                && Math.Abs(along - d.At) < d.Width * 0.5f);
        }

        private bool IsGlass(Room room, string side) => room != null && _glassSides.Contains(room.Name + " " + side);
    }
}
