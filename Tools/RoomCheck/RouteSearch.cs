using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ShadowStrike.Editor;
using ShadowStrike.Endless;
using ShadowStrike.Guards;

namespace ShadowStrike.Tools;

/// <summary>
/// Finds the quickest way through one filled room without being seen or hurt, breaking its seal on the
/// way. Until they notice someone, guards, turrets and beams keep strict time, so every moment can be
/// worked out ahead: the search spreads over the floor one step at a time, once for each set of guards
/// already down. It knows nothing of bodies, second strikes or being chased.
/// </summary>
internal sealed class RouteSearch
{
    private const float Step = 0.2f;         // seconds between moves
    private const float Tick = 0.02f;        // seconds between the guards' own movements
    private const int TicksPerPose = 5;      // poses are kept every 0.1 s
    private const float Cell = 0.4f;
    private const float Body = 0.4f;         // the player's radius
    private const float Wall = 0.38f;        // how near a wall's edge the player's middle may come
    private const byte Sees = 1, Touches = 2, CanStrike = 4;

    public sealed class Result
    {
        public float Seconds = -1f;
        public string Problem = string.Empty;
        public List<Vector2> Path;           // one point for each step
        public bool Found => Seconds >= 0f;
    }

    private sealed class Watcher
    {
        public GuardOrder Order;
        public float Range, HalfAngle;
        public float[] X, Z, Yaw;
        public int Switch = -1;              // the bit that turns a turret off
    }

    private readonly record struct Box(float X0, float X1, float Z0, float Z1);

    private readonly LevelPlan _plan;
    private readonly int _columns, _cells, _steps;
    private readonly float _minX, _minZ, _offset, _patrolSpeed;
    private readonly bool[] _free, _hidden;
    private readonly List<Box> _solid = new(), _opaque = new();
    private readonly List<LevelPlan.Laser> _beams;
    private readonly List<Watcher> _guards = new(), _turrets = new();
    private readonly List<(bool[] Floor, int Bit)> _plates = new();
    private readonly int _owed, _mine, _leverBit = -1;
    private readonly Dictionary<(Watcher, int, int, int), byte[]> _views = new();

    /// <summary>Extra sight given to every guard, as a margin for human hands.</summary>
    public float ExtraRange = 0.3f, ExtraAngle = 3f;
    public bool KeepPath;

    /// <param name="offset">Seconds the guards have already been at it when the player arrives.</param>
    public RouteSearch(LevelPlan plan, IReadOnlyList<GuardOrder> orders, IReadOnlyCollection<int> hazards, int lane, float patrolSpeed, float offset, float limit = 60f)
    {
        _plan = plan;
        _offset = offset;
        _patrolSpeed = patrolSpeed;
        _steps = (int)(limit / Step);
        plan.Bounds(out _minX, out float maxX, out _minZ, out float maxZ);
        _columns = (int)((maxX - _minX) / Cell) + 1;
        _cells = _columns * ((int)((maxZ - _minZ) / Cell) + 1);
        _free = new bool[_cells];
        _hidden = new bool[_cells];

        List<LevelPlan.HazardSlot> on = hazards.Select(i => plan.HazardSlots[i]).ToList();
        foreach (LevelPlan.Wall wall in plan.Walls)
        {
            var box = new Box(wall.X0, wall.X1, wall.Z0, wall.Z1);
            _solid.Add(box);
            if (!wall.Glass && !on.Exists(h => h.Side != null && h.Side == wall.GlassSlot)) _opaque.Add(box);
        }
        foreach (LevelPlan.Box crate in plan.Boxes)
        {
            var box = new Box(crate.X - crate.SizeX / 2, crate.X + crate.SizeX / 2, crate.Z - crate.SizeZ / 2, crate.Z + crate.SizeZ / 2);
            _solid.Add(box);
            _opaque.Add(box);
        }
        _beams = plan.Lasers.Concat(on.Where(h => h.Beam != null).Select(h => h.Beam)).ToList();
        List<LevelPlan.Turret> guns = plan.Turrets.Concat(on.Where(h => h.Gun != null).Select(h => h.Gun)).ToList();
        List<LevelPlan.Area> pools = plan.Pools.Concat(on.Where(h => h.Pool != null).Select(h => h.Pool)).ToList();
        LevelPlan.Room shut = plan.Lanes.Count == 2 ? plan.FindRoom(plan.Lanes[1 - lane].Room) : null;
        for (int c = 0; c < _cells; c++) SurveyCell(c, shut, guns, pools);

        // The other side of a fork cannot be reached, but its guards may look in through glass.
        foreach (GuardOrder order in orders.OrderBy(o => o.Slot.lane == lane ? 0 : 1)) _guards.Add(FollowGuard(order));
        _mine = orders.Count(o => o.Slot.lane == lane);
        _owed = Math.Min(plan.Lanes.Count == 2 ? plan.Lanes[lane].Seal : plan.Seal, _mine);

        int bit = _guards.Count;
        if (plan.Lever != null) _plates.Add((Around(plan.Lever.X, plan.Lever.Z), _leverBit = bit++));
        foreach (LevelPlan.Turret gun in guns)
        {
            Watcher turret = FollowTurret(gun);
            if (gun.Id != null)
            {
                LevelPlan.Item plate = plan.Switches.First(s => s.Colour == gun.Id);
                _plates.Add((Around(plate.X, plate.Z), turret.Switch = bit++));
            }
            _turrets.Add(turret);
        }
    }

