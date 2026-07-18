using UnityEngine;

public class DayNightCycle : MonoBehaviour
{

    public Light sun;
    public float dayLenghtMinutes = 2f;
    public Material moonMaterial;
    public Material starMaterial;

    private GameObject stars;
    private ParticleSystem starsPs;
    private ParticleSystem.Particle[] starParticles;
    private ParticleSystemRenderer starsRenderer;

    private Light moonLight;
    private GameObject moonDisc;

    void Start()
    {
        CreateStars();
        CreateMoon();
    }
  
    void Update()
    {

            float rotationSpeed = 360f / (dayLenghtMinutes * 60f);
            sun.transform.Rotate(rotationSpeed * Time.deltaTime, 0f, 0f);

            float dayFactor = Mathf.Clamp01(-sun.transform.forward.y);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.15f, 1f, dayFactor);

            sun.intensity = Mathf.Lerp(0.05f, 1.2f, dayFactor);
            moonLight.intensity = Mathf.Lerp(0.35f, 0f, dayFactor);

            moonLight.transform.rotation = Quaternion.LookRotation(-sun.transform.forward);

            moonDisc.transform.position = Camera.main.transform.position + sun.transform.forward * 450f;
            moonDisc.transform.LookAt(Camera.main.transform.position);
            moonDisc.transform.Rotate(0f, 180f, 0f);


           starsRenderer.enabled = dayFactor < 0.2f;
           if(starsRenderer.enabled)
           {
            TwinckleStars();
           }
    }

    void TwinckleStars()
    {
        int count = starsPs.GetParticles(starParticles);

        for(int i = 0; i < count; i++)
        {
            float sclipire = Mathf.PingPong(Time.time * 0.8f + i * 0.37f, 1f);
            starParticles[i].startColor = new Color (1f, 1f, 1f, Mathf.Lerp(0.15f, 1f, sclipire));
        }
            starsPs.SetParticles(starParticles, count);
    }
    
    void CreateStars()
    {
        stars = new GameObject("Stars");

        ParticleSystem ps = stars.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.startLifetime = 999999f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve (1f, 3f);
        main.startColor = Color.white;
        main.maxParticles = 1000;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 400f;
        shape.radiusThickness = 0f;

        var psr = stars.GetComponent<ParticleSystemRenderer>();
        psr.material = starMaterial;
        
        ps.Emit(700);

        starsPs = ps;
        starParticles = new ParticleSystem.Particle[main.maxParticles];
        starsRenderer = psr;
        
    }

    void CreateMoon()
    {
        GameObject moonGO = new GameObject("MoonLight");
        moonLight = moonGO.AddComponent<Light>();
        moonLight.type = LightType.Directional;
        moonLight.color = new Color(0.6f, 0.7f, 1f);
        moonLight.intensity = 3.5f;

        moonDisc = GameObject.CreatePrimitive(PrimitiveType.Quad);
        moonDisc.name = "MoonDisc";
        Destroy(moonDisc.GetComponent<Collider>());
        moonDisc.GetComponent<MeshRenderer>().material = moonMaterial;
        moonDisc.transform.localScale = Vector3.one * 40f;
    }
}

