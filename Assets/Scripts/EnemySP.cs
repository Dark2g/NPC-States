using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Single-player enemy AI. Patrols randomly, chases and attacks the Player on proximity.
/// Requires a NavMeshAgent and an Animator on the same GameObject.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class EnemySP : MonoBehaviour
{
    private enum EnemyState { Patrolling, Chasing, Attacking }

    [Header("Patrol")]
    [SerializeField] private Vector3 min                  = new(-50f, 0f, -50f);
    [SerializeField] private Vector3 max                  = new( 50f, 0f,  50f);
    [SerializeField] private float   patrolIdleMin        = 1f;
    [SerializeField] private float   patrolIdleMax        = 3f;
    [SerializeField] private float   patrolArrivalDistance = 1.5f;

    [Header("Combat")]
    [SerializeField] private float attackRange   = 2f;
    [SerializeField] private float attackCooldown = 1.5f;

    private static readonly int AnimVelocity  = Animator.StringToHash("Velocity");
    private static readonly int AnimAttacking = Animator.StringToHash("Attacking");

    private NavMeshAgent _navMeshAgent;
    private Animator     _animator;
    private Transform    _playerTransform;
    private Vector3      _patrolDestination;
    private EnemyState   _state = EnemyState.Patrolling;
    private float        _lastAttackTime;
    private Coroutine    _patrolCoroutine;

    // ──────────────────────────────────────────────
    // Lifecycle
    // ──────────────────────────────────────────────

    private void Awake()
    {
        _navMeshAgent = GetComponent<NavMeshAgent>();
        _animator     = GetComponent<Animator>();
    }

    private void Start()
    {
        EnterPatrol();
    }

    private void Update()
    {
        switch (_state)
        {
            case EnemyState.Chasing:   UpdateChase();  break;
            case EnemyState.Attacking: UpdateAttack(); break;
        }
    }

    // ──────────────────────────────────────────────
    // State machine
    // ──────────────────────────────────────────────

    private void EnterPatrol()
    {
        _state           = EnemyState.Patrolling;
        _playerTransform = null;
        SetRandomDestination();
        _patrolCoroutine = StartCoroutine(PatrolRoutine());
    }

    private void EnterChase(Transform player)
    {
        _state           = EnemyState.Chasing;
        _playerTransform = player;

        if (_patrolCoroutine != null)
        {
            StopCoroutine(_patrolCoroutine);
            _patrolCoroutine = null;
        }

        _navMeshAgent.isStopped = false;
    }

    private void EnterAttack()
    {
        _state                  = EnemyState.Attacking;
        _navMeshAgent.isStopped = true;
        _navMeshAgent.velocity  = Vector3.zero;
        _animator.SetFloat(AnimVelocity, 0f);
    }

    private void UpdateChase()
    {
        if (_playerTransform == null) return;

        float distance = Vector3.Distance(transform.position, _playerTransform.position);

        if (distance <= attackRange)
        {
            EnterAttack();
            return;
        }

        _navMeshAgent.SetDestination(_playerTransform.position);
        _animator.SetFloat(AnimVelocity, _navMeshAgent.velocity.magnitude);
        FacePlayer();
    }

    private void UpdateAttack()
    {
        if (_playerTransform == null) return;

        AnimatorStateInfo stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
        bool clipDone = !stateInfo.IsName("Attack") || stateInfo.normalizedTime >= 1f;

        if (!clipDone)
        {
            FacePlayer();
            return;
        }

        float distance = Vector3.Distance(transform.position, _playerTransform.position);

        if (distance > attackRange)
        {
            _navMeshAgent.isStopped = false;
            _state = EnemyState.Chasing;
            return;
        }

        FacePlayer();

        if (Time.time - _lastAttackTime >= attackCooldown)
        {
            _lastAttackTime = Time.time;
            _animator.SetTrigger(AnimAttacking);
        }
    }

    // ──────────────────────────────────────────────
    // Patrol coroutine
    // ──────────────────────────────────────────────

    private IEnumerator PatrolRoutine()
    {
        while (true)
        {
            if (Vector3.Distance(transform.position, _patrolDestination) < patrolArrivalDistance)
            {
                _animator.SetFloat(AnimVelocity, 0f);
                yield return new WaitForSeconds(Random.Range(patrolIdleMin, patrolIdleMax));
                SetRandomDestination();
            }

            yield return new WaitForEndOfFrame();
        }
    }

    private void SetRandomDestination()
    {
        _patrolDestination = new Vector3(
            Random.Range(min.x, max.x), 0f, Random.Range(min.z, max.z));
        _navMeshAgent.isStopped = false;
        _navMeshAgent.SetDestination(_patrolDestination);
        _animator.SetFloat(AnimVelocity, 2f);
    }

    // ──────────────────────────────────────────────
    // Helpers
    // ──────────────────────────────────────────────

    private void FacePlayer()
    {
        Vector3 direction = _playerTransform.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    // ──────────────────────────────────────────────
    // Trigger detection
    // ──────────────────────────────────────────────

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || _state != EnemyState.Patrolling) return;
        EnterChase(other.transform);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        EnterPatrol();
    }
}