    private float X(int cell) => _minX + cell % _columns * Cell + 0.2f;
    private float Z(int cell) => _minZ + cell / _columns * Cell + 0.2f;

    private void SurveyCell(int c, LevelPlan.Room shut, List<LevelPlan.Turret> guns, List<LevelPlan.Area> pools)
    {
        float x = X(c), z = Z(c);
        LevelPlan.Room room = _plan.RoomAt(x, z);
        bool inside = room != null || _plan.RoomAt(x + 0.05f, z + 0.05f) != null || _plan.RoomAt(x - 0.05f, z - 0.05f) != null;
        _free[c] = inside && (room == null || room != shut)
            && !_solid.Exists(b => x > b.X0 - Wall && x < b.X1 + Wall && z > b.Z0 - Wall && z < b.Z1 + Wall)
            && !pools.Exists(p => Near(x, z, p.X, p.Z, p.SizeX / 2 + 0.25f, p.SizeZ / 2 + 0.25f))
            && !guns.Exists(g => Near(x, z, g.X, g.Z, 0.65f, 0.65f));
        _hidden[c] = _plan.HidingSpots.Exists(h => Near(x, z, h.X, h.Z, 0.65f + Body, 0.65f + Body));
    }

    private static bool Near(float x, float z, float atX, float atZ, float reachX, float reachZ) =>
        Math.Abs(x - atX) < reachX && Math.Abs(z - atZ) < reachZ;

    private bool[] Around(float x, float z)
    {
        var floor = new bool[_cells];
        for (int c = 0; c < _cells; c++) floor[c] = _free[c] && Near(X(c), Z(c), x, z, 0.5f, 0.5f);
        return floor;
    }

    // ------------------------------------------------------------------- where everyone is, and when

    private int Poses => _steps * 2 + 2;

    private Watcher Track(float range, float halfAngle) =>
        new() { Range = range, HalfAngle = halfAngle, X = new float[Poses], Z = new float[Poses], Yaw = new float[Poses] };

