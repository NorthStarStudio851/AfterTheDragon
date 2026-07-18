using UnityEngine;

public class Waterfall : MonoBehaviour
{
    public Material waterMaterial;
    public float width = 4f;
    public float fallHeight = 40f;

    void Start()
    {
        CreateFallingWater();
        CreateMist();
    }

    void CreateFallingWater()
    {
        GameObject go = new GameObject("CascadaApa");
        go.transform.SetParent(transform, false);
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSpeed = 4f;
        main.gravityModifier = 1f;
        main.startLifetime = Mathf.Sqrt(2f * fallHeight / 9.81f) + 0.5f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2f);
        main.startColor = new Color(0.85f, 0.95f, 1f, 0.5f);
        main.maxParticles = 2000;

        var emission = ps.emission;
        emission.rateOverTime = 80f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width, 0.5f, 0.5f);

        var psr = go.GetComponent<ParticleSystemRenderer>();
        psr.material = waterMaterial;
        psr.renderMode = ParticleSystemRenderMode.Stretch;
        psr.velocityScale = 0.15f;
    }

    void CreateMist()
    {
        GameObject go = new GameObject("CascadaCeata");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -fallHeight, 2f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSpeed = 1f;
        main.startLifetime = 2f;
        main.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startColor = new Color(1f, 1f, 1f, 0.25f);

        var emission = ps.emission;
        emission.rateOverTime = 15f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 3f;

        var psr = go.GetComponent<ParticleSystemRenderer>();
        psr.material = waterMaterial;
    }
}