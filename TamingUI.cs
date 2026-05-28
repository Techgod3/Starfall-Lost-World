using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class CreatureAI : MonoBehaviour
{
    // ── Enums ──────────────────────────────────────────────────────────────
    public enum CreatureType { Hostile, Neutral, Tameable, Companion, Boss }
    public enum State { Idle, Wander, Detect, Chase, Attack, Flee, Taming, Tamed }

    // ── Inspector ──────────────────────────────────────────────────────────
    [Header("Identity")]
    public string creatureName;
    public CreatureType creatureType;

    [Header("Stats")]
    public float maxHealth = 50f;
    public float attackDamage = 10f;
    public float attackRange = 2f;
    public float attackCooldown = 1.5f;
    public float detectionRange = 12f;
    public float fleeHealthThreshold = 0.25f; // flee below 25% HP

    [Header("Movement")]
    public float wanderRadius = 10f;
    public float wanderInterval = 4f;

    [Header("Taming")]
    public bool isTameable;
    [Range(0f, 100f)] public float trustRequired = 80f;
    public int[] preferredFoodIds;         // ItemData IDs the creature likes
    public string tamingAction;            // e.g. "Crouch", "Offer food", "Whistle"

    [Header("Rewards")]
    public LootTable lootTable;
    public CompanionAbility companionAbility; // assigned if tameable

    // ── Runtime ────────────────────────────────────────────────────────────
    State _state = State.Idle;
    float _health;
    float _attackTimer;
    float _wanderTimer;
    float _trustMeter;       // 0–100
    Transform _target;
    NavMeshAgent _agent;
    Animator _anim;

    static readonly int ANIM_SPEED   = Animator.StringToHash("Speed");
    static readonly int ANIM_ATTACK  = Animator.StringToHash("Attack");
    static readonly int ANIM_DIE     = Animator.StringToHash("Die");

    // ── Init ───────────────────────────────────────────────────────────────
    void Awake()
    {
        _agent  = GetComponent<NavMeshAgent>();
        _anim   = GetComponentInChildren<Animator>();
        _health = maxHealth;
    }

    // ── Main loop ──────────────────────────────────────────────────────────
    void Update()
    {
        _attackTimer = Mathf.Max(0f, _attackTimer - Time.deltaTime);
        _anim?.SetFloat(ANIM_SPEED, _agent.velocity.magnitude);

        switch (_state)
        {
            case State.Idle:    UpdateIdle();    break;
            case State.Wander:  UpdateWander();  break;
            case State.Detect:  UpdateDetect();  break;
            case State.Chase:   UpdateChase();   break;
            case State.Attack:  UpdateAttack();  break;
            case State.Flee:    UpdateFlee();    break;
            case State.Taming:  UpdateTaming();  break;
            case State.Tamed:   UpdateTamed();   break;
        }
    }

    // ── States ─────────────────────────────────────────────────────────────
    void UpdateIdle()
    {
        _wanderTimer += Time.deltaTime;
        if (_wanderTimer >= wanderInterval)
        {
            _wanderTimer = 0f;
            SetState(State.Wander);
        }
        ScanForPlayers();
    }

    void UpdateWander()
    {
        if (!_agent.hasPath || _agent.remainingDistance < 0.5f)
        {
            Vector3 dest = RandomNavPoint(transform.position, wanderRadius);
            _agent.SetDestination(dest);
        }
        ScanForPlayers();
        if (_agent.remainingDistance < 0.5f) SetState(State.Idle);
    }

    void UpdateDetect()
    {
        if (_target == null) { SetState(State.Idle); return; }

        float dist = Vector3.Distance(transform.position, _target.position);

        if (dist > detectionRange * 1.5f) { SetState(State.Wander); return; }

        switch (creatureType)
        {
            case CreatureType.Hostile:
            case CreatureType.Boss:
                SetState(State.Chase);
                break;
            case CreatureType.Neutral:
                // Only aggro if player is very close or already attacked
                if (dist < attackRange * 2f) SetState(State.Chase);
                break;
            case CreatureType.Tameable:
                // Enter taming state if player not wielding weapon
                SetState(isTameable ? State.Taming : State.Flee);
                break;
            case CreatureType.Companion:
                break;
        }
    }

    void UpdateChase()
    {
        if (_target == null) { SetState(State.Wander); return; }

        float dist = Vector3.Distance(transform.position, _target.position);

        // Flee if low health
        if (_health / maxHealth <= fleeHealthThreshold && creatureType != CreatureType.Boss)
        { SetState(State.Flee); return; }

        if (dist <= attackRange)
        { SetState(State.Attack); return; }

        if (dist > detectionRange * 2f)
        { _target = null; SetState(State.Wander); return; }

        _agent.SetDestination(_target.position);
    }

    void UpdateAttack()
    {
        if (_target == null) { SetState(State.Wander); return; }

        float dist = Vector3.Distance(transform.position, _target.position);
        if (dist > attackRange) { SetState(State.Chase); return; }

        // Face target
        transform.LookAt(new Vector3(_target.position.x, transform.position.y, _target.position.z));
        _agent.SetDestination(transform.position); // stop moving

        if (_attackTimer <= 0f)
        {
            _attackTimer = attackCooldown;
            _anim?.SetTrigger(ANIM_ATTACK);
            DealDamage();
        }
    }

    void UpdateFlee()
    {
        if (_target == null) { SetState(State.Wander); return; }
        Vector3 fleeDir = (transform.position - _target.position).normalized;
        Vector3 fleeDest = transform.position + fleeDir * wanderRadius;
        if (NavMesh.SamplePosition(fleeDest, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
            _agent.SetDestination(hit.position);

        // Stop fleeing once far enough
        if (Vector3.Distance(transform.position, _target.position) > detectionRange * 2f)
            SetState(State.Idle);
    }

    void UpdateTaming()
    {
        if (_target == null) { SetState(State.Idle); return; }

        float dist = Vector3.Distance(transform.position, _target.position);

        // Player too close too fast → flee
        if (dist < 2f && _trustMeter < 30f)
        {
            SetState(State.Flee);
            return;
        }

        // Gradually build passive trust when player is in range and not running
        if (dist < detectionRange)
        {
            var pc = _target.GetComponent<PlayerController>();
            float speed = pc != null ? pc.GetComponent<CharacterController>().velocity.magnitude : 0f;
            if (speed < 2f) // player is still/crouched
                _trustMeter = Mathf.Min(100f, _trustMeter + 0.5f * Time.deltaTime);
        }

        // Notify UI of taming progress
        TamingUI.Instance?.UpdateProgress(_trustMeter, trustRequired, creatureName);

        CheckTamingComplete();
    }

    void UpdateTamed()
    {
        if (_target == null) return;
        float dist = Vector3.Distance(transform.position, _target.position);

        // Follow owner, stay close
        if (dist > 5f)
            _agent.SetDestination(_target.position);
        else
            _agent.SetDestination(transform.position);

        // Defend owner from hostiles
        Collider[] nearby = Physics.OverlapSphere(transform.position, detectionRange, LayerMask.GetMask("Creature"));
        foreach (var col in nearby)
        {
            var other = col.GetComponent<CreatureAI>();
            if (other != null && other.creatureType == CreatureType.Hostile)
            {
                _target = other.transform;
                SetState(State.Chase);
                return;
            }
        }
    }

    // ── Taming helpers ─────────────────────────────────────────────────────
    public void OfferFood(int foodItemId, PlayerController player)
    {
        if (_state != State.Taming) return;
        foreach (int id in preferredFoodIds)
        {
            if (id == foodItemId)
            {
                _trustMeter = Mathf.Min(100f, _trustMeter + 20f);

                // Biologist class tames faster
                if (player.scientistClass != null &&
                    player.scientistClass.classType == ScientistClass.ClassType.Biologist)
                    _trustMeter = Mathf.Min(100f, _trustMeter + 10f * player.scientistClass.GetTamingBonus());

                Debug.Log($"[STRANDED] {creatureName} trust: {_trustMeter:F0}/100");
                CheckTamingComplete();
                return;
            }
        }
        // Wrong food — slight trust loss
        _trustMeter = Mathf.Max(0f, _trustMeter - 5f);
    }

    void CheckTamingComplete()
    {
        if (_trustMeter >= trustRequired)
        {
            SetState(State.Tamed);
            Debug.Log($"[STRANDED] {creatureName} has been tamed!");
            TamingUI.Instance?.ShowTamedMessage(creatureName);
            CreatureCompanionManager.Instance?.RegisterCompanion(this);
        }
    }

    // ── Damage / Death ─────────────────────────────────────────────────────
    void DealDamage()
    {
        if (_target == null) return;
        var pc = _target.GetComponent<PlayerController>();
        if (pc != null && pc.IsServer)
            pc.ApplyDamageServerRpc(attackDamage);
    }

    public void TakeDamage(float amount, Transform attacker)
    {
        if (_state == State.Tamed) return; // companions are immune to friendly damage

        _health -= amount;
        _target = attacker;

        if (_health <= 0f) { Die(); return; }

        // Neutral → Hostile if attacked
        if (creatureType == CreatureType.Neutral)
            creatureType = CreatureType.Hostile;

        if (creatureType == CreatureType.Tameable)
        {
            _trustMeter = Mathf.Max(0f, _trustMeter - 30f); // attacking breaks trust
            SetState(State.Flee);
            return;
        }

        if (_health / maxHealth <= fleeHealthThreshold && creatureType != CreatureType.Boss)
            SetState(State.Flee);
        else
            SetState(State.Chase);
    }

    void Die()
    {
        _agent.isStopped = true;
        _anim?.SetTrigger(ANIM_DIE);
        lootTable?.SpawnLoot(transform.position);
        Destroy(gameObject, 3f);
    }

    // ── Utilities ──────────────────────────────────────────────────────────
    void ScanForPlayers()
    {
        if (creatureType == CreatureType.Companion) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, detectionRange, LayerMask.GetMask("Player"));
        if (hits.Length > 0)
        {
            _target = hits[0].transform;
            SetState(State.Detect);
        }
    }

    void SetState(State next)
    {
        _state = next;
        _agent.isStopped = (next == State.Attack || next == State.Idle);
    }

    static Vector3 RandomNavPoint(Vector3 origin, float radius)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 rnd = origin + Random.insideUnitSphere * radius;
            if (NavMesh.SamplePosition(rnd, out NavMeshHit hit, radius, NavMesh.AllAreas))
                return hit.position;
        }
        return origin;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