    // The same steps as GuardBase: walk, pause a second, face about to the right; or look round from a post.
    private Watcher FollowGuard(GuardOrder order)
    {
        LevelPlan.Vision(order.Kind, out float range, out float halfAngle);
        Watcher track = Track(range, halfAngle);
        track.Order = order;
        float[] route = order.Route(), turns = order.Headings();
        float x = route[0], z = route[1], yaw = order.Yaw(), home = yaw, pause = 0f, look = 1.6f;
        float lookSpeed = order.Kind == GuardKind.Sniper ? 25f : 90f;
        int next = 0, turn = 0;
        for (int i = -Ticks(_offset); i < Poses * TicksPerPose; i++)
        {
            Keep(track, i, x, z, yaw);
            if (order.Walks)
            {
                if (pause > 0f)
                {
                    pause -= Tick;
                    continue;
                }
                float dx = route[next * 2] - x, dz = route[next * 2 + 1] - z, distance = MathF.Sqrt(dx * dx + dz * dz);
                if (distance <= 0.15f)
                {
                    pause = 1f;
                    next = (next + 1) % (route.Length / 2);
                    continue;
                }
                float ahead = MathF.Atan2(dx, dz) * 180f / MathF.PI;
                yaw = Turn(yaw, Math.Abs(Between(yaw, ahead)) > 178f ? yaw + 178f : ahead, 360f * Tick);
                float facing = Math.Clamp((100f - Math.Abs(Between(yaw, ahead))) / 60f, 0f, 1f);
                float stride = Math.Min(distance, _patrolSpeed * facing * Tick);
                x += dx / distance * stride;
                z += dz / distance * stride;
            }
            else if (turns.Length > 0)
            {
                float target = home + turns[turn];
                if (Math.Abs(Between(yaw, target)) > 0.5f)
                {
                    yaw = Turn(yaw, target, lookSpeed * Tick);
                    continue;
                }
                look -= Tick;
                if (look > 0f) continue;
                turn = (turn + 1) % turns.Length;
                look = 1.6f;
            }
        }
        return track;
    }

    private Watcher FollowTurret(LevelPlan.Turret turret)
    {
        Watcher track = Track(LevelPlan.TurretRange, LevelPlan.TurretHalfAngle);
        float angle = 0f, direction = 1f, pause = 0f;
        for (int i = -Ticks(_offset); i < Poses * TicksPerPose; i++)
        {
            Keep(track, i, turret.X, turret.Z, turret.Yaw + angle);
            if (pause > 0f)
            {
                pause -= Tick;
                continue;
            }
            angle += direction * 40f * Tick;
            if (Math.Abs(angle) < LevelPlan.TurretSweep) continue;
            angle = Math.Sign(angle) * LevelPlan.TurretSweep;
            direction = -direction;
            pause = 0.8f;
        }
        return track;
    }

    private static int Ticks(float seconds) => (int)MathF.Round(seconds / Tick);

    private static void Keep(Watcher track, int tick, float x, float z, float yaw)
    {
        if (tick < 0 || tick % TicksPerPose != 0) return;
        track.X[tick / TicksPerPose] = x;
        track.Z[tick / TicksPerPose] = z;
        track.Yaw[tick / TicksPerPose] = yaw;
    }

    private static float Between(float from, float to) => (float)Math.IEEERemainder(to - from, 360.0);

    private static float Turn(float from, float to, float most)
    {
        float turn = Between(from, to);
        return Math.Abs(turn) <= most ? to : from + Math.Sign(turn) * most;
    }

    private static bool Clear(float ax, float az, float bx, float bz, List<Box> boxes)
    {
        float dx = bx - ax, dz = bz - az;
        if (Math.Abs(dx) < 1e-6f) dx = 1e-6f;
        if (Math.Abs(dz) < 1e-6f) dz = 1e-6f;
        foreach (Box b in boxes)
        {
            float x0 = (b.X0 - ax) / dx, x1 = (b.X1 - ax) / dx, z0 = (b.Z0 - az) / dz, z1 = (b.Z1 - az) / dz;
            float enter = Math.Max(Math.Min(x0, x1), Math.Min(z0, z1)), leave = Math.Min(Math.Max(x0, x1), Math.Max(z0, z1));
            if (leave >= enter && leave >= 0f && enter <= 1f) return false;
        }
        return true;
    }

