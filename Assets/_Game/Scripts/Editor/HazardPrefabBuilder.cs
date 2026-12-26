using ShadowStrike.Core;
using ShadowStrike.Guards;
using ShadowStrike.Hazards;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.Rendering;

namespace ShadowStrike.Editor
{
    /// <summary>Turrets and their floor switches, lasers and hiding spots.</summary>
    internal static class HazardPrefabBuilder
    {
        /// <summary>A floor plate wired to turrets, with the wires drawn along the floor.</summary>
        internal static TurretSwitch CreateSwitch(Transform parent, Vector3 position, System.Collections.Generic.List<TurretHazard> wired)
        {
            Material live = MaterialBuilder.CreateUnlitMaterial("Mat_Switch.mat", new Color(0.3f, 0.55f, 1f, 1f), transparent: false);
            Material used = MaterialBuilder.CreateUnlitMaterial("Mat_SwitchUsed.mat", new Color(0.3f, 0.33f, 0.4f, 1f), transparent: false);

            GameObject root = new GameObject("TurretSwitch");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            FlatBlock("Plate", root.transform, live, position + Vector3.up * 0.04f, new Vector3(1.1f, 0.08f, 1.1f));
            foreach (TurretHazard turret in wired)
            {
                Vector3 to = turret.transform.position;
                Vector3 corner = new Vector3(to.x, 0f, position.z);
                Wire(root.transform, live, position, corner);
                Wire(root.transform, live, corner, to);
            }

            TurretSwitch component = root.AddComponent<TurretSwitch>();
            SerializedObject so = new SerializedObject(component);
            SerializedProperty list = so.FindProperty("turrets");
            list.arraySize = wired.Count;
            for (int i = 0; i < wired.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = wired[i];
            so.FindProperty("liveMaterial").objectReferenceValue = live;
            so.FindProperty("usedMaterial").objectReferenceValue = used;
            so.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        private static void Wire(Transform parent, Material material, Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            if (delta.magnitude < 0.05f) return;
            Renderer wire = FlatBlock("Wire", parent, material, (from + to) * 0.5f + Vector3.up * 0.02f, new Vector3(0.08f, 0.03f, delta.magnitude));
            wire.transform.rotation = Quaternion.LookRotation(delta);
        }

        private static Renderer FlatBlock(string name, Transform parent, Material material, Vector3 position, Vector3 size)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.transform.SetParent(parent, false);
            block.transform.position = position;
            block.transform.localScale = size;
            MeshRenderer renderer = block.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private const string SpiderPath = "Assets/_Game/ArtSource/SpiderBot.fbx";

        internal static void BuildTurretPrefab(Material sharedMat, Projectile projectile)
        {
            GuardSettings settings = GuardDataBuilder.CreateOrUpdateGuardSettings("TurretSettings.asset", isGunner: true, isBoss: false);
            settings.visionRange = FloorPlan.TurretRange;
            settings.visionHalfAngle = FloorPlan.TurretHalfAngle;
            EditorUtility.SetDirty(settings);
            WeaponSettings weapon = GuardDataBuilder.KindWeapon("TurretWeapon.asset", 15, 7f);
            Material coneMat = MaterialBuilder.CreateSightMaterial("Mat_Cone_Turret.mat", new Color(0.3f, 0.55f, 1f, 0.3f));

            GameObject root = new GameObject("Turret");
            root.tag = GameTagsAndLayers.TagHazard;
            VisionSensor sensor = root.AddComponent<VisionSensor>();
            SerializedObject sensorSo = new SerializedObject(sensor);
            sensorSo.FindProperty("settings").objectReferenceValue = settings;
            sensorSo.FindProperty("obstacleLayerMask").intValue = 1 << LayerMask.NameToLayer(GameTagsAndLayers.LayerObstacle);
            sensorSo.ApplyModifiedPropertiesWithoutUndo();

            // Its legs and body stay where they stand; the head and its eye turn with the sweep.
            var eye = new Color(0.3f, 0.6f, 1f);
            Color? Paint(string material) => material.StartsWith("Light") ? PropMesh.Matt("#4E5A78") : material.StartsWith("Dark") ? PropMesh.Matt("#1C2132") : PropMesh.Glow(eye);
            Bounds size = new PropMesh().Model(SpiderPath, Matrix4x4.identity, spot => Color.white).Bounds;
            float scale = 1.45f / Mathf.Max(size.size.x, size.size.z);
            // It sits on a post, so that its eye can be seen over the walls it stands behind.
            const float Perch = 0.7f;
            Matrix4x4 at = Matrix4x4.Translate(Vector3.up * Perch) * Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Translate(-new Vector3(size.center.x, size.min.y, size.center.z));
            GameObject stand = PropMesh.Place("Stand", root.transform, new PropMesh()
                .Model(SpiderPath, at, spot => spot.Part == "Head" ? null : Paint(spot.Material))
                .Tube(new Vector3(0f, Perch * 0.5f, 0f), 0.24f, 0.17f, Perch, PropMesh.Matt("#262C3D"))
                .Tube(new Vector3(0f, 0.06f, 0f), 0.42f, 0.36f, 0.12f, PropMesh.Matt("#1A1F2D"))
                .Tube(new Vector3(0f, Perch - 0.04f, 0f), 0.5f, 0.62f, 0.09f, PropMesh.Matt("#333B50"))
                .Ring(new Vector3(0f, Perch - 0.14f, 0f), 0.24f, 0.04f, PropMesh.Glow(eye), sides: 8).Save("Prop_SpiderBody"), Vector3.zero, Quaternion.identity, Vector3.one);
            PropMesh.Place("Head", root.transform, new PropMesh()
                .Model(SpiderPath, at, spot => spot.Part == "Head" ? Paint(spot.Material) : null).Save("Prop_SpiderHead"), Vector3.zero, Quaternion.identity, Vector3.one);
            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 1f, 0.5f);

            GameObject coneObj = new GameObject("VisionCone", typeof(MeshFilter), typeof(MeshRenderer), typeof(VisionConeVisual));
            coneObj.transform.SetParent(root.transform, false);
            coneObj.GetComponent<MeshRenderer>().sharedMaterial = coneMat;
            VisionConeVisual cone = coneObj.GetComponent<VisionConeVisual>();
            SerializedObject coneSo = new SerializedObject(cone);
            coneSo.FindProperty("sensor").objectReferenceValue = sensor;
            coneSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject so = new SerializedObject(root.AddComponent<TurretHazard>());
            so.FindProperty("cone").objectReferenceValue = cone;
            so.FindProperty("projectilePrefab").objectReferenceValue = projectile;
            so.FindProperty("weapon").objectReferenceValue = weapon;
            so.FindProperty("muzzle").objectReferenceValue = muzzle.transform;
            so.FindProperty("telegraphMaterial").objectReferenceValue = ShadowStrikeAssetBuilder.TelegraphMaterial;
            so.FindProperty("stand").objectReferenceValue = stand.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/Turret.prefab");
            Object.DestroyImmediate(root);
        }

        internal static void BuildLaserPrefab(string prefabName, Material sharedMat, Material laserMat, bool isOscillating)
        {
            GameObject root = new GameObject(isOscillating ? "Laser_Oscillating" : "Laser_Static");
            root.tag = GameTagsAndLayers.TagHazard;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(0.24f, 1.3f, 3.6f);

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "LaserBeam";
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            beam.transform.localScale = new Vector3(0.12f, 0.12f, 3.6f);
            MeshRenderer beamMr = beam.GetComponent<MeshRenderer>();
            beamMr.sharedMaterial = laserMat;
            beamMr.shadowCastingMode = ShadowCastingMode.Off;

            // A thinner thread below the main beam shows that ducking is no way past.
            Material thread = laserMat;
            GameObject low = PlanGeometry.Primitive("LowBeam", PrimitiveType.Cube, root.transform, thread, new Vector3(0f, 0.38f, 0f), new Vector3(0.05f, 0.05f, 3.6f));
            low.GetComponent<MeshRenderer>().receiveShadows = false;
            PropMesh.Place("EmitterA", root.transform, StageKit.Emitter(), new Vector3(0f, 0f, -1.85f), Quaternion.identity, Vector3.one);
            PropMesh.Place("EmitterB", root.transform, StageKit.Emitter(), new Vector3(0f, 0f, 1.85f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);

            LaserHazard hazard = root.AddComponent<LaserHazard>();
            SerializedObject so = new SerializedObject(hazard);
            so.FindProperty("isOscillating").boolValue = isOscillating;
            so.FindProperty("oscillationOffset").vector3Value = new Vector3(2.2f, 0f, 0f);
            so.FindProperty("oscillationPeriod").floatValue = 2.0f;
            so.FindProperty("plainMaterial").objectReferenceValue = laserMat;
            so.FindProperty("alarmMaterial").objectReferenceValue = ShadowStrikeAssetBuilder.AlarmLaserMaterial;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/{prefabName}");
            Object.DestroyImmediate(root);
        }

        internal static void BuildHidingSpotPrefab(Material sharedMat, Material ringMat)
        {
            GameObject root = new GameObject("HidingSpot");
            root.tag = GameTagsAndLayers.TagHidingSpot;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.85f, 0f);
            col.size = new Vector3(1.8f, 1.7f, 1.8f); // as far as the steam is seen to reach

            PropMesh.Place("Grate", root.transform, StageKit.Vent(), Vector3.zero, Quaternion.identity, Vector3.one, sharedMat);
            StageKit.Steam(root.transform);

            // Waist high, where the low walls beside a vent do not cover it. Vents stand against walls whose
            // far side is 1.25 m away, so a larger ring would come out through them.
            GameObject highlight = PrefabKit.CreateRing("ActiveHighlight", root.transform, ringMat, 1.07f, 1.21f, pulseSpeed: 3f, pulseAmount: 0.02f);
            highlight.transform.localPosition = new Vector3(0f, 1f, 0f);

            HidingSpot spot = root.AddComponent<HidingSpot>();
            SerializedObject so = new SerializedObject(spot);
            so.FindProperty("activeHighlight").objectReferenceValue = highlight;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{ShadowStrikeAssetBuilder.PrefabsRoot}/HidingSpot.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
