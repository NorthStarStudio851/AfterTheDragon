using UnityEngine;
using System.Collections.Generic;

public class VegetationGenerator : MonoBehaviour
{
    public GameObject[] prefabs;
    public Terrain terrain;
    public Transform player;

    public int treeCount = 150;
    public int maxAttempts = 1000;

    public float minHeight = 1f;
    public float maxHeight = 40f;
    public float maxSlope  = 30f;
    public float spawnClearRadius = 20f;
    public float minTreeDistance = 4f;

    public LayerMask waterMak;

    private List<Vector3> placedTrees = new List<Vector3>();

    void Start()
    {
        Generate();
    }

    void Generate()
    {
        int planted = 0;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            if(planted >= treeCount)
            {
                break;
            }
            float x = Random.Range(0f, terrain.terrainData.size.x);
            float z = Random.Range(0f, terrain.terrainData.size.z);

            Vector3 pos = terrain.transform.position + new Vector3(x, 0f,z);
            pos.y = terrain.SampleHeight(pos) + terrain.transform.position.y;

            if(pos.y < minHeight || pos.y > maxHeight)
            {
                continue;
            }

            float slope = terrain.terrainData.GetSteepness(x / terrain.terrainData.size.x,z / terrain.terrainData.size.z);
            if (slope > maxSlope)
            {
                continue;
            }
if (player != null && Vector3.Distance(pos, player.position) < spawnClearRadius)
            {
                continue;
            }

            bool tooClose = false;
            foreach (Vector3 other in placedTrees)
            {
                if (Vector3.Distance (pos, other) < minTreeDistance)
                {
                    tooClose = true;
                    break;
                
                }
            }

            if (tooClose)
            {
                continue;
            }

            if (Physics.CheckSphere(pos, 0.5f, waterMak))
            {
                continue;
            }

            GameObject chosenPrefab = prefabs[Random.Range(0, prefabs.Length)];

            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject tree = Instantiate(chosenPrefab, pos, rot, transform);
            tree.transform.localScale = Vector3.one * Random.Range (0.8f , 1.3f);

            placedTrees.Add(pos);
            planted++;
        }
            Debug.Log("The forest has been planted: " + planted + "trees");

    }
}
