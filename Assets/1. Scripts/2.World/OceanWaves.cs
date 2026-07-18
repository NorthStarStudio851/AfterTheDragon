using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class OceanWaves : MonoBehaviour
{
    public int resolution = 120;
    public float size = 2200f;
    public float waveHeight = 1.2f;
    public float waveLength = 60f;
    public float waveSpeed = 1f;

    private Mesh mesh;
    private Vector3[] baseVerts;
    private Vector3[] verts;

    void Start()
    {
        CreateMesh();
    }

    void Update()
    {
        float t = Time.time * waveSpeed;
        float k = 2f * Mathf.PI / waveLength;

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = baseVerts[i];
            float w1 = Mathf.Sin(k * (v.x + t * 8f));
            float w2 = Mathf.Sin(k * 0.7f * (v.z + t * 6f));
            float w3 = Mathf.Sin(k * 0.35f * (v.x + v.z + t * 10f));
            v.y = (w1 + w2 + w3) / 3f * waveHeight;
            verts[i] = v;
        }

        mesh.vertices = verts;
        mesh.RecalculateNormals();
    }

    void CreateMesh()
    {
        mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        int vertsPerLine = resolution + 1;
        baseVerts = new Vector3[vertsPerLine * vertsPerLine];
        Vector2[] uvs = new Vector2[baseVerts.Length];

        for (int z = 0; z < vertsPerLine; z++)
        {
            for (int x = 0; x < vertsPerLine; x++)
            {
                int i = z * vertsPerLine + x;
                float px = (x / (float)resolution - 0.5f) * size;
                float pz = (z / (float)resolution - 0.5f) * size;
                baseVerts[i] = new Vector3(px, 0f, pz);
                uvs[i] = new Vector2(x / (float)resolution, z / (float)resolution) * 40f;
            }
        }

        int[] tris = new int[resolution * resolution * 6];
        int tIndex = 0;
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int i = z * vertsPerLine + x;
                tris[tIndex++] = i;
                tris[tIndex++] = i + vertsPerLine;
                tris[tIndex++] = i + 1;
                tris[tIndex++] = i + 1;
                tris[tIndex++] = i + vertsPerLine;
                tris[tIndex++] = i + vertsPerLine + 1;
            }
        }

        verts = (Vector3[])baseVerts.Clone();
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.uv = uvs;
        mesh.RecalculateNormals();

        GetComponent<MeshFilter>().mesh = mesh;
    }
}