    // For every cell: is it in sight, too close to stand, and near enough to strike from?
    private byte[] View(Watcher who, int pose)
    {
        float atX = who.X[pose], atZ = who.Z[pose], yaw = who.Yaw[pose];
        var key = (who, (int)MathF.Round(atX * 50f), (int)MathF.Round(atZ * 50f), (int)MathF.Round(yaw * 2f));
        if (_views.TryGetValue(key, out byte[] view)) return view;

        view = new byte[_cells];
        float range = who.Range + ExtraRange, narrowest = MathF.Cos((who.HalfAngle + ExtraAngle) * MathF.PI / 180f);
        float ahead = yaw * MathF.PI / 180f, forwardX = MathF.Sin(ahead), forwardZ = MathF.Cos(ahead);
        for (int c = 0; c < _cells; c++)
        {
            if (!_free[c]) continue;
            float dx = X(c) - atX, dz = Z(c) - atZ, distance = MathF.Sqrt(dx * dx + dz * dz);
            if (distance > range) continue;
            float dot = (dx * forwardX + dz * forwardZ) / Math.Max(distance, 1e-5f);
            if (!_hidden[c] && dot >= narrowest && Clear(atX, atZ, X(c), Z(c), _opaque)) view[c] |= Sees;
            if (who.Order == null) continue;
            if (distance < 0.82f) view[c] |= Touches;
            else if ((distance <= 1.35f && dot <= -0.4f || _hidden[c] && distance <= 1.65f) && Clear(atX, atZ, X(c), Z(c), _solid)) view[c] |= CanStrike;
        }
        return _views[key] = view;
    }

    // ------------------------------------------------------------------------------------ the search

    /// <summary>A state is one bit for each guard down and each floor plate pressed.</summary>
    public Result Find()
    {
        var result = new Result();
        int start = Enumerable.Range(0, _cells).Where(c => _free[c]).MinBy(c => Math.Abs(X(c) - _plan.SpawnX) + Math.Abs(Z(c) - _plan.SpawnZ));
        var reached = new Dictionary<int, List<int>> { [0] = new List<int> { start } };
        var trail = new List<Dictionary<(int State, int Cell), (int State, int Cell)>>();
        var ways = new (int X, int Z)[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1), (2, 0), (-2, 0), (0, 2), (0, -2) }; // 4 m/s

        for (int step = 1; step <= _steps; step++)
        {
            bool[] struck = Dangers(_offset + step * Step);
            byte[][] views = _guards.Select(g => Around(g, step)).ToArray(), sights = _turrets.Select(t => Around(t, step)).ToArray();
            var next = new Dictionary<int, (bool[] On, List<int> Cells)>();
            var came = KeepPath ? new Dictionary<(int, int), (int, int)>() : null;

            foreach ((int state, List<int> cells) in reached)
            {
                bool[] shut = Shut(state, struck, views, sights);
                var tried = new bool[_cells];
                foreach (int from in cells)
                {
                    foreach ((int wx, int wz) in ways)
                    {
                        int to = from + wx + wz * _columns, column = from % _columns + wx;
                        if (column < 0 || column >= _columns || to < 0 || to >= _cells || tried[to] || shut[to]) continue;
                        // What lies between counts too, and no corner may be cut.
                        if (Math.Abs(wx) == 2 || Math.Abs(wz) == 2 ? shut[from + wx / 2 + wz / 2 * _columns] : wx != 0 && wz != 0 && (shut[from + wx] || shut[from + wz * _columns])) continue;
                        tried[to] = true;

                        void Arrive(int newState)
                        {
                            if (!next.TryGetValue(newState, out var there)) next[newState] = there = (new bool[_cells], new List<int>());
                            if (there.On[to]) return;
                            there.On[to] = true;
                            there.Cells.Add(to);
                            if (came != null) came[(newState, to)] = (state, from);
                        }

                        Arrive(state);
                        foreach ((bool[] floor, int bit) in _plates) if ((state >> bit & 1) == 0 && floor[to]) Arrive(state | 1 << bit);
                        for (int g = 0; g < _guards.Count; g++) if ((state >> g & 1) == 0 && (views[g][to] & CanStrike) != 0) Arrive(state | 1 << g);

                        if (!IsOpen(state) || Z(to) <= _plan.Length - 0.8f || Math.Abs(X(to) - _plan.Out) >= 0.9f) continue;
                        result.Seconds = step * Step;
                        if (came != null)
                        {
                            trail.Add(came);
                            result.Path = Retrace(trail, (state, to));
                        }
                        return result;
                    }
                }
            }

            if (came != null) trail.Add(came);
            reached = Prune(next);
            if (reached.Count == 0)
            {
                result.Problem = $"seen or caught after {step * Step:0.0} s whatever they do";
                return result;
            }
        }

