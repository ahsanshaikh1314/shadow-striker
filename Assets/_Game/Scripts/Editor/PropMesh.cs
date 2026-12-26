using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Builds a small model out of simple shapes, all in one mesh and one material: colours are kept in the
    /// vertices, and a colour's alpha says how strongly it glows (see Prop.shader).
    /// </summary>
    internal sealed class PropMesh
    {
        public const string Root = "Assets/_Game/Art/Props";

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        public static Color Glow(Color colour, float strength = 1f) => new Color(colour.r, colour.g, colour.b, strength);
        public static Color Matt(Color colour) => new Color(colour.r, colour.g, colour.b, 0f);
        public static Color Matt(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); return Matt(c); }
        public static Color Glow(string hex, float strength) { ColorUtility.TryParseHtmlString(hex, out Color c); return Glow(c, strength); }

        /// <summary>One cell of the zone's palette instead of a colour, for pieces that wear the room's material.</summary>
        public static Color Cell(int index) => new Color(index, 0f, 0f, -1f);

        // Every face has its own corners, which keeps edges crisp.
        private void Face(Matrix4x4 m, Color colour, params Vector3[] corners)
        {
            int first = _vertices.Count;
            foreach (Vector3 corner in corners) _vertices.Add(m.MultiplyPoint3x4(corner));
            Vector3 normal = Vector3.Cross(_vertices[first + 1] - _vertices[first], _vertices[first + 2] - _vertices[first]).normalized;
            for (int i = 0; i < corners.Length; i++) { _normals.Add(normal); _colours.Add(colour); }
            for (int i = 2; i < corners.Length; i++) { _triangles.Add(first); _triangles.Add(first + i - 1); _triangles.Add(first + i); }
        }

        public PropMesh Box(Vector3 at, Vector3 size, Color colour, Vector3 euler = default) => Taper(at, size, Vector2.one, colour, euler);

        /// <summary>A box whose top is this share of its base.</summary>
        public PropMesh Taper(Vector3 at, Vector3 size, Vector2 top, Color colour, Vector3 euler = default)
        {
            Matrix4x4 m = Matrix4x4.TRS(at, Quaternion.Euler(euler), size);
            float x = 0.5f * top.x, z = 0.5f * top.y;
            Vector3 a = new Vector3(-.5f, -.5f, -.5f), b = new Vector3(.5f, -.5f, -.5f), c = new Vector3(.5f, -.5f, .5f), d = new Vector3(-.5f, -.5f, .5f);
            Vector3 e = new Vector3(-x, .5f, -z), f = new Vector3(x, .5f, -z), g = new Vector3(x, .5f, z), h = new Vector3(-x, .5f, z);
            Face(m, colour, a, b, c, d);
            Face(m, colour, h, g, f, e);
            Face(m, colour, a, e, f, b);
            Face(m, colour, b, f, g, c);
            Face(m, colour, c, g, h, d);
            Face(m, colour, d, h, e, a);
            return this;
        }

        /// <summary>Along y. The two radii may differ, down to a point.</summary>
        public PropMesh Tube(Vector3 at, float bottom, float top, float height, Color colour, Vector3 euler = default, int sides = 8)
        {
            Matrix4x4 m = Matrix4x4.TRS(at, Quaternion.Euler(euler), Vector3.one);
            var low = new Vector3[sides];
            var high = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                Vector3 way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                low[i] = way * bottom - Vector3.up * height * 0.5f;
                high[i] = way * top + Vector3.up * height * 0.5f;
            }
            for (int i = 0; i < sides; i++)
            {
                int k = (i + 1) % sides;
                if (top < 0.001f) Face(m, colour, low[i], high[i], low[k]);
                else if (bottom < 0.001f) Face(m, colour, low[i], high[i], high[k]);
                else Face(m, colour, low[i], high[i], high[k], low[k]);
            }
            if (bottom > 0.001f) Face(m, colour, low);
            System.Array.Reverse(high);
            if (top > 0.001f) Face(m, colour, high);
            return this;
        }

        public PropMesh Ball(Vector3 at, float radius, Color colour, int sides = 8)
        {
            const int Rows = 4;
            Matrix4x4 m = Matrix4x4.Translate(at);
            Vector3 On(int row, int side)
            {
                float up = Mathf.PI * row / Rows, round = side * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Sin(up) * Mathf.Cos(round), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(round)) * radius;
            }
            for (int row = 0; row < Rows; row++)
            {
                for (int s = 0; s < sides; s++)
                {
                    if (row == 0) Face(m, colour, On(0, 0), On(1, s + 1), On(1, s));
                    else if (row == Rows - 1) Face(m, colour, On(row, s), On(row, s + 1), On(Rows, 0));
                    else Face(m, colour, On(row, s), On(row, s + 1), On(row + 1, s + 1), On(row + 1, s));
                }
            }
            return this;
        }

        /// <summary>A flat-sided ring round y.</summary>
        public PropMesh Ring(Vector3 at, float radius, float thickness, Color colour, Vector3 euler = default, int sides = 18)
        {
            Matrix4x4 m = Matrix4x4.TRS(at, Quaternion.Euler(euler), Vector3.one);
            float t = thickness * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 u = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), v = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)), up = Vector3.up * t;
                Vector3 uo = u * (radius + t), ui = u * (radius - t), vo = v * (radius + t), vi = v * (radius - t);
                Face(m, colour, uo - up, uo + up, vo + up, vo - up);
                Face(m, colour, vi - up, vi + up, ui + up, ui - up);
                Face(m, colour, uo + up, ui + up, vi + up, vo + up);
                Face(m, colour, vo - up, vi - up, ui - up, uo - up);
            }
            return this;
        }

        /// <summary>A flat piece of a ring, or all of one, facing up. Degrees turn like a compass: 0 is north.</summary>
        public PropMesh Sector(float height, float inner, float outer, float from, float to, Color colour, int steps = 4)
        {
            Vector3 At(float radius, float degrees) => Quaternion.Euler(0f, degrees, 0f) * new Vector3(0f, 0f, radius) + Vector3.up * height;
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / steps), b = Mathf.Lerp(from, to, (float)(i + 1) / steps);
                Face(Matrix4x4.identity, colour, At(inner, a), At(outer, a), At(outer, b), At(inner, b));
            }
            return this;
        }

        /// <summary>A flat triangle facing up: corners as east and north, going clockwise seen from above.</summary>
        public PropMesh Triangle(float height, Color colour, Vector2 a, Vector2 b, Vector2 c)
        {
            Face(Matrix4x4.identity, colour, new Vector3(a.x, height, a.y), new Vector3(b.x, height, b.y), new Vector3(c.x, height, c.y));
            return this;
        }

        /// <summary>A sword one unit long, thick and wide, to be stretched to size: it curves up toward its tip.</summary>
        public PropMesh Blade(Color steel, Color edge)
        {
            const int Steps = 6;
            for (int i = 0; i < Steps; i++)
            {
                Vector3[] Cut(int k)
                {
                    float t = (float)k / Steps, z = t - 0.5f, rise = t * t * 0.55f, tall = k == Steps ? 0.02f : 0.5f;
                    return new[] { new Vector3(-0.5f, rise + tall - 0.35f, z), new Vector3(0.5f, rise + tall - 0.35f, z), new Vector3(0f, rise - 0.35f, z) };
                }
                Vector3[] a = Cut(i), b = Cut(i + 1);
                Matrix4x4 m = Matrix4x4.identity;
                Face(m, steel, a[0], b[0], b[1], a[1]);
                Face(m, edge, a[1], b[1], b[2], a[2]);
                Face(m, edge, a[2], b[2], b[0], a[0]);
                if (i == 0) Face(m, steel, a[0], a[1], a[2]);
            }
            return this;
        }

        /// <summary>
        /// A forged blade along z from where it leaves the guard: a flat spine, a ridge down each face and a keen edge,
        /// so that every facet catches the light by itself. By its tip it has bent <paramref name="curve"/> metres
        /// toward the spine (or, below zero, hooked toward the edge), and over its last <paramref name="point"/>
        /// share the edge sweeps up to meet the spine.
        /// </summary>
        public PropMesh Forged(Vector3 at, float length, float width, float thickness, float curve, float point, Color spine, Color flat, Color edge, int steps = 10)
        {
            Vector3[] Cut(int k)
            {
                float t = (float)k / steps, z = t * length;
                float sharp = Mathf.Pow(Mathf.Clamp01((t - (1f - point)) / point), 1.7f);
                float half = width * 0.5f * (1f - 0.12f * t), thick = thickness * 0.5f * Mathf.Lerp(1f, 0.15f, sharp);
                float bend = curve * t * t;
                float top = bend + half, under = Mathf.Lerp(bend - half, top - 0.004f, sharp);
                float ridge = Mathf.Lerp(top, under, 0.42f);
                return new[]
                {
                    at + new Vector3(-thick * 0.65f, top, z), at + new Vector3(thick * 0.65f, top, z),   // the spine
                    at + new Vector3(thick, ridge, z), at + new Vector3(0f, under, z), at + new Vector3(-thick, ridge, z)
                };
            }
            Matrix4x4 m = Matrix4x4.identity;
            for (int i = 0; i < steps; i++)
            {
                Vector3[] a = Cut(i), b = Cut(i + 1);
                Face(m, spine, a[0], b[0], b[1], a[1]);
                Face(m, flat, a[1], b[1], b[2], a[2]);
                Face(m, edge, a[2], b[2], b[3], a[3]);
                Face(m, edge, a[3], b[3], b[4], a[4]);
                Face(m, flat, a[4], b[4], b[0], a[0]);
                if (i == 0) Face(m, spine, a[0], a[1], a[2], a[3], a[4]);
                if (i == steps - 1) Face(m, edge, b[0], b[4], b[3], b[2], b[1]);
            }
            return this;
        }

        /// <summary>
        /// A grip along z between two places, bound with cord: rings leaning one way and then the other, which
        /// cross into the diamonds of a wrapped hilt.
        /// </summary>
        public PropMesh Wrapped(float from, float to, float radius, Color core, Color cord)
        {
            float length = to - from;
            Tube(new Vector3(0f, 0f, from + length * 0.5f), radius, radius, length, core, new Vector3(90f, 0f, 0f), 8);
            int turns = Mathf.Max(2, Mathf.RoundToInt(length / 0.036f));
            for (int i = 0; i < turns; i++)
            {
                var at = new Vector3(0f, 0f, from + length * (i + 0.5f) / turns);
                Ring(at, radius + 0.002f, 0.009f, cord, new Vector3(90f + (i % 2 == 0 ? 20f : -20f), 0f, 0f), 8);
            }
            return this;
        }

        /// <summary>A colour for the steel shader: how much like a mirror it is goes where other props keep their glow.</summary>
        public static Color Metal(string hex, float polish)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return new Color(c.r, c.g, c.b, polish);
        }

        /// <summary>The material of forged weapons: corner colours as for every prop, lit as metal (see Steel.shader).</summary>
        public static Material Steel()
        {
            const string Path = "Assets/_Game/Art/Materials/Mat_Steel.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (material == null)
            {
                material = new Material(Shader.Find("Shadow Strike/Steel"));
                AssetDatabase.CreateAsset(material, Path);
            }
            material.shader = Shader.Find("Shadow Strike/Steel");
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The middle of a triangle of a model file, for deciding its colour.</summary>
        public struct Spot { public string Part, Material; public Vector2 Uv; public Vector3 At; }

        /// <summary>
        /// Adds a model file, first moved corner by corner if asked to, then as a whole. <paramref name="paint"/>
        /// answers each triangle's colour, or null to leave it out.
        /// </summary>
        public PropMesh Model(string path, Matrix4x4 at, System.Func<Spot, Color?> paint, System.Func<Vector3, Vector3> move = null)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new FileNotFoundException(path);
            foreach (MeshRenderer part in source.GetComponentsInChildren<MeshRenderer>(true))
            {
                Mesh mesh = Readable(part.GetComponent<MeshFilter>().sharedMesh);
                Vector3[] vertices = mesh.vertices, normals = mesh.normals;
                Vector2[] uv = mesh.uv;
                Matrix4x4 own = source.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Matrix4x4 turn = (at * own).inverse.transpose;
                bool mirrored = (at * own).determinant < 0f;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    Material material = part.sharedMaterials[Mathf.Min(s, part.sharedMaterials.Length - 1)];
                    var now = new Dictionary<(int, Color), int>();
                    int[] triangles = mesh.GetTriangles(s);
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        // One colour for a whole triangle: two cells of a palette must never blend into each other.
                        var middle = new Spot { Part = part.name, Material = material != null ? material.name : string.Empty };
                        for (int k = 0; k < 3; k++)
                        {
                            middle.At += own.MultiplyPoint3x4(vertices[triangles[i + k]]) / 3f;
                            if (uv.Length > 0) middle.Uv += uv[triangles[i + k]] / 3f;
                        }
                        if (!(paint(middle) is Color colour)) continue;
                        for (int k = 0; k < 3; k++)
                        {
                            int from = triangles[i + (mirrored ? 2 - k : k)];
                            if (!now.TryGetValue((from, colour), out int index))
                            {
                                Vector3 place = own.MultiplyPoint3x4(vertices[from]);
                                now[(from, colour)] = index = _vertices.Count;
                                _vertices.Add(at.MultiplyPoint3x4(move != null ? move(place) : place));
                                _normals.Add(turn.MultiplyVector(normals[from]).normalized);
                                _colours.Add(colour);
                            }
                            _triangles.Add(index);
                        }
                    }
                }
                Object.DestroyImmediate(mesh);
            }
            return this;
        }

        /// <summary>A shape turned round y from (radius, height) pairs, given from its foot to its top.</summary>
        public PropMesh Turned(Vector3 at, Color colour, int sides, params Vector2[] outline)
        {
            Matrix4x4 m = Matrix4x4.Translate(at);
            Vector3 On(int k, int side)
            {
                float round = side * Mathf.PI * 2f / sides;
                return new Vector3(Mathf.Cos(round) * outline[k].x, outline[k].y, Mathf.Sin(round) * outline[k].x);
            }
            for (int k = 0; k + 1 < outline.Length; k++)
            {
                for (int s = 0; s < sides; s++)
                {
                    if (outline[k + 1].x < 0.001f) Face(m, colour, On(k, s), On(k + 1, s), On(k, s + 1));
                    else if (outline[k].x < 0.001f) Face(m, colour, On(k, s), On(k + 1, s), On(k + 1, s + 1));
                    else Face(m, colour, On(k, s), On(k + 1, s), On(k + 1, s + 1), On(k, s + 1));
                }
            }
            return this;
        }

        /// <summary>A copy whose corners can be read, which a pack's own import settings may forbid.</summary>
        public static Mesh Readable(Mesh mesh)
        {
            Mesh copy = Object.Instantiate(mesh);
            var so = new SerializedObject(copy);
            so.FindProperty("m_IsReadable").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        public Bounds Bounds
        {
            get
            {
                var bounds = new Bounds(_vertices[0], Vector3.zero);
                foreach (Vector3 v in _vertices) bounds.Encapsulate(v);
                return bounds;
            }
        }

        /// <summary>Adds another model, moved.</summary>
        public PropMesh Add(PropMesh other, Matrix4x4 at)
        {
            int first = _vertices.Count;
            foreach (Vector3 v in other._vertices) _vertices.Add(at.MultiplyPoint3x4(v));
            foreach (Vector3 n in other._normals) _normals.Add(at.MultiplyVector(n).normalized);
            _colours.AddRange(other._colours);
            foreach (int t in other._triangles) _triangles.Add(first + t);
            return this;
        }

        /// <summary>
        /// Saves it as an asset. Given a size, it is shrunk to fit a cube one unit wide, for an object that is
        /// scaled to that size, as walls and crates are.
        /// </summary>
        public Mesh Save(string name, Vector3? size = null)
        {
            if (size is Vector3 fit)
            {
                for (int i = 0; i < _vertices.Count; i++)
                {
                    Vector3 v = _vertices[i];
                    _vertices[i] = new Vector3(v.x / fit.x, v.y / fit.y, v.z / fit.z);
                    _normals[i] = Vector3.Scale(_normals[i], fit).normalized;
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            if (_colours[0].a < 0f) mesh.SetUVs(0, _colours.ConvertAll(c => new Vector2(((int)c.r % 4 + 0.5f) / 4f, ((int)c.r / 4 + 0.5f) / 4f)));
            else mesh.SetColors(_colours.ConvertAll(c => c.linear)); // Unity converts a texture's colours, but never a corner's
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            return SaveInPlace(mesh, $"{Root}/{name}.asset");
        }

        /// <summary>Writes a mesh, or any other asset, over the old one so that whatever points at it still does.</summary>
        public static T SaveInPlace<T>(T asset, string path) where T : Object
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            // Copied whole, a mesh of another size keeps some of the old one's corners, so it is emptied and filled again.
            if (asset is Mesh from && existing is Mesh to) Refill(from, to);
            else
            {
                string name = existing.name;
                EditorUtility.CopySerialized(asset, existing);
                existing.name = name;
            }
            Object.DestroyImmediate(asset);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void Refill(Mesh from, Mesh to)
        {
            to.Clear();
            to.indexFormat = from.indexFormat;
            to.vertices = from.vertices;
            to.normals = from.normals;
            to.tangents = from.tangents;
            to.uv = from.uv;
            to.colors = from.colors;
            to.boneWeights = from.boneWeights;
            to.bindposes = from.bindposes;
            to.subMeshCount = from.subMeshCount;
            for (int i = 0; i < from.subMeshCount; i++) to.SetTriangles(from.GetTriangles(i), i);
            to.RecalculateBounds();
        }

        /// <summary>The material every prop shares.</summary>
        public static Material Material()
        {
            const string Path = "Assets/_Game/Art/Materials/Mat_Prop.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (material == null)
            {
                material = new Material(Shader.Find("Shadow Strike/Prop"));
                AssetDatabase.CreateAsset(material, Path);
            }
            material.shader = Shader.Find("Shadow Strike/Prop");
            material.SetFloat("_Glow", 2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static GameObject Place(string name, Transform parent, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Material material = null)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localRotation = rotation;
            obj.transform.localScale = scale;
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer look = obj.GetComponent<MeshRenderer>();
            look.sharedMaterial = material != null ? material : Material();
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            return obj;
        }
    }
}
