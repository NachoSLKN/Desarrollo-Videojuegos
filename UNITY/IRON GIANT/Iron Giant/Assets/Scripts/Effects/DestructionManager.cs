using System.Collections.Generic;
using UnityEngine;

/// <summary>Applies impulses to baked debris and bounds the physics workload for its scene.</summary>
[DisallowMultipleComponent]
public sealed class DestructionManager : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxActiveFragments = 54;
    [SerializeField] private bool ignorePlayerControllers = true;

    private readonly Queue<Batch> batches = new();
    private struct Batch
    {
        public GameObject Root;
        public int Count;
        public float Expires;
    }

    public int ActiveFragmentCount { get; private set; }

    /// <summary>Removes every transient fracture batch when the prototype restores its world.</summary>
    public void ClearAll()
    {
        while (batches.Count > 0)
        {
            Batch batch = batches.Dequeue();
            if (!batch.Root) continue;
            batch.Root.SetActive(false);
            Destroy(batch.Root);
        }
        ActiveFragmentCount = 0;
    }

    public void Release(GameObject prefab, Transform source, Vector3 point, Vector3 incoming, int limit,
        float force, float radius, float upward, float spread, float lifetime, float gravityScale = 1f)
    {
        var batchRoot = Instantiate(prefab, source.position, source.rotation, transform);
        batchRoot.transform.localScale = source.lossyScale;
        var bodies = batchRoot.GetComponentsInChildren<Rigidbody>(true);
        int count = Mathf.Min(bodies.Length, limit, maxActiveFragments);
        while (batches.Count > 0 && ActiveFragmentCount + count > maxActiveFragments)
            Discard(batches.Dequeue());

        var controllers = ignorePlayerControllers
            ? FindObjectsByType<CharacterController>(FindObjectsSortMode.None)
            : System.Array.Empty<CharacterController>();
        var enabledColliders = new List<Collider>(count);
        Vector3 direction = incoming.normalized;
        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody body = bodies[i];
            if (i >= count)
            {
                body.gameObject.SetActive(false);
                continue;
            }

            Collider fragment = body.GetComponent<Collider>();
            foreach (CharacterController controller in controllers)
                Physics.IgnoreCollision(fragment, controller);
            foreach (Collider other in enabledColliders)
                Physics.IgnoreCollision(fragment, other);
            enabledColliders.Add(fragment);

            body.isKinematic = false;
            body.useGravity = gravityScale > 0f;
            if (body.useGravity && !Mathf.Approximately(gravityScale, 1f))
                body.gameObject.AddComponent<FractureTool.FragmentGravity>().gravityScale = gravityScale;
            body.AddExplosionForce(force, point - direction * .2f, radius, upward, ForceMode.Impulse);
            Vector3 scatter = Random.onUnitSphere;
            scatter.y = Mathf.Abs(scatter.y);
            body.AddForce((scatter + direction * .2f) * spread, ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * spread, ForceMode.Impulse);
        }

        ActiveFragmentCount += count;
        batches.Enqueue(new Batch { Root = batchRoot, Count = count, Expires = Time.time + lifetime });
    }

    private void Update()
    {
        int remaining = batches.Count;
        for (int i = 0; i < remaining; i++)
        {
            Batch batch = batches.Dequeue();
            if (!batch.Root || Time.time >= batch.Expires) Discard(batch);
            else batches.Enqueue(batch);
        }
    }

    private void Discard(Batch batch)
    {
        ActiveFragmentCount -= batch.Count;
        if (!batch.Root) return;
        batch.Root.SetActive(false);
        Destroy(batch.Root);
    }
}
