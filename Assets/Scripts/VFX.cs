using UnityEngine;

public static class VFX
{
    public static void HitBurst(Vector3 pos, int count = 5)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 vel = Random.insideUnitSphere * Random.Range(2.5f, 5f);
            vel.y = Mathf.Abs(vel.y) * 0.5f;
            Spawn(PrimitiveType.Cube, pos, vel, 0.12f,
                  new Color(1f, 0.9f, 0.7f), Random.Range(0.04f, 0.09f));
        }
    }

    public static void DeathBurst(Vector3 pos, Color baseColor, int count = 7)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 vel  = Random.insideUnitSphere * Random.Range(2f, 5.5f);
            vel.y = Mathf.Max(vel.y, 0.8f); // upward bias — fragments arc up before falling
            float   size = Random.Range(0.06f, 0.14f);
            Color   c    = Color.Lerp(baseColor, Color.white, Random.Range(0f, 0.4f));
            Spawn(PrimitiveType.Cube, pos, vel, Random.Range(0.18f, 0.28f), c, size, 6f);
        }
    }

    public static void SpawnAuraParticle(Vector3 pos, Vector3 vel, Color color)
    {
        Spawn(PrimitiveType.Sphere, pos, vel, Random.Range(0.40f, 0.60f), color,
              Random.Range(0.04f, 0.09f), -0.8f); // negative gravity = upward drift
    }

    public static void CollectBurst(Vector3 pos, Color baseColor, int count = 5)
    {
        for (int i = 0; i < count; i++)
        {
            float   angle = (i / (float)count) * Mathf.PI * 2f;
            Vector3 vel   = new Vector3(Mathf.Cos(angle) * 2f, Random.Range(1.5f, 3f), Mathf.Sin(angle) * 2f);
            Color   c     = Color.Lerp(baseColor, Color.white, 0.3f);
            Spawn(PrimitiveType.Sphere, pos + Vector3.up * 0.5f, vel,
                  Random.Range(0.15f, 0.22f), c, Random.Range(0.05f, 0.10f), 8f);
        }
    }

    private static void Spawn(PrimitiveType shape, Vector3 pos, Vector3 vel,
                               float lifetime, Color color, float size, float gravity = 0f)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = "VFX";
        go.transform.position = pos;
        var col = go.GetComponent<Collider>();
        if (col != null) { col.enabled = false; Object.Destroy(col); }
        go.AddComponent<VFXParticle>().Init(vel, lifetime, color, size, gravity);
    }
}
