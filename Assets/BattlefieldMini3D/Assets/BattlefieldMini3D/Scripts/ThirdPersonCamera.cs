using UnityEngine;

/// <summary>
/// Kamera orang ketiga: berputar mengikuti mouse di belakang bahu pemain.
/// Pasang di Main Camera.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 pivotOffset = new Vector3(0.6f, 1.55f, 0f); // geser ke bahu kanan

    [Header("Pengaturan")]
    public float distance = 4.2f;
    public float minDistance = 0.8f;
    public float sensitivity = 2f;
    public float minPitch = -30f;
    public float maxPitch = 60f;
    public float collisionRadius = 0.2f;

    public float Yaw { get; private set; }
    public float Pitch { get; private set; }

    readonly RaycastHit[] hits = new RaycastHit[16];

    void Start()
    {
        if (target != null) Yaw = target.eulerAngles.y;
        Pitch = 12f;
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (GameManager.InputActive)
        {
            Yaw += Input.GetAxis("Mouse X") * sensitivity;
            Pitch -= Input.GetAxis("Mouse Y") * sensitivity;
            Pitch = Mathf.Clamp(Pitch, minPitch, maxPitch);
        }

        Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
        Vector3 pivot = target.position + Quaternion.Euler(0f, Yaw, 0f) * pivotOffset;
        Vector3 dir = -(rot * Vector3.forward);

        float dist = CheckCollision(pivot, dir, distance);

        transform.position = pivot + dir * dist;
        transform.rotation = rot;
    }

    // Supaya kamera tidak tembus tembok/tanah
    float CheckCollision(Vector3 pivot, Vector3 dir, float maxDist)
    {
        int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, dir, hits, maxDist,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float best = maxDist;
        for (int i = 0; i < count; i++)
        {
            Collider c = hits[i].collider;
            if (c.transform.IsChildOf(target)) continue;
            if (c.GetComponentInParent<Health>() != null) continue; // abaikan musuh
            if (hits[i].distance > 0f && hits[i].distance < best) best = hits[i].distance;
        }
        return Mathf.Max(minDistance, best);
    }
}