        result.Problem = $"no way in {_steps * Step:0} s: got as far as {reached.Max(r => r.Value.Max(Z)):0.0} m with {reached.Keys.Max(Down)} of {_owed} down";
        return result;
    }

    private int Down(int state) => BitOperations.PopCount((uint)(state & ((1 << _mine) - 1)));
    private bool IsOpen(int state) => Down(state) >= _owed || _leverBit >= 0 && (state >> _leverBit & 1) == 1;

    // Whatever is in sight from a tenth of a second before this step to a tenth after it.
    private byte[] Around(Watcher who, int step)
    {
        byte[] before = View(who, step * 2 - 1), now = View(who, step * 2), after = View(who, step * 2 + 1);
        var all = new byte[_cells];
        for (int c = 0; c < _cells; c++) all[c] = (byte)((before[c] | now[c] | after[c]) & (Sees | Touches) | now[c] & CanStrike);
        return all;
    }

    private bool[] Shut(int state, bool[] struck, byte[][] views, byte[][] sights)
    {
        var shut = new bool[_cells];
        for (int c = 0; c < _cells; c++) shut[c] = struck[c] || !_free[c];
        for (int g = 0; g < _guards.Count; g++)
        {
            if ((state >> g & 1) == 0) Add(views[g]);
        }
        for (int t = 0; t < _turrets.Count; t++)
        {
            if (_turrets[t].Switch < 0 || (state >> _turrets[t].Switch & 1) == 0) Add(sights[t]);
        }
        return shut;

        void Add(byte[] view)
        {
            for (int c = 0; c < _cells; c++) shut[c] |= (view[c] & (Sees | Touches)) != 0;
        }
    }

    // Floor a beam or a bolt touches at any moment of the step.
    private bool[] Dangers(float now)
    {
        var struck = new bool[_cells];
        for (int part = -4; part <= 1; part++)
        {
            float time = now + part * Step / 4f;
            foreach (LevelPlan.Laser beam in _beams)
            {
                float x = beam.X + (beam.Sweeps ? 0.95f * MathF.Sin((time + beam.Phase) / beam.Period * 2f * MathF.PI) : 0f);
                Mark(x, beam.Z, beam.Length / 2 + Body + (beam.Sweeps ? 0.12f : 0.03f), 0.17f + Body);
            }
            foreach (LevelPlan.Area plate in _plan.Plates)
            {
                if ((time + plate.Phase) % plate.Period <= 0.35f) Mark(plate.X, plate.Z, plate.SizeX / 2 + 0.1f, plate.SizeZ / 2 + 0.1f);
            }
        }
        return struck;

        void Mark(float x, float z, float reachX, float reachZ)
        {
            for (int c = 0; c < _cells; c++) struck[c] |= Near(X(c), Z(c), x, z, reachX, reachZ);
        }
    }

    // Having done more is never worse, so a spot already reached with more done need not be kept twice.
    private static Dictionary<int, List<int>> Prune(Dictionary<int, (bool[] On, List<int> Cells)> next)
    {
        var kept = new Dictionary<int, List<int>>();
        foreach (int state in next.Keys.OrderByDescending(s => BitOperations.PopCount((uint)s)))
        {
            List<int> cells = next[state].Cells;
            foreach (int better in kept.Keys.Where(k => (k & state) == state)) cells = cells.FindAll(c => !next[better].On[c]);
            if (cells.Count > 0) kept[state] = cells;
        }
        return kept;
    }

    private List<Vector2> Retrace(List<Dictionary<(int State, int Cell), (int State, int Cell)>> trail, (int State, int Cell) at)
    {
        var path = new List<Vector2> { new(X(at.Cell), Z(at.Cell)) };
        for (int step = trail.Count - 1; step >= 0; step--)
        {
            at = trail[step][at];
            path.Add(new Vector2(X(at.Cell), Z(at.Cell)));
        }
        path.Reverse();
        return path;
    }
}
