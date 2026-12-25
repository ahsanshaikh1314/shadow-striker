using System;
using System.Collections.Generic;
using System.Globalization;
using ShadowStrike.Endless;
using ShadowStrike.Guards;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// A level, or one endless room, as a floor plan: rectangular rooms, the doors between them and what
    /// stands inside. Walls are worked out from the rooms, so a building can be any shape.
    /// Deliberately free of UnityEngine so it can also be checked outside the editor.
    /// </summary>
    public sealed class LevelPlan
    {
        public const float WallThickness = 0.5f;
        public const float InteriorHeight = 1.5f;
        public const float SouthExteriorHeight = 0.8f; // low so the angled camera sees over it
        public const float ExteriorHeight = 2.5f;

        public const float PorchLength = 3f;  // the passage every endless room begins with
        public const float PassageWidth = 2.5f; // and the gateway it ends with

        public sealed class Room { public string Name; public float X0, X1, Z0, Z1; }
        public sealed class Door { public string A, B, Colour; public float At, Width; }
        public sealed class Wall { public float X0, X1, Z0, Z1, Height; public bool Glass; public string GlassSlot; }
        public sealed class LockedDoorway { public string Colour; public float X0, X1, Z0, Z1; }
        public sealed class Box { public float X, Z, SizeX, SizeZ; }
        public sealed class Item { public float X, Z; public string Colour; }
        public sealed class Turret { public float X, Z, Yaw; public string Id; }
        public sealed class Laser { public float X, Z, Length, Period, Phase; public bool Sweeps; }
        public sealed class Area { public float X, Z, SizeX, SizeZ, Period, Phase; }
        public sealed class Lane { public string Room; public int Seal; public readonly List<RewardType> Rewards = new List<RewardType>(); }

        /// <summary>A danger that endless mode may switch on, depending on the zone.</summary>
        public sealed class HazardSlot
        {
            public HazardType Type;
            public Laser Beam;
            public Turret Gun;
            public Area Pool;
            public string Side; // room and side whose wall turns to glass
        }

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
        public readonly List<Area> Pools = new List<Area>();
        public readonly List<Area> Plates = new List<Area>(); // floor that lightning strikes again and again

        // Endless rooms only.
        public string Id;
        public string Shape;
        public RoomKind Kind;
        public int MinZone = 1;
        public float In, Out, Length;
        public int Seal;
        public float Par = 10f;
        public Item Lever;
        public Item Altar;
        public string Boss; // which fight a boss room holds
        public readonly List<Item> Pads = new List<Item>();
        public readonly List<Item> Bells = new List<Item>();
        public readonly List<RoomSlot> Slots = new List<RoomSlot>();
        public readonly List<HazardSlot> HazardSlots = new List<HazardSlot>();
        public readonly List<Lane> Lanes = new List<Lane>();
        public bool IsEndless => Id != null;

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
                case GuardKind.Spitter:
                case GuardKind.Gatling:
                case GuardKind.Demolisher: range = 6.4f; halfAngle = 27f; break;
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
        /// pool x z sizeX sizeZ (poison) / plate x z sizeX sizeZ period phase (struck by lightning).
        /// KIND is S (warden), G (gunner), H (hunter), N (sniper), W (lookout), J (ninja), M (bomber),
        /// P (spitter), SB (warden boss) or B (gunner boss).
        ///
        /// Endless rooms also have: kind opener|stealth|fork|gauntlet|elite|shrine|boss / shape word /
        /// zone n (first zone it appears in) / in x (entrance on the south edge, where a porch is added) /
        /// out x (gate on the north edge) / seal n (kills that open the gate) / lever x z (opens it too) /
        /// par seconds (best unseen time, from the route check) / lane room kills reward/reward (one side of
        /// a fork) / altar x z (middle of a shrine's three offerings) /
        /// slot walk|post|range|elite x z .. [KINDS] (filled at run time, facings as in look) /
        /// slot beam|sweep|turret|pool .. or slot glass room side (dangers some zones switch on) /
        /// boss shogun|twins|abbess|caller|puppeteer, with pad x z (where the Storm Caller blinks) and
        /// bell x z (the Abbess's bells).
        /// </summary>
        public static LevelPlan Parse(int number, string text, string endlessId = null)
        {
            var plan = new LevelPlan { Number = number, Id = endlessId };
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Split('#')[0].Trim();
                if (line.Length == 0)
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
                        var lookout = new Guard { Kind = KindOf(a[1]), X = F(a[2]), Z = F(a[3]), Hits = hits };
                        string[] facings = a[4].Split('/');
                        lookout.Yaw = Yaw(facings[0]);
                        if (facings.Length > 1)
                        {
                            foreach (string facing in facings) lookout.Headings.Add(Yaw(facing) - lookout.Yaw);
                        }
                        plan.Guards.Add(lookout);
                        break;
                    case "walk":
                        var walker = new Guard { Kind = KindOf(a[1]), X = F(a[2]), Z = F(a[3]), Hits = hits };
                        for (int i = 2; i + 1 < a.Length; i += 2) walker.Waypoints.Add(new[] { F(a[i]), F(a[i + 1]) });
                        float dx = walker.Waypoints[1][0] - walker.X, dz = walker.Waypoints[1][1] - walker.Z;
                        walker.Yaw = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
                        plan.Guards.Add(walker);
                        break;
                    case "laser": plan.Lasers.Add(Beam(a, 1)); break;
                    case "sweep": plan.Lasers.Add(Sweeper(a, 1)); break;
                    case "hide": plan.HidingSpots.Add(new Item { X = F(a[1]), Z = F(a[2]) }); break;
                    case "key": plan.Keys.Add(new Item { X = F(a[1]), Z = F(a[2]), Colour = a[3] }); break;
                    case "turret": plan.Turrets.Add(Gun(a, 1)); break;
                    case "switch": plan.Switches.Add(new Item { X = F(a[1]), Z = F(a[2]), Colour = a[3] }); break;
                    case "coin": plan.Coins.Add(new Item { X = F(a[1]), Z = F(a[2]) }); break;
                    case "pool": plan.Pools.Add(Patch(a, 1)); break;
                    case "plate": plan.Plates.Add(Patch(a, 1)); break;
                    case "kind": plan.Kind = (RoomKind)Enum.Parse(typeof(RoomKind), a[1], true); break;
                    case "shape": plan.Shape = a[1]; break;
                    case "zone": plan.MinZone = (int)F(a[1]); break;
                    case "in": plan.In = F(a[1]); break;
                    case "out": plan.Out = F(a[1]); break;
                    case "seal": plan.Seal = (int)F(a[1]); break;
                    case "par": plan.Par = F(a[1]); break;
                    case "boss": plan.Boss = a[1]; break;
                    case "pad": plan.Pads.Add(new Item { X = F(a[1]), Z = F(a[2]) }); break;
                    case "bell": plan.Bells.Add(new Item { X = F(a[1]), Z = F(a[2]) }); break;
                    case "lever": plan.Lever = new Item { X = F(a[1]), Z = F(a[2]) }; break;
                    case "altar": plan.Altar = new Item { X = F(a[1]), Z = F(a[2]) }; break;
                    case "lane":
                        var lane = new Lane { Room = a[1], Seal = (int)F(a[2]) };
                        foreach (string reward in a[3].Split('/')) lane.Rewards.Add((RewardType)Enum.Parse(typeof(RewardType), reward, true));
                        plan.Lanes.Add(lane);
                        break;
                    case "slot": plan.AddSlot(a); break;
                    default: throw new FormatException($"Level {number}{endlessId}: unknown line '{line}'");
                }
            }

            if (plan.IsEndless) plan.AddPorch();
            plan.BuildWalls();
            return plan;
        }

        private static Laser Beam(string[] a, int i) => new Laser { X = F(a[i]), Z = F(a[i + 1]), Length = F(a[i + 2]) };
        private static Laser Sweeper(string[] a, int i) =>
            new Laser { X = F(a[i]), Z = F(a[i + 1]), Length = 2.6f, Period = F(a[i + 2]), Phase = F(a[i + 3]), Sweeps = true };
        private static Turret Gun(string[] a, int i) =>
            new Turret { X = F(a[i]), Z = F(a[i + 1]), Yaw = Yaw(a[i + 2]), Id = a.Length > i + 3 ? a[i + 3] : null };
        private static Area Patch(string[] a, int i) => new Area
        {
            X = F(a[i]), Z = F(a[i + 1]), SizeX = F(a[i + 2]), SizeZ = F(a[i + 3]),
            Period = a.Length > i + 4 ? F(a[i + 4]) : 0f, Phase = a.Length > i + 5 ? F(a[i + 5]) : 0f
        };

        private void AddSlot(string[] a)
        {
            switch (a[1])
            {
                case "beam": HazardSlots.Add(new HazardSlot { Type = HazardType.Beam, Beam = Beam(a, 2) }); return;
                case "sweep": HazardSlots.Add(new HazardSlot { Type = HazardType.Sweep, Beam = Sweeper(a, 2) }); return;
                case "turret": HazardSlots.Add(new HazardSlot { Type = HazardType.Turret, Gun = Gun(a, 2) }); return;
                case "pool": HazardSlots.Add(new HazardSlot { Type = HazardType.Pool, Pool = Patch(a, 2) }); return;
                case "glass": HazardSlots.Add(new HazardSlot { Type = HazardType.Glass, Side = a[2] + " " + a[3] }); return;
            }

            var slot = new RoomSlot { type = (SlotType)Enum.Parse(typeof(SlotType), a[1], true) };
            var numbers = new List<float>();
            var facings = new List<float>();
            for (int i = 2; i < a.Length; i++)
            {
                if (char.IsDigit(a[i][0]) || a[i][0] == '-') numbers.Add(F(a[i]));
                else if (slot.type != SlotType.Walk && facings.Count == 0)
                {
                    foreach (string facing in a[i].Split('/')) facings.Add(Yaw(facing));
                }
                else slot.kinds = a[i];
            }
            slot.route = numbers.ToArray();
            slot.facings = facings.ToArray();
            Slots.Add(slot);
        }

        // Every endless room begins with a short passage, so nothing in it can see out of its entrance,
        // and is measured from the passage's south end.
        private void AddPorch()
        {
            Bounds(out _, out _, out _, out float north);
            Length = north + PorchLength;
            Room first = RoomAt(In, 0.01f) ?? throw new FormatException($"{Id}: nothing to enter at {In}");
            Shift(PorchLength);
            Rooms.Add(new Room { Name = "porch", X0 = In - 1.5f, X1 = In + 1.5f, Z0 = 0f, Z1 = PorchLength });
            Doors.Add(new Door { A = "porch", B = first.Name, At = In, Width = PassageWidth });
            SpawnX = In;
            SpawnZ = 1f;
            foreach (RoomSlot slot in Slots)
            {
                string home = RoomAt(slot.route[0], slot.route[1])?.Name;
                slot.lane = Math.Max(0, Lanes.FindIndex(l => l.Room == home));
            }
        }

        // Doors in walls that run north are placed by z, so which way a door faces matters here.
        private void Shift(float by)
        {
            foreach (Door d in Doors)
            {
                Room a = FindRoom(d.A), b = FindRoom(d.B);
                if (a != null && b != null && (a.X1 == b.X0 || b.X1 == a.X0) && a.Z0 < b.Z1 && b.Z0 < a.Z1) d.At += by;
            }
            foreach (Room r in Rooms) { r.Z0 += by; r.Z1 += by; }
            foreach (Box b in Boxes) b.Z += by;
            foreach (Laser l in Lasers) l.Z += by;
            foreach (Turret t in Turrets) t.Z += by;
            foreach (Area p in Pools) p.Z += by;
            foreach (Area p in Plates) p.Z += by;
            foreach (List<Item> items in new[] { HidingSpots, Keys, Coins, Switches, Pads, Bells }) foreach (Item i in items) i.Z += by;
            foreach (Guard g in Guards)
            {
                g.Z += by;
                foreach (float[] point in g.Waypoints) point[1] += by;
            }
            foreach (RoomSlot s in Slots) for (int i = 1; i < s.route.Length; i += 2) s.route[i] += by;
            foreach (HazardSlot h in HazardSlots)
            {
                if (h.Beam != null) h.Beam.Z += by;
                if (h.Gun != null) h.Gun.Z += by;
                if (h.Pool != null) h.Pool.Z += by;
            }
            if (Lever != null) Lever.Z += by;
            if (Altar != null) Altar.Z += by;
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

        private static GuardKind KindOf(string s)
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
                if (IsEndless && horizontal)
                {
                    cuts.Add(Out - PassageWidth * 0.5f);
                    cuts.Add(Out + PassageWidth * 0.5f);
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
                    if (IsEndless && horizontal && IsWayInOrOut(low, high, mid))
                    {
                        gaps.Add(from);
                        gaps.Add(to);
                        continue;
                    }

                    Door door = DoorBetween(low, high, mid);
                    if (door != null)
                    {
                        gaps.Add(from);
                        gaps.Add(to);
                        if (door.Colour != null && opened.Add(door)) AddLockedDoor(door, line, horizontal);
                        continue;
                    }

                    bool glass = IsGlass(low, horizontal ? "N" : "E") || IsGlass(high, horizontal ? "S" : "W");
                    string slot = GlassSlotAt(low, horizontal ? "N" : "E") ?? GlassSlotAt(high, horizontal ? "S" : "W");
                    // Another endless room follows to the north, so those walls stay low enough to look over.
                    float height = glass || (low != null && high != null) ? InteriorHeight
                        : horizontal && low == null ? SouthExteriorHeight
                        : horizontal && IsEndless ? InteriorHeight
                        : ExteriorHeight;

                    Wall last = pieces.Count > 0 ? pieces[pieces.Count - 1] : null;
                    if (last != null && last.X1 == from && last.Height == height && last.Glass == glass && last.GlassSlot == slot)
                    {
                        last.X1 = to;
                    }
                    else
                    {
                        pieces.Add(new Wall { X0 = from, X1 = to, Height = height, Glass = glass, GlassSlot = slot });
                    }
                }

                const float half = WallThickness * 0.5f;
                foreach (Wall p in pieces)
                {
                    // Overlap the ends to close corners, but never narrow a doorway.
                    float from = gaps.Contains(p.X0) ? p.X0 : p.X0 - half;
                    float to = gaps.Contains(p.X1) ? p.X1 : p.X1 + half;
                    Walls.Add(horizontal
                        ? new Wall { X0 = from, X1 = to, Z0 = line - half, Z1 = line + half, Height = p.Height, Glass = p.Glass, GlassSlot = p.GlassSlot }
                        : new Wall { X0 = line - half, X1 = line + half, Z0 = from, Z1 = to, Height = p.Height, Glass = p.Glass, GlassSlot = p.GlassSlot });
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

        private string GlassSlotAt(Room room, string side) =>
            room == null ? null : HazardSlots.Find(h => h.Side == room.Name + " " + side)?.Side;

        // The porch is open to the room before; the gate stands in the gap at the far end.
        private bool IsWayInOrOut(Room low, Room high, float x) =>
            (low == null && high.Name == "porch")
            || (high == null && low.Z1 == Length && Math.Abs(x - Out) < PassageWidth * 0.5f);
    }
}
