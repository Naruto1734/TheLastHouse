using UnityEngine;

namespace TheLastHouse.World
{
    /// <summary>
    /// Fast procedural 3D geometry helper. Uses Unity primitives with shared URP Lit materials
    /// and real BoxColliders so every wall, floor, stair and prop has collision and shadows.
    /// Replace individual meshes with Blender GLB assets later without changing gameplay code.
    /// </summary>
    public static class GeometryFactory
    {
        public static Material Lit(string name, Color color, float metallic = 0f, float smoothness = 0.15f, Color? emission = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.name = name;
            mat.color = color;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.SetColor("_EmissionColor", emission.Value);
            }
            return mat;
        }

        public static GameObject Shape(string name, PrimitiveType type, Vector3 localPos, Vector3 size,
            Material mat, Transform parent, bool isStaticGeometry = true, int layer = 0)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.layer = layer;
            go.isStatic = isStaticGeometry;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.material = mat;
                mr.castShadows = true;
                mr.receiveShadows = true;
            }
            return go;
        }

        public static GameObject Box(string name, Vector3 pos, Vector3 size, Material mat, Transform parent,
            bool isStaticGeometry = true, int layer = 0)
        {
            return Shape(name, PrimitiveType.Cube, pos, size, mat, parent, isStaticGeometry, layer);
        }

        public static GameObject Cylinder(string name, Vector3 pos, Vector3 size, Material mat, Transform parent)
        {
            return Shape(name, PrimitiveType.Cylinder, pos, size, mat, parent, true, 0);
        }

        public static GameObject Sphere(string name, Vector3 pos, Vector3 size, Material mat, Transform parent, bool isStaticGeometry = true, int layer = 0)
        {
            return Shape(name, PrimitiveType.Sphere, pos, size, mat, parent, isStaticGeometry, layer);
        }

        /// <summary>
        /// Creates a wall segment with a real doorway opening and a hinged 3D door leaf.
        /// Doorway width 1.7m, height 2.35m.
        /// </summary>
        public static Transform WallWithDoor(Transform parent, string tagName, Vector3 center, float length,
            float height, float thickness, Material wallMat, Material doorMat, float doorAngleY = 0f,
            bool alongX = true, bool addDoor = true, int interactLayer = 8, float doorWidth = 1.7f)
        {
            float sideLen = (length - doorWidth) * 0.5f;
            float doorHeight = 2.35f;
            float lintelHeight = height - doorHeight;
            Vector3 along = alongX ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f);
            Vector3 perp = alongX ? new Vector3(0f, 0f, 1f) : new Vector3(1f, 0f, 0f);
            Vector3 sideSize = alongX ? new Vector3(sideLen, height, thickness) : new Vector3(thickness, height, sideLen);
            Vector3 lintelSize = alongX ? new Vector3(doorWidth, lintelHeight, thickness) : new Vector3(thickness, lintelHeight, doorWidth);

            if (sideLen > 0.05f)
            {
                Box(tagName + "_WallL", center - along * (doorWidth * 0.5f + sideLen * 0.5f), sideSize, wallMat, parent);
                Box(tagName + "_WallR", center + along * (doorWidth * 0.5f + sideLen * 0.5f), sideSize, wallMat, parent);
            }
            Box(tagName + "_Lintel", center + Vector3.up * (doorHeight + lintelHeight * 0.5f - height * 0.5f), lintelSize, wallMat, parent);

            if (!addDoor) return null;

            GameObject hinge = new GameObject(tagName + "_DoorHinge");
            hinge.transform.SetParent(parent, false);
            hinge.transform.localPosition = center - along * (doorWidth * 0.5f) + Vector3.up * (-height * 0.5f + doorHeight * 0.5f);
            hinge.transform.localRotation = Quaternion.Euler(0f, doorAngleY, 0f);

            Vector3 leafSize = alongX ? new Vector3(doorWidth * 0.96f, doorHeight * 0.96f, 0.11f) : new Vector3(0.11f, doorHeight * 0.96f, doorWidth * 0.96f);
            Vector3 leafPos = along * (doorWidth * 0.48f);
            GameObject leaf = Box(tagName + "_DoorLeaf", leafPos, leafSize, doorMat, hinge.transform, false, interactLayer);
            Box(tagName + "_DoorHandle", leafPos + along * (doorWidth * 0.36f) + perp * 0.09f,
                new Vector3(0.08f, 0.08f, 0.08f), wallMat, hinge.transform, false, interactLayer);
            return hinge.transform;
        }

        /// <summary>Builds a walkable staircase out of individual solid steps.</summary>
        public static void Stairs(Transform parent, string name, Vector3 bottom, Vector3 direction,
            int steps, float totalRise, float totalRun, Material mat)
        {
            Vector3 horiz = direction.normalized;
            float stepRise = totalRise / steps;
            float stepRun = totalRun / steps;
            for (int i = 0; i < steps; i++)
            {
                Vector3 pos = bottom + horiz * (stepRun * (i + 0.5f)) + Vector3.up * (stepRise * (i + 0.5f));
                Vector3 size = Mathf.Abs(horiz.x) > Mathf.Abs(horiz.z)
                    ? new Vector3(stepRun + 0.04f, stepRise * (i + 1f), 2.2f)
                    : new Vector3(2.2f, stepRise * (i + 1f), stepRun + 0.04f);
                Box(name + "_Step" + i, pos, size, mat, parent);
            }
        }

        /// <summary>Window frame with dim emissive glass for moonlight silhouette.</summary>
        public static void Window(Transform parent, string name, Vector3 pos, bool alongX,
            Material frameMat, Material glassMat)
        {
            Vector3 size = alongX ? new Vector3(1.3f, 1.5f, 0.12f) : new Vector3(0.12f, 1.5f, 1.3f);
            Box(name + "_Frame", pos, size, frameMat, parent);
            Vector3 glassSize = alongX ? new Vector3(1.12f, 1.32f, 0.14f) : new Vector3(0.14f, 1.32f, 1.12f);
            Box(name + "_Glass", pos, glassSize, glassMat, parent, true, 0);
        }

        public static void Chair(Transform parent, string name, Vector3 pos, float yaw, Material wood)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box(name + "_Seat", new Vector3(0, 0.46f, 0), new Vector3(0.48f, 0.07f, 0.48f), wood, root.transform);
            Box(name + "_Back", new Vector3(0, 0.88f, -0.21f), new Vector3(0.48f, 0.78f, 0.07f), wood, root.transform);
            Box(name + "_Leg1", new Vector3(-0.2f, 0.23f, -0.2f), new Vector3(0.07f, 0.46f, 0.07f), wood, root.transform);
            Box(name + "_Leg2", new Vector3(0.2f, 0.23f, -0.2f), new Vector3(0.07f, 0.46f, 0.07f), wood, root.transform);
            Box(name + "_Leg3", new Vector3(-0.2f, 0.23f, 0.2f), new Vector3(0.07f, 0.46f, 0.07f), wood, root.transform);
            Box(name + "_Leg4", new Vector3(0.2f, 0.23f, 0.2f), new Vector3(0.07f, 0.46f, 0.07f), wood, root.transform);
        }

        public static void Table(Transform parent, string name, Vector3 pos, Material wood)
        {
            Box(name + "_Top", pos + Vector3.up * 0.78f, new Vector3(1.35f, 0.08f, 0.85f), wood, parent);
            Box(name + "_Leg1", pos + new Vector3(-0.58f, 0.39f, -0.34f), new Vector3(0.09f, 0.78f, 0.09f), wood, parent);
            Box(name + "_Leg2", pos + new Vector3(0.58f, 0.39f, -0.34f), new Vector3(0.09f, 0.78f, 0.09f), wood, parent);
            Box(name + "_Leg3", pos + new Vector3(-0.58f, 0.39f, 0.34f), new Vector3(0.09f, 0.78f, 0.09f), wood, parent);
            Box(name + "_Leg4", pos + new Vector3(0.58f, 0.39f, 0.34f), new Vector3(0.09f, 0.78f, 0.09f), wood, parent);
        }

        public static void DeadTree(Transform parent, string name, Vector3 pos, float scale, Material bark)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            Cylinder(name + "_Trunk", new Vector3(0, 2.2f * scale, 0), new Vector3(0.34f * scale, 4.4f * scale, 0.34f * scale), bark, root.transform);
            Cylinder(name + "_BranchA", new Vector3(0.7f * scale, 3.6f * scale, 0), new Vector3(0.14f * scale, 1.9f * scale, 0.14f * scale), bark, root.transform).transform.localEulerAngles = new Vector3(0, 0, -48f);
            Cylinder(name + "_BranchB", new Vector3(-0.8f * scale, 3.1f * scale, 0.3f * scale), new Vector3(0.12f * scale, 1.7f * scale, 0.12f * scale), bark, root.transform).transform.localEulerAngles = new Vector3(22f, 0, 52f);
            Cylinder(name + "_BranchC", new Vector3(0.1f * scale, 4.4f * scale, -0.6f * scale), new Vector3(0.10f * scale, 1.4f * scale, 0.10f * scale), bark, root.transform).transform.localEulerAngles = new Vector3(-44f, 0, 12f);
        }
    }
}
