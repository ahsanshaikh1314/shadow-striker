using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ShadowStrike.Editor
{
    /// <summary>
    /// Turns the source models into light, rigged fighters that all play the same animations.
    /// The statues come rigged by Tools/CharacterRig; the robots come from their pack with far too many triangles
    /// and bones. Both end up as one small mesh, some seventeen bones and a humanoid avatar.
    /// </summary>
    internal static class CharacterModelBuilder
    {
        public const string OutRoot = "Assets/_Game/Art/Characters";
        private const string StatueRoot = "Assets/_Game/ArtSource/Characters";
        private const string RobotRoot = "Assets/Same Gev Dudios/Sci-Fi Robots Bundle";
        private const float Height = 1.8f; // every fighter's, before its own scale

        private sealed class Bone
        {
            public string Name;
            public int Parent;
            public Vector3 Joint;    // as the model was made
            public Quaternion ToT;   // from there to a T-pose
        }

        private sealed class Body
        {
            public Vector3[] Vertices, Normals;
            public Vector2[] Uv;
            public BoneWeight[] Weights;
            public int[] Triangles;
            public List<Bone> Bones = new List<Bone>();
            public float Top; // of the head, without horns
        }

        private static readonly Dictionary<string, Body> Bodies = new Dictionary<string, Body>();
        private static (Quaternion right, Quaternion left)? _grip;

        /// <summary>Forgets what was read, so that the next build reads the files again.</summary>
        public static void Begin()
        {
            Bodies.Clear();
            Levels.Clear();
            _grip = null;
            Directory.CreateDirectory(OutRoot);
        }

        private const int Whole = int.MaxValue;

        // ------------------------------------------------------------------------------------ for the menu

        /// <summary>A statue's whole mesh, none of it simplified away.</summary>
        public static Mesh WholeMesh(string model) => MakeMesh(model, Read(model), Whole);

        /// <summary>The close-up material of a statue: its pictures at full size, with relief and shine.</summary>
        public static Material Showcase(string model, string look, Func<Color, float, Color> paint, Color glow, Color edge, float glowStrength = 2.2f)
        {
            Texture2D colour = Load($"{StatueRoot}/{model}_menu_color.jpg"), shine = Load($"{StatueRoot}/{model}_glow.png");
            Color[] pixels = colour.GetPixels();
            int width = colour.width, height = colour.height;
            for (int i = 0; i < pixels.Length; i++)
            {
                float glowing = shine.GetPixelBilinear((i % width + 0.5f) / width, (i / width + 0.5f) / height).r;
                Color c = paint(pixels[i], glowing);
                pixels[i] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
            }
            colour.SetPixels(pixels);
            Object.DestroyImmediate(shine);

            string path = $"{OutRoot}/Mat_Menu_{look}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Shadow Strike/Showcase"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Shadow Strike/Showcase");
            material.SetTexture("_BaseMap", SavePicture(colour, $"{OutRoot}/Tex_Menu_{look}.png", true, 2048));
            material.SetTexture("_BumpMap", Imported($"{StatueRoot}/{model}_menu_normal.jpg", TextureImporterType.NormalMap, 2048));
            material.SetTexture("_SurfaceMap", Imported($"{StatueRoot}/{model}_menu_orm.jpg", TextureImporterType.Default, 1024));
            material.SetTexture("_GlowMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{OutRoot}/Glow_{model}.png"));
            material.SetColor("_GlowColor", glow * glowStrength);
            material.SetColor("_RimColor", edge);
            EditorUtility.SetDirty(material);
            return material;
        }

        // A map read as numbers rather than as colour.
        private static Texture2D Imported(string path, TextureImporterType type, int most)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != type || importer.sRGBTexture || importer.maxTextureSize != most)
            {
                importer.textureType = type;
                importer.sRGBTexture = false;
                importer.maxTextureSize = most;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------------------------ in the scene

        /// <summary>
        /// Stands the model under a parent, in a T-pose, with places for things to hold called jointItemR and jointItemL.
        /// </summary>
        public static Animator Stand(Transform parent, string model, int mostTriangles, Material material)
        {
            Body body = Read(model);
            var root = new GameObject("CharacterModel");
            var joints = new Transform[body.Bones.Count];
            Vector3[] at = InTPose(body);
            for (int i = 0; i < joints.Length; i++)
            {
                Bone bone = body.Bones[i];
                joints[i] = new GameObject(bone.Name).transform;
                joints[i].SetParent(bone.Parent < 0 ? root.transform : joints[bone.Parent], false);
                joints[i].SetPositionAndRotation(at[i], bone.ToT);
            }

            Avatar avatar = MakeAvatar(model, root);
            AddGrip(body, joints, "RightHand", "jointItemR", Grip().right, 1f);
            AddGrip(body, joints, "LeftHand", "jointItemL", Grip().left, -1f);

            var skin = new GameObject("Body", typeof(SkinnedMeshRenderer)).GetComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(root.transform, false);
            skin.sharedMesh = MakeMesh(model, body, mostTriangles);
            skin.bones = joints;
            skin.rootBone = joints[0];
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 3.2f);
            skin.sharedMaterial = material;
            skin.quality = SkinQuality.Bone2;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;

            root.transform.SetParent(parent, false);
            Animator animator = root.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }

        private static void AddGrip(Body body, Transform[] joints, string hand, string name, Quaternion turn, float side)
        {
            int index = body.Bones.FindIndex(b => b.Name == hand);
            Transform bone = joints[index];
            Transform grip = new GameObject(name).transform;
            grip.SetParent(bone, false);
            grip.SetPositionAndRotation(Fist(body, index, bone, side), turn);
        }

        // The middle of this model's own hand, so that the hilt runs through the fist and not beside it.
        private static Vector3 Fist(Body body, int hand, Transform bone, float side)
        {
            Vector3 joint = body.Bones[hand].Joint, sum = Vector3.zero;
            int count = 0;
            for (int i = 0; i < body.Vertices.Length; i++)
            {
                BoneWeight w = body.Weights[i];
                if (w.boneIndex0 != hand || w.weight0 < 0.5f || (body.Vertices[i] - joint).sqrMagnitude > 0.04f) continue;
                sum += body.Vertices[i] - joint;
                count++;
            }
            return count < 8 ? bone.position + new Vector3(side * 0.085f, -0.025f, 0f) : bone.position + bone.rotation * (sum / count);
        }

        public static bool HasCloseUp(string model) => File.Exists($"{StatueRoot}/{model}_menu_color.jpg");

        // The animations were made for a character whose hands hold things at a certain angle; ours copy it.
        private static (Quaternion right, Quaternion left) Grip()
        {
            if (_grip != null) return _grip.Value;
            Quaternion right = Quaternion.identity, left = Quaternion.identity;
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ShadowStrikeAnimationBuilder.BlinkPrefabPath);
            if (source != null)
            {
                GameObject copy = Object.Instantiate(source);
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (Transform part in copy.GetComponentsInChildren<Transform>(true))
                {
                    if (part.name == "jointItemR") right = part.rotation;
                    if (part.name == "jointItemL") left = part.rotation;
                }
                Object.DestroyImmediate(copy);
            }
            _grip = (right, left);
            return _grip.Value;
        }

        private static Vector3[] InTPose(Body body)
        {
            var at = new Vector3[body.Bones.Count];
            for (int i = 0; i < at.Length; i++)
            {
                Bone bone = body.Bones[i];
                at[i] = bone.Parent < 0 ? bone.Joint : at[bone.Parent] + body.Bones[bone.Parent].ToT * (bone.Joint - body.Bones[bone.Parent].Joint);
            }
            // Feet back on the floor: straightened legs reach further than the model stood.
            int right = body.Bones.FindIndex(b => b.Name == "RightFoot"), left = body.Bones.FindIndex(b => b.Name == "LeftFoot");
            float sole = Mathf.Min(body.Bones[right].Joint.y, body.Bones[left].Joint.y);
            float lift = sole - (at[right].y + at[left].y) * 0.5f;
            for (int i = 0; i < at.Length; i++) at[i].y += lift;
            return at;
        }

        private static Avatar MakeAvatar(string model, GameObject root)
        {
            var human = new List<HumanBone>();
            var skeleton = new List<SkeletonBone>();
            foreach (Transform part in root.GetComponentsInChildren<Transform>())
            {
                skeleton.Add(new SkeletonBone { name = part.name, position = part.localPosition, rotation = part.localRotation, scale = Vector3.one });
                if (part == root.transform) continue;
                human.Add(new HumanBone { boneName = part.name, humanName = part.name, limit = new HumanLimit { useDefaultValues = true } });
            }
            Avatar avatar = AvatarBuilder.BuildHumanAvatar(root, new HumanDescription
            {
                human = human.ToArray(), skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f, armStretch = 0.05f, legStretch = 0.05f
            });
            avatar.name = $"Avatar_{model}";
            if (!avatar.isValid || !avatar.isHuman) Debug.LogError($"[Art] {model}: its skeleton does not make a human");
            return PropMesh.SaveInPlace(avatar, $"{OutRoot}/Avatar_{model}.asset");
        }

        // ------------------------------------------------------------------------------------ the mesh

        private static Mesh MakeMesh(string model, Body body, int most)
        {
            Matrix4x4[] binds = body.Bones.ConvertAll(b => Matrix4x4.TRS(b.Joint, Quaternion.identity, Vector3.one).inverse).ToArray();
            int[] kept = body.Triangles.Length / 3 > most ? Simplify(body, most) : (int[])body.Triangles.Clone();

            var now = new Dictionary<int, int>();
            var order = new List<int>();
            for (int i = 0; i < kept.Length; i++)
            {
                if (!now.TryGetValue(kept[i], out int to))
                {
                    now[kept[i]] = to = order.Count;
                    order.Add(kept[i]);
                }
                kept[i] = to;
            }
            var mesh = new Mesh { name = most == Whole ? $"Mesh_{model}_menu" : $"Mesh_{model}_{most}" };
            mesh.vertices = order.ConvertAll(i => body.Vertices[i]).ToArray();
            mesh.normals = order.ConvertAll(i => body.Normals[i]).ToArray();
            mesh.uv = order.ConvertAll(i => body.Uv[i]).ToArray();
            mesh.boneWeights = order.ConvertAll(i => body.Weights[i]).ToArray();
            mesh.bindposes = binds;
            mesh.triangles = kept;
            mesh.RecalculateBounds();
            if (most == Whole) mesh.RecalculateTangents(); // for its relief map
            Debug.Log($"[Art] {mesh.name}: {body.Triangles.Length / 3} -> {kept.Length / 3} triangles, {order.Count} corners");
            return PropMesh.SaveInPlace(mesh, $"{OutRoot}/{mesh.name}.asset");
        }

        // Unity simplifies a mesh into levels that share its corners. Left to do a whole robot at once it drops
        // a chest and keeps the rivets, so each loose piece is done by itself, with triangles to match its size.
        private static int[] Simplify(Body body, int most)
        {
            List<List<int>> pieces = Pieces(body);
            var areas = new List<float>();
            float all = 0f;
            foreach (List<int> piece in pieces)
            {
                float area = 0f;
                for (int i = 0; i < piece.Count; i += 3)
                {
                    area += Vector3.Cross(body.Vertices[piece[i + 1]] - body.Vertices[piece[i]], body.Vertices[piece[i + 2]] - body.Vertices[piece[i]]).magnitude * 0.5f;
                }
                areas.Add(area);
                all += area;
            }

            var result = new List<int>();
            for (float ease = 1.6f; ease > 0.2f; ease *= 0.85f)
            {
                result.Clear();
                for (int p = 0; p < pieces.Count; p++)
                {
                    float share = areas[p] / all;
                    if (share < 0.0009f) continue; // too small to see from the camera
                    int budget = Mathf.Max(12, Mathf.RoundToInt(most * ease * share));
                    result.AddRange(pieces[p].Count / 3 <= budget ? pieces[p] : Level(body, pieces[p], budget));
                }
                if (result.Count / 3 <= most) break;
            }
            return result.ToArray();
        }

        private static readonly Dictionary<(Body, int), List<List<int>>> Levels = new Dictionary<(Body, int), List<List<int>>>();

        private static List<int> Level(Body body, List<int> piece, int budget)
        {
            if (!Levels.TryGetValue((body, piece[0]), out List<List<int>> levels))
            {
                var corner = new Dictionary<int, int>();
                var order = new List<int>();
                var triangles = new int[piece.Count];
                for (int i = 0; i < piece.Count; i++)
                {
                    if (!corner.TryGetValue(piece[i], out int to)) { corner[piece[i]] = to = order.Count; order.Add(piece[i]); }
                    triangles[i] = to;
                }
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.vertices = order.ConvertAll(i => body.Vertices[i]).ToArray();
                mesh.normals = order.ConvertAll(i => body.Normals[i]).ToArray();
                mesh.uv = order.ConvertAll(i => body.Uv[i]).ToArray();
                mesh.triangles = triangles;
                MeshLodUtility.GenerateMeshLods(mesh, -1);
                levels = new List<List<int>>();
                for (int level = 0; level < mesh.lodCount; level++)
                {
                    levels.Add(new List<int>(Array.ConvertAll(mesh.GetIndices(0, level, true), i => order[i])));
                }
                Object.DestroyImmediate(mesh);
                Levels[(body, piece[0])] = levels;
            }
            foreach (List<int> level in levels) if (level.Count / 3 <= budget) return level;
            return levels[levels.Count - 1];
        }

        private static List<List<int>> Pieces(Body body)
        {
            // Corners split for shading or colour still touch if they stand on the same spot.
            var spots = new Dictionary<Vector3Int, int>();
            var spot = new int[body.Vertices.Length];
            for (int i = 0; i < spot.Length; i++)
            {
                Vector3Int key = Vector3Int.RoundToInt(body.Vertices[i] * 20000f);
                if (!spots.TryGetValue(key, out int at)) spots[key] = at = spots.Count;
                spot[i] = at;
            }
            var group = new int[spots.Count];
            for (int i = 0; i < group.Length; i++) group[i] = i;
            int Root(int i) { while (group[i] != i) i = group[i] = group[group[i]]; return i; }
            for (int i = 0; i < body.Triangles.Length; i += 3)
            {
                int a = Root(spot[body.Triangles[i]]);
                group[Root(spot[body.Triangles[i + 1]])] = a;
                group[Root(spot[body.Triangles[i + 2]])] = a;
            }
            var pieces = new Dictionary<int, List<int>>();
            for (int i = 0; i < body.Triangles.Length; i += 3)
            {
                int root = Root(spot[body.Triangles[i]]);
                if (!pieces.TryGetValue(root, out List<int> piece)) pieces[root] = piece = new List<int>();
                for (int k = 0; k < 3; k++) piece.Add(body.Triangles[i + k]);
            }
            return new List<List<int>>(pieces.Values);
        }

        private static Body Read(string model)
        {
            if (Bodies.TryGetValue(model, out Body body)) return body;
            body = File.Exists($"{StatueRoot}/{model}.bytes") ? ReadStatue(model) : ReadRobot(model);
            Settle(body);
            Bodies[model] = body;
            return body;
        }

        // Feet on the floor, hips over the middle, and everyone the same height.
        private static void Settle(Body body)
        {
            float low = float.MaxValue;
            foreach (Vector3 v in body.Vertices) low = Mathf.Min(low, v.y);
            float scale = Height / (body.Top - low);
            Vector3 origin = new Vector3(body.Bones[0].Joint.x, low, body.Bones[0].Joint.z);
            for (int i = 0; i < body.Vertices.Length; i++) body.Vertices[i] = (body.Vertices[i] - origin) * scale;
            foreach (Bone bone in body.Bones) bone.Joint = (bone.Joint - origin) * scale;
        }

        // ------------------------------------------------------------------------------------ statues

        private static Body ReadStatue(string model)
        {
            using var file = new BinaryReader(File.OpenRead($"{StatueRoot}/{model}.bytes"));
            Vector3 Vector() => new Vector3(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
            if (new string(file.ReadChars(4)) != "SSC1") throw new FormatException(model);
            int corners = file.ReadInt32(), triangles = file.ReadInt32(), bones = file.ReadInt32();
            var body = new Body
            {
                Vertices = new Vector3[corners], Normals = new Vector3[corners], Uv = new Vector2[corners], Weights = new BoneWeight[corners], Triangles = new int[triangles * 3]
            };
            for (int i = 0; i < bones; i++)
            {
                string name = new string(file.ReadChars(file.ReadUInt16()));
                int parent = file.ReadInt32();
                Vector3 joint = Vector(), x = Vector(), y = Vector(), z = Vector(); // rows of a rotation
                Vector3 up = new Vector3(x.y, y.y, z.y), forward = new Vector3(x.z, y.z, z.z);
                body.Bones.Add(new Bone { Name = name, Parent = parent, Joint = joint, ToT = Quaternion.LookRotation(forward, up) });
            }
            for (int i = 0; i < corners; i++) body.Vertices[i] = Vector();
            for (int i = 0; i < corners; i++) body.Normals[i] = Vector();
            for (int i = 0; i < corners; i++) body.Uv[i] = new Vector2(file.ReadSingle(), file.ReadSingle());
            var bone = new int[corners * 4];
            for (int i = 0; i < bone.Length; i++) bone[i] = file.ReadInt32();
            for (int i = 0; i < corners; i++)
            {
                body.Weights[i] = new BoneWeight
                {
                    boneIndex0 = bone[i * 4], boneIndex1 = bone[i * 4 + 1], boneIndex2 = bone[i * 4 + 2], boneIndex3 = bone[i * 4 + 3],
                    weight0 = file.ReadSingle(), weight1 = file.ReadSingle(), weight2 = file.ReadSingle(), weight3 = file.ReadSingle()
                };
            }
            for (int i = 0; i < body.Triangles.Length; i++) body.Triangles[i] = file.ReadInt32();

            int head = body.Bones.FindIndex(b => b.Name == "Head");
            // Horns and crests stand above the skull, which the head's own joint gives away.
            float neck = body.Bones[head].Joint.y;
            body.Top = neck + (model == "samurai-mech" ? 0.17f : model == "cyber-samurai" ? 0.21f : 0.25f);
            return body;
        }

        // ------------------------------------------------------------------------------------ robots

        // Ours on the left; the pack's on the right, without its .L or .R. Every other bone joins the nearest of these above it.
        private static readonly Dictionary<string, string[]> RobotBones = new Dictionary<string, string[]>
        {
            { "Catherine", new[] { "Hips=Pelvis", "Spine=Stomach", "Chest=Chest", "Neck=Neck", "Head=Head", "UpperArm=Arm0", "LowerArm=Arm1", "Hand=Arm2", "UpperLeg=Leg0", "LowerLeg=Leg1", "Foot=Leg1*" } },
            { "Engie", new[] { "Hips=Pelvis", "Spine=Stomach", "Chest=Chest", "Neck=Neck", "Head=Head", "UpperArm=Arm0", "LowerArm=Arm1", "Hand=Hand", "UpperLeg=Leg0", "LowerLeg=Leg1", "Foot=Foot" } },
            { "Paperman", new[] { "Hips=Pelvis", "Spine=Stomach", "Chest=Chest", "Head=Head", "UpperArm=Arm0", "LowerArm=Arm1", "Hand=Hand", "UpperLeg=Leg0", "LowerLeg=Leg1", "Foot=Foot0" } },
            { "Robert", new[] { "Hips=Pelvis", "Spine=Stomach", "Chest=Chest", "Neck=Neck", "Head=Head", "UpperArm=Arm0", "LowerArm=Arm1", "Hand=Hand0", "UpperLeg=Leg0", "LowerLeg=Leg1", "Foot=Foot0" } }
        };

        // Made looking the other way.
        private static readonly string[] FacingAway = { };

        private static Body ReadRobot(string model)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>($"{RobotRoot}/Models/{model}.fbx");
            if (source == null) throw new FileNotFoundException(model);
            GameObject robot = Object.Instantiate(source);
            robot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            SkinnedMeshRenderer skin = robot.GetComponentInChildren<SkinnedMeshRenderer>();
            var body = new Body();

            // The skeleton, in our names.
            var named = new Dictionary<string, Transform>();
            foreach (Transform part in robot.GetComponentsInChildren<Transform>(true)) named[part.name] = part;
            var ours = new List<Transform>();
            var parents = new Dictionary<string, string>
            {
                { "Spine", "Hips" }, { "Chest", "Spine" }, { "Neck", "Chest" }, { "Head", "Neck" }, { "UpperArm", "Chest" }, { "LowerArm", "UpperArm" }, { "Hand", "LowerArm" },
                { "UpperLeg", "Hips" }, { "LowerLeg", "UpperLeg" }, { "Foot", "LowerLeg" }
            };
            foreach (string side in new[] { string.Empty, "Right", "Left" })
            {
                foreach (string line in RobotBones[model])
                {
                    string[] pair = line.Split('=');
                    bool limb = pair[0].Contains("Arm") || pair[0].Contains("Leg") || pair[0] == "Hand" || pair[0] == "Foot";
                    if (limb != (side.Length > 0)) continue;
                    string end = side == "Right" ? ".R" : side == "Left" ? ".L" : string.Empty;
                    string theirs = pair[1].EndsWith("*") ? pair[1].TrimEnd('*') + end + "_end" : pair[1] + end;
                    if (!named.TryGetValue(theirs, out Transform bone)) throw new FormatException($"{model} has no bone {theirs}");
                    string parent = parents.TryGetValue(pair[0], out string p) ? p : null;
                    if (parent == "Neck" && !body.Bones.Exists(b => b.Name == "Neck")) parent = "Chest";
                    int index = parent == null ? -1 : body.Bones.FindIndex(b => b.Name == parent || b.Name == side + parent);
                    body.Bones.Add(new Bone { Name = side + pair[0], Parent = index, Joint = bone.position });
                    ours.Add(bone);
                }
            }

            // Its corners where the skeleton holds them, and each one's bones folded into ours.
            Mesh mesh = PropMesh.Readable(skin.sharedMesh);
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4[] bind = mesh.bindposes;
            var moves = new Matrix4x4[bind.Length];
            var into = new int[bind.Length];
            for (int i = 0; i < bind.Length; i++)
            {
                moves[i] = skin.bones[i].localToWorldMatrix * bind[i];
                Transform up = skin.bones[i];
                while (up != null && !ours.Contains(up)) up = up.parent;
                into[i] = up != null ? ours.IndexOf(up) : 0;
            }
            body.Vertices = new Vector3[vertices.Length];
            body.Normals = new Vector3[vertices.Length];
            body.Weights = new BoneWeight[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                BoneWeight w = weights[i];
                var share = new Dictionary<int, float>();
                Vector3 at = Vector3.zero, normal = Vector3.zero;
                void Pull(int bone, float weight)
                {
                    if (weight <= 0f) return;
                    at += moves[bone].MultiplyPoint3x4(vertices[i]) * weight;
                    normal += moves[bone].MultiplyVector(normals[i]) * weight;
                    share.TryGetValue(into[bone], out float sofar);
                    share[into[bone]] = sofar + weight;
                }
                Pull(w.boneIndex0, w.weight0);
                Pull(w.boneIndex1, w.weight1);
                Pull(w.boneIndex2, w.weight2);
                Pull(w.boneIndex3, w.weight3);
                body.Vertices[i] = at;
                body.Normals[i] = normal.normalized;
                var most = new List<KeyValuePair<int, float>>(share);
                most.Sort((a, b) => b.Value.CompareTo(a.Value));
                var now = new BoneWeight { boneIndex0 = most[0].Key, weight0 = most[0].Value };
                if (most.Count > 1) { now.boneIndex1 = most[1].Key; now.weight1 = most[1].Value; }
                if (most.Count > 2) { now.boneIndex2 = most[2].Key; now.weight2 = most[2].Value; }
                body.Weights[i] = now;
            }
            body.Uv = mesh.uv;
            body.Triangles = mesh.triangles; // every part together: the glasses use the same picture
            Object.DestroyImmediate(mesh);

            // They must face the way everything else does.
            bool backwards = System.Array.IndexOf(FacingAway, model) >= 0;
            float highest = 0f;
            Quaternion about = backwards ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            for (int i = 0; i < body.Vertices.Length; i++)
            {
                body.Vertices[i] = about * body.Vertices[i];
                body.Normals[i] = about * body.Normals[i];
                highest = Mathf.Max(highest, body.Vertices[i].y);
            }
            foreach (Bone bone in body.Bones) bone.Joint = about * bone.Joint;
            // Right is the side the bones say it is, whichever way round the model was made.
            if (body.Bones.Find(b => b.Name == "RightUpperArm").Joint.x < 0f)
            {
                foreach (Bone bone in body.Bones)
                {
                    if (bone.Name.StartsWith("Right")) bone.Name = "Left" + bone.Name.Substring(5);
                    else if (bone.Name.StartsWith("Left")) bone.Name = "Right" + bone.Name.Substring(4);
                }
            }
            body.Top = highest;
            Straighten(body);
            Object.DestroyImmediate(robot);
            return body;
        }

        // Arms out to stand in a T. The legs already stand straight.
        private static void Straighten(Body body)
        {
            foreach (Bone bone in body.Bones)
            {
                bone.ToT = Quaternion.identity;
                string next = bone.Name.EndsWith("UpperArm") ? "LowerArm" : bone.Name.EndsWith("LowerArm") ? "Hand" : null;
                bool right = bone.Name.StartsWith("Right");
                if (next == null) continue;
                Bone end = body.Bones.Find(b => b.Name == (right ? "Right" : "Left") + next);
                bone.ToT = Quaternion.FromToRotation(end.Joint - bone.Joint, right ? Vector3.right : Vector3.left);
            }
            foreach (Bone bone in body.Bones)
            {
                if (bone.Name.EndsWith("Hand")) bone.ToT = body.Bones[bone.Parent].ToT;
            }
        }

        // ------------------------------------------------------------------------------------ colours

        /// <summary>
        /// The material for one look. <paramref name="paint"/> is given each pixel and how strongly it glows and answers
        /// its new colour.
        /// </summary>
        public static Material Paint(string model, string look, Func<Color, float, Color> paint, Color glow, Color edge, float glowStrength = 2.2f)
        {
            bool statue = File.Exists($"{StatueRoot}/{model}.bytes");
            string colourPath = statue ? $"{StatueRoot}/{model}_color.png" : $"{RobotRoot}/Textures/{model}/{model} Base Color.png";
            string glowPath = statue ? $"{StatueRoot}/{model}_glow.png" : $"{RobotRoot}/Textures/{model}/{model} Emission.png";
            Texture2D colour = Load(colourPath), light = Load(glowPath);
            Color[] pixels = colour.GetPixels(), lights = light.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                float shine = Mathf.Max(lights[i].r, lights[i].g, lights[i].b);
                Color c = paint(pixels[i], shine);
                pixels[i] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
                lights[i] = new Color(shine, shine, shine, 1f);
            }
            colour.SetPixels(pixels);
            light.SetPixels(lights);
            Texture2D painted = SavePicture(colour, $"{OutRoot}/Tex_{look}.png", statue);
            Texture2D mask = SavePicture(light, $"{OutRoot}/Glow_{model}.png", statue);

            string path = $"{OutRoot}/Mat_{look}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Shadow Strike/Character"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Shadow Strike/Character");
            material.SetTexture("_BaseMap", painted);
            material.SetTexture("_GlowMap", mask);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_GlowColor", glow * glowStrength);
            material.SetColor("_RimColor", edge);
            material.SetFloat("_RimPower", statue ? 2.6f : 4f);
            material.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Load(string path)
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!picture.LoadImage(File.ReadAllBytes(path))) throw new FormatException(path);
            return picture;
        }

        internal static Texture2D SavePicture(Texture2D picture, string path, bool smooth, int most = 1024)
        {
            byte[] png = picture.EncodeToPNG();
            Object.DestroyImmediate(picture);
            if (!File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), png))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            FilterMode filter = smooth ? FilterMode.Bilinear : FilterMode.Point; // a robot's picture is a chart of flat colours
            if (importer.filterMode != filter || importer.mipmapEnabled != smooth || importer.maxTextureSize != most)
            {
                importer.filterMode = filter;
                importer.mipmapEnabled = smooth;
                importer.maxTextureSize = most;
                importer.textureCompression = smooth ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
