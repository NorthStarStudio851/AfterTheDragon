using UnityEngine;

public class WaterFlow : MonoBehaviour{

        public float speedX = 0f;
        public float speedY = 0.05f;

        private Renderer rend;

    void Start()
    {
        rend = GetComponent<Renderer>();
    }

    
    void Update()
    {
        rend.material.mainTextureOffset = new Vector2(Time.time * speedX, Time.time * speedY);         
    }
}
