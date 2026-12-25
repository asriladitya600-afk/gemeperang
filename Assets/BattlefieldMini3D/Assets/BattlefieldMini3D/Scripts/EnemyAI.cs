using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Musuh AI: patroli acak -> mendeteksi pemain (jarak + sudut pandang + garis pandang)
/// -> mengejar lewat NavMesh -> menembak pemain -> jatuh & menghilang saat HP habis.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Health))]
public class EnemyAI : MonoBehaviour
{
    [Header("Referensi")]
    public Transform muzzle;

    [Header("Deteksi")]
    public float detectionRange = 35f;
    public float closeDetectionRange = 10f; // sangat dekat = langsung sadar walau di belakang
    public float viewAngle = 140f;

    [Header("Gerakan")]
    public float patrolSpeed = 1.8f;
    public float chaseSpeed = 3.8f;
    public float stopDistance = 9f;
    public float patrolRadius = 10f;

    [Header("Serangan")]
    public float attackRange = 22f;
    public float attackInterval = 1.1f;
    [Range(0f, 1f)] public float hitChance = 0.35f;
    public float damage = 5f;

    NavMeshAgent agent;
    Health health;
    Transform player;
    Health playerHealth;
    Vector3 startPos;

    bool alerted;
    bool dead;
    bool hasLineOfSight;
    float nextAttack;
    float nextSightCheck;
    float nextPathUpdate;
    float nextPatrol;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        agent.updateRotation = false; // rotasi diatur manual

        health.OnDeath += Die;
        health.OnDamaged += OnDamaged;
    }

    void Start()
    {
        startPos = transform.position;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<Health>();
        }

        // Pastikan agent berdiri di atas NavMesh
        if (!agent.isOnNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 8f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
        }

        if (GameManager.Instance != null) GameManager.Instance.RegisterEnemy();
        nextPatrol = Time.time + Random.Range(0f, 3f);
    }

    void OnDamaged(float amount)
    {
        alerted = true; // kalau ditembak, langsung sadar
    }

    void Update()
    {
        if (dead) return;

        if (!GameManager.Playing || player == null || (playerHealth != null && playerHealth.IsDead))
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
            return;
        }
        if (!agent.isOnNavMesh) return;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        // Cek garis pandang tiap 0.2 detik (hemat performa)
        if (Time.time >= nextSightCheck)
        {
            nextSightCheck = Time.time + 0.2f;
            float maxSee = alerted ? attackRange * 1.5f : detectionRange;
            hasLineOfSight = dist <= maxSee && HasLineOfSight();

            if (!alerted && hasLineOfSight)
            {
                float angle = Vector3.Angle(transform.forward, toPlayer);
                if (dist <= closeDetectionRange || angle <= viewAngle * 0.5f)
                {
                    alerted = true;
                }
            }
        }

        if (!alerted)
        {
            Patrol();
            return;
        }

        // ---- Mode mengejar / menyerang ----
        agent.speed = chaseSpeed;
        bool canShoot = hasLineOfSight && dist <= attackRange;

        if (hasLineOfSight && dist <= stopDistance)
        {
            agent.isStopped = true;
            FaceDirection(toPlayer);
        }
        else
        {
            agent.isStopped = false;
            if (Time.time >= nextPathUpdate)
            {
                nextPathUpdate = Time.time + 0.25f;
                agent.SetDestination(player.position);
            }

            if (canShoot) FaceDirection(toPlayer);
            else FaceDirection(agent.velocity);
        }

        if (canShoot && Time.time >= nextAttack) Shoot();
    }

    void Patrol()
    {
        agent.speed = patrolSpeed;
        agent.isStopped = false;

        if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.5f))
        {
            if (Time.time >= nextPatrol)
            {
                nextPatrol = Time.time + Random.Range(2f, 5f);
                Vector3 random = startPos + Random.insideUnitSphere * patrolRadius;
                NavMeshHit hit;
                if (NavMesh.SamplePosition(random, out hit, 4f, NavMesh.AllAreas))
                {
                    agent.SetDestination(hit.position);
                }
            }
        }

        FaceDirection(agent.velocity);
    }

    void FaceDirection(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, 8f * Time.deltaTime);
    }

    Vector3 EyePosition()
    {
        return transform.position + Vector3.up * 1.5f;
    }

    bool HasLineOfSight()
    {
        Vector3 origin = EyePosition();
        Vector3 target = player.position + Vector3.up * 1.1f;
        Vector3 dir = target - origin;
        float d = dir.magnitude;
        if (d < 0.01f) return true;
        dir /= d;

        RaycastHit hit;
        if (CombatUtility.RaycastIgnoring(origin, dir, d + 0.5f, transform, out hit))
        {
            return hit.collider.GetComponentInParent<PlayerController>() != null;
        }
        return false;
    }

    void Shoot()
    {
        Vector3 origin = muzzle != null ? muzzle.position : EyePosition();
        Vector3 target = player.position + Vector3.up * 1.1f;
        Vector3 dir = target - origin;
        float d = dir.magnitude;
        if (d < 0.01f) return;
        dir /= d;

        // Pastikan tidak terhalang benda
        RaycastHit hit;
        if (!CombatUtility.RaycastIgnoring(origin, dir, d + 0.5f, transform, out hit) ||
            hit.collider.GetComponentInParent<PlayerController>() == null)
        {
            nextAttack = Time.time + 0.3f;
            return;
        }

        nextAttack = Time.time + attackInterval * Random.Range(0.8f, 1.3f);

        Vector3 end = target;
        if (Random.value < hitChance)
        {
            playerHealth.TakeDamage(damage);
            AudioSource.PlayClipAtPoint(SoundFX.Hurt, target, 0.6f);
        }
        else
        {
            end += Random.insideUnitSphere * 1.5f; // meleset
        }

        CombatUtility.SpawnTracer(origin, end, new Color(1f, 0.35f, 0.2f));
        AudioSource.PlayClipAtPoint(SoundFX.Shot, origin, 0.5f);
    }

    void Die()
    {
        if (dead) return;
        dead = true;

        if (agent.isOnNavMesh) agent.isStopped = true;
        agent.enabled = false;

        Collider[] cols = GetComponentsInChildren<Collider>();
        for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

        if (GameManager.Instance != null) GameManager.Instance.EnemyKilled();
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        Quaternion from = transform.rotation;
        Quaternion to = from * Quaternion.Euler(-85f, 0f, 0f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.5f;
            transform.rotation = Quaternion.Slerp(from, to, t);
            yield return null;
        }

        yield return new WaitForSeconds(1.0f);
        Destroy(gameObject); // musuh menghilang
    }
}
