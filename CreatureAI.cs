using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;

namespace Starfall.AI
{
    public enum CreatureType { Hostile, Neutral, Tameable, Companion, Boss }

    public enum CreatureState
    {
        Idle, Wander, Detect, Chase, Attack, Flee, Taming, Tamed, Dead
    }

    [RequireComponent(typeof(NavMeshAgent))]
    public class CreatureAI : NetworkBehaviour
    {
        [Header("Identity")]
        public string creatureName = "Alien Creature";
        public CreatureType creatureType;

        [Header("Stats")]
        public float maxHealth = 100f;
        public float moveSpeed = 3.5f;
        public float chaseSpeed = 6f;
        public float attackDamage = 15f;
        public float attackRate = 1.5f;
        public float attackRange = 2f;
        public float detectionRange = 12f;
        public float fleeHealthThreshold = 0.25f;  // flee below 25% HP

        [Header("Taming")]
        public bool isTameable = false;
        public float trustRequired = 100f;
        public string[] preferredFoodIds;
        public float trustGainPerFeed = 25f;

        [Header("Loot")]
        public LootTable lootTable;

        [Header("Companion Ability")]
        public CompanionAbility companionAbility;

        // Networked state
        public NetworkVariable<float> Health = new(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<CreatureState> State = new(CreatureState.Idle, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Private
        NavMeshAgent _agent;
        Animator _animator;
        Transform _target;
        float _attackCooldown;
        float _stateTimer;
        float _trust = 0f;
        ulong _ownerPlayerId = ulong.MaxValue;

        static readonly int AnimSpeed   = Animator.StringToHash("Speed");
        static readonly int AnimAttack  = Animator.StringToHash("Attack");
        static readonly int AnimDie     = Animator.StringToHash("Die");
        static readonly int AnimTamed   = Animator.StringToHash("Tamed");

        void Awake()
        {
            _agent     = GetComponent<NavMeshAgent>();
            _animator  = GetComponent<Animator>();
            Health.Value = maxHealth;
        }

        void Update()
        {
            if (!IsServer) return;
            if (State.Value == CreatureState.Dead) return;

            _attackCooldown -= Time.deltaTime;
            _stateTimer     -= Time.deltaTime;

            switch (State.Value)
            {
                case CreatureState.Idle:    DoIdle();    break;
                case CreatureState.Wander:  DoWander();  break;
                case CreatureState.Detect:  DoDetect();  break;
                case CreatureState.Chase:   DoChase();   break;
                case CreatureState.Attack:  DoAttack();  break;
                case CreatureState.Flee:    DoFlee();    break;
                case CreatureState.Taming:  DoTaming();  break;
                case CreatureState.Tamed:   DoTamed();   break;
            }

            UpdateAnimator();
        }

        // ─── States ───────────────────────────────────────────────
        void DoIdle()
        {
            if (_stateTimer <= 0f)
            {
                SetState(CreatureState.Wander);
                _stateTimer = Random.Range(3f, 8f);
            }
            ScanForPlayers();
        }

        void DoWander()
        {
            if (!_agent.hasPath || _agent.remainingDistance < 1f)
            {
                Vector3 dest = transform.position + Random.insideUnitSphere * 10f;
                dest.y = transform.position.y;
                if (NavMesh.SamplePosition(dest, out var hit, 5f, NavMesh.AllAreas))
                    _agent.SetDestination(hit.position);

                if (_stateTimer <= 0f)
                {
                    SetState(CreatureState.Idle);
                    _stateTimer = Random.Range(2f, 5f);
                }
            }
            ScanForPlayers();
        }

        void DoDetect()
        {
            // Short pause before chase (creature "notices" player)
            if (_stateTimer <= 0f)
                SetState(creatureType == CreatureType.Hostile || creatureType == CreatureType.Boss
                    ? CreatureState.Chase : CreatureState.Flee);
        }

        void DoChase()
        {
            if (_target == null) { SetState(CreatureState.Wander); return; }

            _agent.speed = chaseSpeed;
            _agent.SetDestination(_target.position);

            float dist = Vector3.Distance(transform.position, _target.position);

            if (dist > detectionRange * 1.5f)
            {
                _target = null;
                SetState(CreatureState.Wander);
                return;
            }

            if (dist <= attackRange) SetState(CreatureState.Attack);

            // Check flee condition
            if (Health.Value / maxHealth <= fleeHealthThreshold)
                SetState(CreatureState.Flee);
        }

        void DoAttack()
        {
            if (_target == null) { SetState(CreatureState.Chase); return; }

            _agent.SetDestination(transform.position);  // stop moving

            float dist = Vector3.Distance(transform.position, _target.position);
            if (dist > attackRange + 0.5f) { SetState(CreatureState.Chase); return; }

            if (_attackCooldown <= 0f)
            {
                _attackCooldown = 1f / attackRate;
                TriggerAttackClientRpc();

                var pc = _target.GetComponent<Player.PlayerController>();
                if (pc != null) pc.TakeDamage(attackDamage);
            }
        }

        void DoFlee()
        {
            if (_target == null) { SetState(CreatureState.Wander); return; }

            Vector3 fleeDir = (transform.position - _target.position).normalized;
            Vector3 fleePos = transform.position + fleeDir * 20f;

            if (NavMesh.SamplePosition(fleePos, out var hit, 10f, NavMesh.AllAreas))
                _agent.SetDestination(hit.position);

            if (Vector3.Distance(transform.position, _target.position) > detectionRange * 2f)
            {
                _target = null;
                SetState(CreatureState.Wander);
            }
        }

        void DoTaming()
        {
            _agent.SetDestination(transform.position);  // stay still while trusting
        }

        void DoTamed()
        {
            if (_ownerPlayerId == ulong.MaxValue) return;

            // Follow owner
            var owner = GetNetworkObject(_ownerPlayerId);
            if (owner == null) return;

            float dist = Vector3.Distance(transform.position, owner.transform.position);
            _agent.speed = moveSpeed;

            if (dist > 5f)
                _agent.SetDestination(owner.transform.position);
            else
                _agent.SetDestination(transform.position);
        }

        // ─── Scanning ─────────────────────────────────────────────
        void ScanForPlayers()
        {
            if (creatureType == CreatureType.Companion) return;

            var cols = Physics.OverlapSphere(transform.position, detectionRange, LayerMask.GetMask("Player"));
            if (cols.Length == 0) return;

            _target = cols[0].transform;

            if (creatureType == CreatureType.Neutral)
                return;  // Neutral doesn't chase unless attacked

            if (creatureType == CreatureType.Tameable && isTameable)
                return;  // Tameable doesn't auto-aggro

            SetState(CreatureState.Detect);
            _stateTimer = 0.8f;
        }

        // ─── Taming ───────────────────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void FeedCreatureServerRpc(string foodItemId, ulong feedingPlayerId)
        {
            if (!isTameable) return;
            if (State.Value == CreatureState.Dead) return;

            bool preferred = System.Array.Exists(preferredFoodIds, id => id == foodItemId);
            float gain = trustGainPerFeed * (preferred ? 2f : 0.5f);

            // Apply biologist bonus
            var netObj = GetNetworkObject(feedingPlayerId);
            if (netObj != null)
            {
                var cls = netObj.GetComponent<Player.ClassSelector>()?.SelectedClass;
                if (cls != null) gain *= cls.tamingTrustBonus;
            }

            _trust += gain;
            SetState(CreatureState.Taming);

            NotifyTrustClientRpc(_trust / trustRequired);

            if (_trust >= trustRequired) TameCreature(feedingPlayerId);
        }

        void TameCreature(ulong ownerId)
        {
            _ownerPlayerId = ownerId;
            SetState(CreatureState.Tamed);
            TamedClientRpc();
        }

        [ClientRpc]
        void TamedClientRpc()
        {
            _animator?.SetTrigger(AnimTamed);
            UI.UIManager.Instance?.ShowNotification($"{creatureName} has been tamed!");
        }

        [ClientRpc]
        void NotifyTrustClientRpc(float percent)
        {
            UI.TamingUI.Instance?.UpdateTrustBar(percent);
        }

        // ─── Damage / Death ───────────────────────────────────────
        public void TakeDamage(float amount, ulong attackerId = ulong.MaxValue)
        {
            if (!IsServer || State.Value == CreatureState.Dead) return;

            Health.Value = Mathf.Max(0f, Health.Value - amount);

            // Neutral becomes hostile when attacked
            if (creatureType == CreatureType.Neutral && _target == null)
            {
                var netObj = GetNetworkObject(attackerId);
                if (netObj != null) _target = netObj.transform;
                SetState(CreatureState.Chase);
            }

            if (Health.Value <= 0f) Die();
        }

        void Die()
        {
            SetState(CreatureState.Dead);
            _agent.isStopped = true;
            DieClientRpc();
            lootTable?.SpawnLoot(transform.position);

            // Despawn after delay
            StartCoroutine(DespawnRoutine());
        }

        System.Collections.IEnumerator DespawnRoutine()
        {
            yield return new WaitForSeconds(8f);
            GetComponent<NetworkObject>().Despawn();
        }

        [ClientRpc]
        void DieClientRpc() => _animator?.SetTrigger(AnimDie);

        [ClientRpc]
        void TriggerAttackClientRpc() => _animator?.SetTrigger(AnimAttack);

        // ─── Animator ─────────────────────────────────────────────
        void UpdateAnimator()
        {
            if (_animator == null) return;
            _animator.SetFloat(AnimSpeed, _agent.velocity.magnitude);
        }

        void SetState(CreatureState s) => State.Value = s;

        // ─── Companion Command ────────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void CommandAttackTargetServerRpc(NetworkObjectReference targetRef)
        {
            if (State.Value != CreatureState.Tamed) return;
            if (targetRef.TryGet(out var obj))
            {
                _target = obj.transform;
                SetState(CreatureState.Chase);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void CommandFollowServerRpc() => SetState(CreatureState.Tamed);

        [ServerRpc(RequireOwnership = false)]
        public void CommandStayServerRpc() => _agent.SetDestination(transform.position);

        // ─── Gizmos ───────────────────────────────────────────────
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
