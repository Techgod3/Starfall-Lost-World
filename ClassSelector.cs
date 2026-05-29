using UnityEngine;
using Unity.Netcode;

namespace Starfall.Player
{
    public class ClassSelector : NetworkBehaviour
    {
        public ScientistClass[] allClasses;

        public NetworkVariable<int> SelectedClassIndex = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public ScientistClass SelectedClass =>
            (allClasses != null && SelectedClassIndex.Value < allClasses.Length)
                ? allClasses[SelectedClassIndex.Value]
                : null;

        [ServerRpc]
        public void ApplyClassServerRpc(int index)
        {
            if (index < 0 || allClasses == null || index >= allClasses.Length) return;
            SelectedClassIndex.Value = index;

            var pc = GetComponent<PlayerController>();
            if (pc != null) allClasses[index].Apply(pc);

            // Give starting items
            var inv = GetComponent<Items.SurvivalInventory>();
            if (inv != null)
                foreach (var id in allClasses[index].startingItemIds)
                    inv.AddItemServerRpc(id, 1);

            AppliedClientRpc(index);
        }

        [ClientRpc]
        void AppliedClientRpc(int index)
        {
            if (IsOwner && allClasses != null && index < allClasses.Length)
                UI.UIManager.Instance?.ShowNotification($"Class: {allClasses[index].className}");
        }
    }
}
