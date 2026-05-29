using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

namespace Starfall.AI
{
    public class CreatureCompanionManager : NetworkBehaviour
    {
        public static CreatureCompanionManager Instance { get; private set; }

        private List<CreatureAI> _companions = new();

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void RegisterCompanion(CreatureAI creature)
        {
            if (!_companions.Contains(creature))
                _companions.Add(creature);
        }

        public void UnregisterCompanion(CreatureAI creature) => _companions.Remove(creature);

        // ─── Crew-wide commands ───────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void CommandAllFollowServerRpc()
        {
            foreach (var c in _companions) c.CommandFollowServerRpc();
        }

        [ServerRpc(RequireOwnership = false)]
        public void CommandAllStayServerRpc()
        {
            foreach (var c in _companions) c.CommandStayServerRpc();
        }

        [ServerRpc(RequireOwnership = false)]
        public void CommandAllAttackServerRpc(NetworkObjectReference target)
        {
            foreach (var c in _companions) c.CommandAttackTargetServerRpc(target);
        }

        public int CompanionCount => _companions.Count;

        public List<CreatureAI> GetAllCompanions() => new(_companions);
    }
}
