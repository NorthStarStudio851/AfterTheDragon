using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{

    public Terrain terrain;
    public LayerMask waterMask;
    public float clearRadius = 6f;
    public float maxSlope = 25f;
    public int maxAttempts = 500;

    void Start()
    {
        CharacterController controller = GetComponent<CharacterController>();

        for(int attempt = 0; attempt < maxAttempts; attempt++){

            float x = Random.Range(0, terrain.terrainData.size.x);
            float z = Random.Range(0, terrain.terrainData.size.z);

            Vector3 pos = terrain.transform.position + new Vector3(x, 0f, z);
            pos.y       = terrain.SampleHeight(pos)  + terrain.transform.position.y;

            float slope = terrain.terrainData.GetSteepness(x/terrain.terrainData.size.x,z / terrain.terrainData.size.z);
            if (slope>maxSlope)
            {
                continue;
            }

            if(Physics.CheckSphere(pos, 1f, waterMask))
            {
                continue;
            }

            bool free = true;
            foreach (Vector3 p in VegetationGenerator.allPositions)
            {
                if (Vector3.Distance(pos, p)< clearRadius)
                {
                    free = false;
                    break;
                }
            }

            if(!free)
            {
                continue;
            }

                controller.enabled = false;
                transform.position = pos + Vector3.up * 2f;
                controller.enabled = true;

                Debug.Log("Spawn found from try : " + (attempt + 1));
            {
                return;    
            }
        }
            Debug.LogWarning("I did't found any space");

        }
    }

    

