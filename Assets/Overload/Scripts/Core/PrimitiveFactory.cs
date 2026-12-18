using UnityEngine;
using UnityEngine.Rendering;

namespace Overload
{
    public static class PrimitiveFactory
    {
        public static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 localPos,
            Vector3 localScale, Quaternion localRot, Material material, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            var collider = go.GetComponent<Collider>();
            if (collider != null && !keepCollider)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(collider);
                }
                else
                {
                    Object.DestroyImmediate(collider);
                }
            }

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
            bool collider = false)
        {
            return Primitive(PrimitiveType.Cube, parent, name, pos, size, Quaternion.identity, mat, collider);
        }

        public static GameObject Cylinder(Transform parent, string name, Vector3 pos, float radius, float height,
            Material mat, bool collider = false, Quaternion? rot = null)
        {
            return Primitive(PrimitiveType.Cylinder, parent, name, pos,
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), rot ?? Quaternion.identity, mat, collider);
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 pos, float diameter, Material mat,
            bool collider = false)
        {
            return Primitive(PrimitiveType.Sphere, parent, name, pos, Vector3.one * diameter, Quaternion.identity, mat,
                collider);
        }

        public static GameObject Capsule(Transform parent, string name, Vector3 pos, float radius, float height,
            Material mat, bool collider = false, Quaternion? rot = null)
        {
            return Primitive(PrimitiveType.Capsule, parent, name, pos,
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), rot ?? Quaternion.identity, mat, collider);
        }

        public static GameObject Quad(Transform parent, string name, Vector3 pos, Vector2 size, Quaternion rot,
            Material mat)
        {
            return Primitive(PrimitiveType.Quad, parent, name, pos, new Vector3(size.x, size.y, 1f), rot, mat);
        }

        public static Mesh CreateOctagonMesh(float radius, float uvScale = 1f)
        {
            var mesh = new Mesh { name = "Octagon Floor" };
            var vertices = new Vector3[9];
            var uvs = new Vector2[9];
            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < 8; i++)
            {
                float angle = Mathf.Deg2Rad * (22.5f + i * 45f);
                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;
                vertices[i + 1] = new Vector3(x, 0f, z);
                uvs[i + 1] = new Vector2(0.5f + x / (radius * 2f) * uvScale,
                    0.5f + z / (radius * 2f) * uvScale);
            }

            var triangles = new int[8 * 3];
            for (int i = 0; i < 8; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % 8 + 1;
                triangles[i * 3 + 2] = i + 1;
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static LineRenderer Line(GameObject host, Material material, float width, bool loop = false)
        {
            var line = host.AddComponent<LineRenderer>();
            line.material = material;
            line.startWidth = width;
            line.endWidth = width;
            line.widthMultiplier = 1f;
            line.useWorldSpace = true;
            line.loop = loop;
            line.numCapVertices = 4;
            line.numCornerVertices = 4;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 0;
            return line;
        }

        public static void SetCircle(LineRenderer line, Vector3 center, float radius, int segments)
        {
            line.loop = true;
            line.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }

        public static void SetArc(LineRenderer line, Vector3 center, Vector3 forward, float radius, float arcDegrees,
            int segments)
        {
            line.loop = false;
            line.positionCount = segments + 1;
            float half = arcDegrees * 0.5f;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)segments) * Mathf.Deg2Rad;
                Vector3 dir = Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.up) * forward;
                line.SetPosition(i, center + dir * radius + Vector3.up * 0.08f);
            }
        }

        public static void SetMaterialRecursive(GameObject root, Material material)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = material;
            }
        }
    }
}
