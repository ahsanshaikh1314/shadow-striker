using System.Collections.Generic;
using ShadowStrike.Core;
using UnityEngine;

namespace ShadowStrike.Level
{
    /// <summary>
    /// Small grid pathfinder over one level, used by guards that leave their posts.
    /// Cells touching the Obstacle or Glass layers (walls, locked doors, boxes, windows) are blocked. Built on first use.
    /// </summary>
    public class NavGrid : MonoBehaviour
    {
        private const float CellSize = 0.5f;
        private const float AgentRadius = 0.45f;

        [SerializeField] private float width = 11f;
        [SerializeField] private float length = 30f;
        [SerializeField] private Vector2 origin; // world x/z of the grid's south-west corner

        private static readonly List<NavGrid> Grids = new List<NavGrid>();

        /// <summary>The grid covering a position: the level's one grid, or an endless chunk's.</summary>
        public static NavGrid At(Vector3 position)
        {
            foreach (NavGrid grid in Grids)
            {
                Vector3 local = position - grid.transform.position;
                if (local.x >= grid.origin.x && local.x <= grid.origin.x + grid.width
                    && local.z >= grid.origin.y && local.z <= grid.origin.y + grid.length)
                {
                    return grid;
                }
            }
            return null;
        }

        private bool _mirrored;
        private int _columns;
        private int _rows;
        private bool[] _walkable;
        private float[] _cost;
        private int[] _parent;
        private bool[] _closed;
        private readonly List<KeyValuePair<float, int>> _open = new List<KeyValuePair<float, int>>();
        private readonly List<Vector3> _raw = new List<Vector3>();

        private void OnEnable() => Grids.Add(this);

        private void OnDisable() => Grids.Remove(this);

        /// <summary>Fills the path with points from the start (excluded) to the goal. False if unreachable.</summary>
        public bool TryFindPath(Vector3 from, Vector3 to, List<Vector3> path)
        {
            Build();
            path.Clear();

            int start = NearestWalkable(from);
            int goal = NearestWalkable(to);
            if (start < 0 || goal < 0 || !Search(start, goal))
            {
                return false;
            }

            _raw.Clear();
            for (int cell = goal; cell != start; cell = _parent[cell])
            {
                _raw.Add(CellCenter(cell, from.y));
            }
            _raw.Reverse();

            // Drop intermediate points wherever a straight walk is clear.
            Vector3 anchor = from;
            for (int i = 0; i < _raw.Count; i++)
            {
                if (i == _raw.Count - 1 || !IsClear(anchor, _raw[i + 1]))
                {
                    path.Add(_raw[i]);
                    anchor = _raw[i];
                }
            }
            return true;
        }

        /// <summary>Re-reads the colliders, for when a door opens or shuts.</summary>
        public void Rebuild() => _walkable = null;

        /// <summary>For an endless room built left to right reversed, or put back.</summary>
        public void SetMirrored(bool mirrored)
        {
            if (mirrored == _mirrored) return;
            _mirrored = mirrored;
            origin.x = -origin.x - width;
            Rebuild();
        }

        /// <summary>Picks a random reachable spot within the radius.</summary>
        public bool TryGetRandomPath(Vector3 from, float radius, List<Vector3> path)
        {
            Build();
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 target = from + new Vector3(offset.x, 0f, offset.y);
                int cell = CellAt(target);
                if (cell >= 0 && _walkable[cell] && offset.sqrMagnitude > 2f && TryFindPath(from, target, path))
                {
                    return path.Count > 0;
                }
            }
            path.Clear();
            return false;
        }

