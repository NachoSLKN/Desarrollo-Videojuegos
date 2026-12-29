using UnityEngine;
using UnityEngine.AI;

public class WaypointCharacterAI : MonoBehaviour
{
    public float walkSpeed = 0.3f;
    public float health = 100f;

    private NavMeshAgent agent;
    private Animator animator;
    private DeadBodyPick carry;
    private Vector3 home;
    private float retryAt;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        carry = GetComponent<DeadBodyPick>();
        if (carry != null) carry.enabled = false;
        home = transform.position;
        if (agent == null) return;
        if (!agent.isOnNavMesh && NavMesh.SamplePosition(home, out NavMeshHit hit, 2f, agent.areaMask))
            agent.Warp(hit.position);
        agent.speed = walkSpeed;
    }

    private void Update()
    {
        if (Time.timeScale == 0f || agent == null || !agent.isOnNavMesh ||
            agent.pathPending || Time.time < retryAt) return;
        if (agent.hasPath && agent.remainingDistance > agent.stoppingDistance + 0.25f) return;

        retryAt = Time.time + 0.8f;
        Vector2 offset = Random.insideUnitCircle * 8f;
        Vector3 candidate = home + new Vector3(offset.x, 0f, offset.y);
        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, agent.areaMask))
            agent.SetDestination(hit.position);
    }

    public void characterHitDamage(float damage)
    {
        if (health <= 0f) return;
        health -= damage;
        if (health > 0f) return;

        if (animator != null) animator.SetBool("IsDead", true);
        if (agent != null) agent.enabled = false;
        if (carry != null) carry.enabled = true;
        enabled = false;
    }
}