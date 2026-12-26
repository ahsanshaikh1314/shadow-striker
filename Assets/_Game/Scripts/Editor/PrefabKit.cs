using ShadowStrike.Guards;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.Rendering;

namespace ShadowStrike.Editor
{
    /// <summary>Small pieces more than one kind of prefab is made with.</summary>
    internal static class PrefabKit
    {
        internal static Mesh LoadMesh(string assetName)
        {
            return AssetDatabase.LoadAssetAtPath<Mesh>($"{ShadowStrikeAssetBuilder.MeshesRoot}/{assetName}");
        }

        // A flat pulsing ring, off until something turns it on.
        internal static GameObject CreateRing(string name, Transform parent, Material material, float inner, float outer,
            float pulseSpeed = 8f, float pulseAmount = 0.08f)
        {
            GameObject ring = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(TargetRingVisual));
            ring.transform.SetParent(parent, false);
            ring.GetComponent<MeshRenderer>().sharedMaterial = material;
            SerializedObject so = new SerializedObject(ring.GetComponent<TargetRingVisual>());
            so.FindProperty("innerRadius").floatValue = inner;
            so.FindProperty("outerRadius").floatValue = outer;
            so.FindProperty("pulseSpeed").floatValue = pulseSpeed;
            so.FindProperty("pulseScaleAmount").floatValue = pulseAmount;
            so.ApplyModifiedPropertiesWithoutUndo();
            ring.SetActive(false);
            return ring;
        }

        internal static GameObject CreateMeshPart(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Vector3 localScale)
        {
            GameObject obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return obj;
        }

        internal static void CreateBlobShadow(Transform parent, Material shadowMat, float diameter)
        {
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "BlobShadow";
            Object.DestroyImmediate(shadow.GetComponent<Collider>());
            shadow.transform.SetParent(parent, false);
            shadow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = new Vector3(diameter, diameter, 1f);
            MeshRenderer mr = shadow.GetComponent<MeshRenderer>();
            mr.sharedMaterial = shadowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        internal static void SetLayerRecursive(GameObject obj, int layer)
        {
            if (layer < 0)
            {
                return;
            }
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
        }
    }
}
