using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Fungsi bantu untuk sistem tembak (raycast, garis peluru, efek kena tembak).
/// </summary>
public static class CombatUtility
{
    static readonly RaycastHit[] hitBuffer = new RaycastHit[32];
    static Material tracerMaterial;
    static Material impactMaterial;

    /// <summary>
    /// Raycast yang mengabaikan semua collider milik ignoreRoot (misalnya pemain/penembak sendiri).
    /// Mengembalikan hit terdekat.
    /// </summary>
    public static bool RaycastIgnoring(Vector3 origin, Vector3 direction, float maxDistance, Transform ignoreRoot, out RaycastHit result)
    {
        int count = Physics.RaycastNonAlloc(origin, direction, hitBuffer, maxDistance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        result = default(RaycastHit);
        float best = float.MaxValue;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit h = hitBuffer[i];
            if (ignoreRoot != null && h.collider.transform.IsChildOf(ignoreRoot)) continue;
            if (h.distance < best)
            {
                best = h.distance;
                result = h;
                found = true;
            }
        }
        return found;
    }

    static Material GetTracerMaterial()
    {
        if (tracerMaterial == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Hidden/Internal-Colored");
            tracerMaterial = new Material(s);
        }
        return tracerMaterial;
    }

    static Material GetImpactMaterial()
    {
        if (impactMaterial == null)
        {
            impactMaterial = new Material(GetTracerMaterial());
            impactMaterial.color = new Color(1f, 0.8f, 0.3f, 1f);
        }
        return impactMaterial;
    }

    /// <summary>Garis peluru singkat dari moncong senjata ke titik tembak.</summary>
    public static void SpawnTracer(Vector3 from, Vector3 to, Color color, float width = 0.03f, float life = 0.05f)
    {
        GameObject go = new GameObject("Tracer");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        lr.startWidth = width;
        lr.endWidth = width;
        lr.startColor = color;
        lr.endColor = color;
        lr.sharedMaterial = GetTracerMaterial();
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        Object.Destroy(go, life);
    }

    /// <summary>Bola kecil kuning di titik tembakan mengenai benda.</summary>
    public static void SpawnImpact(Vector3 point, Vector3 normal)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.Destroy(c);

        go.transform.position = point + normal * 0.02f;
        go.transform.localScale = Vector3.one * 0.15f;

        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = GetImpactMaterial();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;

        Object.Destroy(go, 0.12f);
    }
}
