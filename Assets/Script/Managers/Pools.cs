using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;

public class Pooled : MonoBehaviour
{
    internal IObjectPool<Pooled> pool;
    internal bool inPool;
    internal TrailRenderer[] trails;

    public void Release()
    {
        if (inPool) return;
        if (pool != null) pool.Release(this);
        else Destroy(gameObject);
    }
}

public static class Pools
{
    public static bool Enabled = true;
    public static event Action<bool> EnabledChanged;

    static readonly Dictionary<GameObject, ObjectPool<Pooled>> pools = new Dictionary<GameObject, ObjectPool<Pooled>>();
    static Transform root;

    public static int Created { get; private set; }
    public static int Spawned { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        pools.Clear();
        root = null;
        Created = Spawned = 0;
        Enabled = true;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    static void OnSceneUnloaded(Scene s)
    {
        pools.Clear();
        root = null;
    }

    public static void Toggle()
    {
        Enabled = !Enabled;
        EnabledChanged?.Invoke(Enabled);
    }

    public static T Spawn<T>(T prefab, Vector3 pos, Quaternion rot) where T : Component
    {
        if (!Enabled)
        {
            Created++;
            return UnityEngine.Object.Instantiate(prefab, pos, rot);
        }

        Pooled p = PoolFor(prefab.gameObject).Get();
        p.transform.SetPositionAndRotation(pos, rot);
        foreach (TrailRenderer t in p.trails) t.Clear();
        p.gameObject.SetActive(true);
        return p.GetComponent<T>();
    }

    public static void Despawn(Component c)
    {
        if (c == null) return;
        if (c.TryGetComponent(out Pooled p)) p.Release();
        else UnityEngine.Object.Destroy(c.gameObject);
    }

    public static void Prewarm<T>(T prefab, int count) where T : Component
    {
        if (!Enabled || prefab == null) return;
        ObjectPool<Pooled> pool = PoolFor(prefab.gameObject);
        var tmp = new List<Pooled>(count);
        for (int i = pool.CountInactive; i < count; i++) tmp.Add(pool.Get());
        foreach (Pooled p in tmp) pool.Release(p);
        Spawned -= tmp.Count;
    }

    public static int CountInactive(Component prefab) =>
        prefab != null && pools.TryGetValue(prefab.gameObject, out ObjectPool<Pooled> p) ? p.CountInactive : 0;

    static ObjectPool<Pooled> PoolFor(GameObject prefab)
    {
        if (pools.TryGetValue(prefab, out ObjectPool<Pooled> pool)) return pool;
        if (root == null) root = new GameObject("Pools").transform;

        ObjectPool<Pooled> created = null;
        created = new ObjectPool<Pooled>(
            () =>
            {
                Created++;
                GameObject go = UnityEngine.Object.Instantiate(prefab, root);
                go.SetActive(false);
                Pooled p = go.AddComponent<Pooled>();
                p.pool = created;
                p.trails = go.GetComponentsInChildren<TrailRenderer>(true);
                return p;
            },
            p => { p.inPool = false; Spawned++; },
            p => { p.inPool = true; p.gameObject.SetActive(false); },
            p => { if (p != null) UnityEngine.Object.Destroy(p.gameObject); },
            true, 32, 128);
        pools[prefab] = created;
        return created;
    }
}
