using UnityEngine;
using Unity.Netcode;

namespace Starfall.Vehicles
{
    public enum VehicleType { GroundRover, AlienMount, HoverBike }

    public class VehicleController : NetworkBehaviour
    {
        [Header("Identity")]
        public VehicleType vehicleType;
        public string vehicleName;

        [Header("Movement")]
        public float driveSpeed = 12f;
        public float turnSpeed = 80f;
        public float hoverHeight = 1.5f;  // only for HoverBike
        public float jumpForce = 6f;

        [Header("Stats")]
        public float maxHealth = 200f;
        public NetworkVariable<float> Health = new(200f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        [Header("Mount Points")]
        public Transform driverSeat;
        public Transform[] passengerSeats;

        private Rigidbody _rb;
        private ulong _driverClientId = ulong.MaxValue;
        private Player.PlayerController _driverPc;
        private bool _isDriven => _driverClientId != ulong.MaxValue;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            Health.Value = maxHealth;
        }

        void Update()
        {
            if (!IsOwner || _driverClientId != NetworkManager.Singleton.LocalClientId) return;
            HandleInput();
        }

        void HandleInput()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            bool jump = Input.GetButtonDown("Jump");

            MoveVehicleServerRpc(h, v, jump);

            if (Input.GetKeyDown(KeyCode.F))
                ExitVehicleServerRpc();
        }

        [ServerRpc]
        void MoveVehicleServerRpc(float h, float v, bool jump)
        {
            if (_rb == null) return;

            float speed = driveSpeed;

            // Apply pilot bonus
            if (_driverPc != null)
            {
                var cls = _driverPc.GetComponent<Player.ClassSelector>()?.SelectedClass;
                if (cls != null) speed *= cls.vehicleSpeedBonus;
            }

            Vector3 forward = transform.forward * v * speed;
            _rb.linearVelocity = new Vector3(forward.x, _rb.linearVelocity.y, forward.z);
            _rb.angularVelocity = Vector3.up * h * (turnSpeed * Mathf.Deg2Rad);

            if (vehicleType == VehicleType.HoverBike)
                HoverLogic();

            if (jump && IsGrounded())
                _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }

        void HoverLogic()
        {
            if (Physics.Raycast(transform.position, Vector3.down, out var hit, hoverHeight + 1f))
            {
                float err = hoverHeight - hit.distance;
                _rb.AddForce(Vector3.up * err * 50f);
            }
        }

        bool IsGrounded() =>
            Physics.Raycast(transform.position, Vector3.down, 1.2f);

        // ─── Mount / Dismount ─────────────────────────────────────
        [ServerRpc(RequireOwnership = false)]
        public void EnterVehicleServerRpc(ulong clientId)
        {
            if (_isDriven) return;

            _driverClientId = clientId;
            var netObj = NetworkManager.Singleton.ConnectedClients[clientId]?.PlayerObject;
            if (netObj != null)
            {
                _driverPc = netObj.GetComponent<Player.PlayerController>();
                _driverPc.GetComponent<CharacterController>().enabled = false;
                netObj.transform.SetParent(driverSeat);
                netObj.transform.localPosition = Vector3.zero;
                netObj.transform.localRotation = Quaternion.identity;
            }

            MountedClientRpc(clientId);
        }

        [ServerRpc(RequireOwnership = false)]
        void ExitVehicleServerRpc()
        {
            if (!_isDriven) return;

            var netObj = NetworkManager.Singleton.ConnectedClients[_driverClientId]?.PlayerObject;
            if (netObj != null)
            {
                netObj.transform.SetParent(null);
                netObj.transform.position = transform.position + transform.right * 2f;
                var cc = netObj.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = true;
            }

            _driverClientId = ulong.MaxValue;
            _driverPc = null;
        }

        [ClientRpc]
        void MountedClientRpc(ulong clientId)
        {
            if (NetworkManager.Singleton.LocalClientId == clientId)
                UI.UIManager.Instance?.ShowNotification($"Driving: {vehicleName}");
        }

        // ─── Damage ───────────────────────────────────────────────
        public void TakeDamage(float amount)
        {
            if (!IsServer) return;
            Health.Value = Mathf.Max(0f, Health.Value - amount);
            if (Health.Value <= 0f) DestroyVehicleServerRpc();
        }

        [ServerRpc]
        void DestroyVehicleServerRpc()
        {
            ExitVehicleServerRpc();
            // Spawn explosion FX then despawn
            GetComponent<NetworkObject>().Despawn();
        }
    }
}
