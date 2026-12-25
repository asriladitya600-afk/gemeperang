using UnityEngine;

/// <summary>
/// Animasi berjalan sederhana (ayun kaki + badan naik-turun) tanpa Animator.
/// Membaca kecepatan dari perubahan posisi, jadi cocok untuk Player maupun Enemy.
/// </summary>
public class SoldierAnimator : MonoBehaviour
{
    public Transform leftLeg;
    public Transform rightLeg;
    public Transform upper;

    public float swingAngle = 40f;
    public float swingSpeed = 9f;

    Vector3 lastPos;
    Vector3 upperBase;
    float phase;
    float smoothSpeed;

    void Start()
    {
        lastPos = transform.position;
        if (upper != null) upperBase = upper.localPosition;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0.0001f) return;

        Vector3 delta = transform.position - lastPos;
        delta.y = 0f;
        lastPos = transform.position;

        float speed = Mathf.Min(delta.magnitude / dt, 15f);
        smoothSpeed = Mathf.Lerp(smoothSpeed, speed, 10f * dt);

        float amount = Mathf.Clamp01(smoothSpeed / 3.5f);
        phase += dt * swingSpeed * Mathf.Clamp(smoothSpeed / 3.5f, 0f, 2f);

        float angle = Mathf.Sin(phase) * swingAngle * amount;
        if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(angle, 0f, 0f);
        if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-angle, 0f, 0f);

        if (upper != null)
        {
            float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.04f * amount;
            upper.localPosition = upperBase + new Vector3(0f, bob, 0f);
        }
    }
}
