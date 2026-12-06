
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class PEEKClothWrapBand : MonoBehaviour
{
    public Transform clothSphere;
    public Material clothMaterial;

    public Vector3 wrapAxis = Vector3.forward;

    [Range(-0.4f, 0.4f)]
    public float planeOffset = 0f;

    public float bandWidth = 0.008f;
    public float surfaceOffset = 0.0015f;
    public int segments = 96;

    private Mesh generatedMesh;

    private void OnEnable()
    {
        Build();
    }

    private void OnValidate()
    {
        if (clothSphere != null)
            Build();
    }

    public void Build()
    {
        if (!clothSphere) return;

        if (clothSphere.parent != transform.parent)
        {
            Debug.LogWarning("Cloth band and sphere must share the same parent.");
            return;
        }

        Vector3 axis = wrapAxis.normalized;
        if (axis.sqrMagnitude < 0.001f)
            axis = Vector3.forward;

        Vector3 u = Vector3.Cross(axis, Vector3.up);

        if (u.sqrMagnitude < 0.001f)
            u = Vector3.Cross(axis, Vector3.right);

        u.Normalize();
        Vector3 v = Vector3.Cross(axis, u).normalized;

        Vector3 radii = clothSphere.localScale * 0.5f;
        radii = new Vector3(
            Mathf.Max(Mathf.Abs(radii.x), 0.0001f),
            Mathf.Max(Mathf.Abs(radii.y), 0.0001f),
            Mathf.Max(Mathf.Abs(radii.z), 0.0001f)
        );

        float offset = Mathf.Clamp(planeOffset, -0.45f, 0.45f);
        float ringRadius = Mathf.Sqrt(1f - offset * offset);

        Vector3 center = clothSphere.localPosition;

        int count = Mathf.Max(segments, 24);

        Vector3[] vertices = new Vector3[(count + 1) * 2];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[count * 6];

        Transform parent = transform.parent;

        for (int i = 0; i <= count; i++)
        {
            float angle = i / (float)count * Mathf.PI * 2f;

            Vector3 radial =
                axis * offset +
                (u * Mathf.Cos(angle) + v * Mathf.Sin(angle))
                * ringRadius;

            Vector3 tangent =
                Vector3.Scale(
                    (-u * Mathf.Sin(angle) + v * Mathf.Cos(angle))
                    * ringRadius, radii
                );

            Vector3 normal = new Vector3(
                radial.x / radii.x,
                radial.y / radii.y,
                radial.z / radii.z
            ).normalized;

            Vector3 side = Vector3.Cross(normal, tangent).normalized;

            Vector3 point = center + Vector3.Scale(radial, radii);

            Vector3 p0 = point - side * bandWidth * 0.5f
                         + normal * surfaceOffset;

            Vector3 p1 = point + side * bandWidth * 0.5f
                         + normal * surfaceOffset;

            Vector3 world0 = parent
                ? parent.TransformPoint(p0) : p0;

            Vector3 world1 = parent
                ? parent.TransformPoint(p1) : p1;

            vertices[i * 2] = transform.InverseTransformPoint(world0);
            vertices[i * 2 + 1] = transform.InverseTransformPoint(world1);

            uv[i * 2] = new Vector2(i / (float)count, 0);
            uv[i * 2 + 1] = new Vector2(i / (float)count, 1);
        }

        int t = 0;

        for (int i = 0; i < count; i++)
        {
            int a = i * 2;
            int b = a + 1;
            int c = a + 2;
            int d = a + 3;

            triangles[t++] = a;
            triangles[t++] = c;
            triangles[t++] = b;

            triangles[t++] = b;
            triangles[t++] = c;
            triangles[t++] = d;
        }

        if (generatedMesh == null)
        {
            generatedMesh = new Mesh();
            generatedMesh.name = name + "_GeneratedMesh";
        }

        generatedMesh.Clear();
        generatedMesh.vertices = vertices;
        generatedMesh.uv = uv;
        generatedMesh.triangles = triangles;
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = generatedMesh;

        if (clothMaterial)
            GetComponent<MeshRenderer>().sharedMaterial = clothMaterial;

        MeshCollider collider = GetComponent<MeshCollider>();
        collider.sharedMesh = null;
        collider.sharedMesh = generatedMesh;
    }
}
