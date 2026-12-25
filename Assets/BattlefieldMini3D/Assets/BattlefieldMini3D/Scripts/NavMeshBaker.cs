using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Membangun NavMesh otomatis saat game dimulai dari semua collider di bawah "Environment".
/// Jadi kamu tidak perlu menekan tombol Bake di jendela Navigation.
/// </summary>
[DefaultExecutionOrder(-200)]
public class NavMeshBaker : MonoBehaviour
{
    public Transform environmentRoot;
    public Vector3 boundsSize = new Vector3(210f, 80f, 210f);
    public float voxelSize = 0.25f;

    NavMeshData data;
    NavMeshDataInstance instance;

    void Awake()
    {
        if (environmentRoot == null) environmentRoot = transform;

        List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        List<NavMeshBuildMarkup> markups = new List<NavMeshBuildMarkup>();

        NavMeshBuilder.CollectSources(environmentRoot, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);

        if (sources.Count == 0)
        {
            Debug.LogWarning("NavMeshBaker: tidak ada objek untuk di-bake. Pastikan Environment punya collider.");
            return;
        }

        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        settings.overrideVoxelSize = true;
        settings.voxelSize = voxelSize;

        Bounds bounds = new Bounds(environmentRoot.position + Vector3.up * 20f, boundsSize);
        data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        instance = NavMesh.AddNavMeshData(data);
    }

    void OnDestroy()
    {
        if (instance.valid) instance.Remove();
    }
}