        private void Build()
        {
            if (_walkable != null)
            {
                return;
            }

            _columns = Mathf.CeilToInt(width / CellSize);
            _rows = Mathf.CeilToInt(length / CellSize);
            int count = _columns * _rows;
            _walkable = new bool[count];
            _cost = new float[count];
            _parent = new int[count];
            _closed = new bool[count];

            Physics.SyncTransforms(); // a chunk may have only just been moved into place
            int mask = ObstacleMask;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = CellCenter(i, 0f);
                _walkable[i] = !Physics.CheckCapsule(
                    p + Vector3.up * 0.6f, p + Vector3.up * 1.2f, AgentRadius, mask, QueryTriggerInteraction.Ignore);
            }
        }

        private static int ObstacleMask => LayerMask.GetMask(GameTagsAndLayers.LayerObstacle, GameTagsAndLayers.LayerGlass);

        private static bool IsClear(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance < 0.01f)
            {
                return true;
            }

            Vector3 origin = new Vector3(from.x, 0.9f, from.z);
            return !Physics.SphereCast(origin, AgentRadius * 0.9f, delta / distance, out _, distance,
                ObstacleMask, QueryTriggerInteraction.Ignore);
        }

        private Vector3 CellCenter(int cell, float y)
        {
            float x = transform.position.x + origin.x + (cell % _columns + 0.5f) * CellSize;
            float z = transform.position.z + origin.y + (cell / _columns + 0.5f) * CellSize;
            return new Vector3(x, y, z);
        }

        private int CellAt(Vector3 position)
        {
            int column = Mathf.FloorToInt((position.x - transform.position.x - origin.x) / CellSize);
            int row = Mathf.FloorToInt((position.z - transform.position.z - origin.y) / CellSize);
            return column < 0 || row < 0 || column >= _columns || row >= _rows ? -1 : row * _columns + column;
        }

        private int NearestWalkable(Vector3 position)
        {
            int best = -1;
            float bestDistance = 2.25f; // give up beyond 1.5 m
            for (int i = 0; i < _walkable.Length; i++)
            {
                if (!_walkable[i])
                {
                    continue;
                }

                Vector3 delta = CellCenter(i, position.y) - position;
                if (delta.sqrMagnitude < bestDistance)
                {
                    bestDistance = delta.sqrMagnitude;
                    best = i;
                }
            }
            return best;
        }

        // A* over 8 neighbours, without cutting corners. The open list is scanned linearly; grids are tiny.
        private bool Search(int start, int goal)
        {
            for (int i = 0; i < _cost.Length; i++)
            {
                _cost[i] = float.MaxValue;
                _closed[i] = false;
            }
            _open.Clear();
            _cost[start] = 0f;
            _open.Add(new KeyValuePair<float, int>(0f, start));

            while (_open.Count > 0)
            {
                int bestIndex = 0;
                for (int i = 1; i < _open.Count; i++)
                {
                    if (_open[i].Key < _open[bestIndex].Key)
                    {
                        bestIndex = i;
                    }
                }

                int current = _open[bestIndex].Value;
                _open[bestIndex] = _open[_open.Count - 1];
                _open.RemoveAt(_open.Count - 1);

                if (current == goal)
                {
                    return true;
                }
                if (_closed[current])
                {
                    continue;
                }
                _closed[current] = true;

                int column = current % _columns;
                int row = current / _columns;
                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = column + dx;
                        int nz = row + dz;
                        if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= _columns || nz >= _rows)
                        {
                            continue;
                        }

                        int next = nz * _columns + nx;
                        if (!_walkable[next] || _closed[next])
                        {
                            continue;
                        }
                        if (dx != 0 && dz != 0 && (!_walkable[row * _columns + nx] || !_walkable[nz * _columns + column]))
                        {
                            continue;
                        }

                        float cost = _cost[current] + (dx != 0 && dz != 0 ? 1.414f : 1f);
                        if (cost < _cost[next])
                        {
                            _cost[next] = cost;
                            _parent[next] = current;
                            float heuristic = Mathf.Max(Mathf.Abs(goal % _columns - nx), Mathf.Abs(goal / _columns - nz));
                            _open.Add(new KeyValuePair<float, int>(cost + heuristic, next));
                        }
                    }
                }
            }
            return false;
        }
    }
}
