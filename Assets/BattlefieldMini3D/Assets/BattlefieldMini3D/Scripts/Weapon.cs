using System.Collections;
using UnityEngine;

/// <summary>
/// Senjata pemain: tembak pakai Raycast dari tengah layar (crosshair),
/// amunisi, reload (tombol R), suara, kilatan moncong, dan hentakan (recoil).
/// Klik kiri mouse = tembak (tahan untuk full-auto).
/// </summary>
public class Weapon : MonoBehaviour
{
    [Header("Referensi")]
    public Camera cam;
    public Transform muzzle;          // titik ujung moncong
    public Transform gunModel;        // model senjata (untuk animasi hentakan)
    public GameObject muzzleFlash;    // objek kilatan (dimatikan saat idle)

    [Header("Statistik")]
    public float damage = 25f;
    public float fireRate = 0.11f;    // jeda antar tembakan (detik)
    public float range = 120f;
    public float spread = 0.4f;       // derajat
    public int magazineSize = 30;
    public int reserveAmmo = 210;
    public float reloadTime = 1.6f;

    public int Ammo { get; private set; }
    public int Reserve { get { return reserveAmmo; } }
    public bool IsReloading { get; private set; }

    AudioSource audioSource;
    Health ownHealth;
    float nextFireTime;
    float recoil;
    float reloadBlend;
    Vector3 gunRestPos;
    Quaternion gunRestRot;

    void Awake()
    {
        Ammo = magazineSize;
        ownHealth = GetComponent<Health>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (gunModel != null)
        {
            gunRestPos = gunModel.localPosition;
            gunRestRot = gunModel.localRotation;
        }
        if (muzzleFlash != null) muzzleFlash.SetActive(false);
    }

    void Start()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        UpdateGunPose();

        if (!GameManager.InputActive) return;
        if (ownHealth != null && ownHealth.IsDead) return;

        if (Input.GetKeyDown(KeyCode.R)) TryReload();
        if (Input.GetMouseButton(0)) TryShoot();
    }

    void UpdateGunPose()
    {
        if (gunModel == null) return;

        recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 7f);
        reloadBlend = Mathf.MoveTowards(reloadBlend, IsReloading ? 1f : 0f, Time.deltaTime * 5f);

        gunModel.localPosition = gunRestPos + new Vector3(0f, 0f, -0.12f * recoil);
        gunModel.localRotation = gunRestRot * Quaternion.Euler(-6f * recoil + 40f * reloadBlend, 0f, 0f);
    }

    void TryShoot()
    {
        if (IsReloading || Time.time < nextFireTime || cam == null) return;

        if (Ammo <= 0)
        {
            nextFireTime = Time.time + 0.3f;
            audioSource.PlayOneShot(SoundFX.Empty, 0.8f);
            TryReload();
            return;
        }

        Ammo--;
        nextFireTime = Time.time + fireRate;

        // Arah tembakan = tengah layar + sedikit penyebaran
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 dir = (ray.direction + Random.insideUnitSphere * Mathf.Tan(spread * Mathf.Deg2Rad)).normalized;
        Vector3 end = ray.origin + dir * range;

        RaycastHit hit;
        if (CombatUtility.RaycastIgnoring(ray.origin, dir, range, transform, out hit))
        {
            end = hit.point;
            Health target = hit.collider.GetComponentInParent<Health>();
            if (target != null && target != ownHealth)
            {
                target.TakeDamage(damage);
            }
            else
            {
                CombatUtility.SpawnImpact(hit.point, hit.normal);
            }
        }

        Vector3 start = muzzle != null ? muzzle.position : ray.origin;
        CombatUtility.SpawnTracer(start, end, new Color(1f, 0.9f, 0.4f));

        audioSource.pitch = Random.Range(0.95f, 1.05f);
        audioSource.PlayOneShot(SoundFX.Shot, 0.7f);

        recoil = 1f;
        if (muzzleFlash != null) StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        muzzleFlash.SetActive(true);
        yield return new WaitForSeconds(0.04f);
        muzzleFlash.SetActive(false);
    }

    public void TryReload()
    {
        if (IsReloading) return;
        if (Ammo >= magazineSize || reserveAmmo <= 0) return;
        StartCoroutine(ReloadRoutine());
    }

    IEnumerator ReloadRoutine()
    {
        IsReloading = true;
        audioSource.pitch = 1f;
        audioSource.PlayOneShot(SoundFX.Reload, 0.8f);

        yield return new WaitForSeconds(reloadTime);

        int needed = magazineSize - Ammo;
        int taken = Mathf.Min(needed, reserveAmmo);
        Ammo += taken;
        reserveAmmo -= taken;
        IsReloading = false;
    }
}
