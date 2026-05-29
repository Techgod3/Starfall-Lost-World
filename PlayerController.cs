using UnityEngine;
using Unity.Netcode;
using Cinemachine;

namespace Starfall.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : NetworkBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 5f;
        public float sprintSpeed = 9f;
        public float jumpForce = 6f;
        public float gravity = -20f;
        public float crouchHeight = 1f;
        public float standHeight = 2f;

        [Header("Camera")]
        public CinemachineVirtualCamera virtualCamera;
        public Transform cameraFollowTarget;
        public float mouseSensitivity = 2f;
        public float minPitch = -80f;
        public float maxPitch = 80f;

        [Header("Jetpack")]
        public bool hasJetpack = false;
        public float jetpackForce = 8f;
        public float jetpackFuel = 100f;
        public float jetpackFuelDrainRate = 20f;
        public float jetpackFuelRechargeRate = 10f;

        [Header("Survival Stats")]
        public float maxHealth = 100f;
        public float maxOxygen = 100f;
        public float maxHunger = 100f;
        public float maxThirst = 100f;
        public float maxStamina = 100f;

        public float hungerDrainRate = 1f;
        public float thirstDrainRate = 1.5f;
        public float oxygenDrainRate = 5f;
        public float staminaDrainRate = 15f;
        public float staminaRegenRate = 10f;

        [Header("Damage / Death")]
        public float fallDamageThreshold = 8f;
        public Transform respawnPoint;

        // Networked stats
        public NetworkVariable<float> Health = new(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> Oxygen = new(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> Hunger = new(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<float> Thirst = new(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> IsDead = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // Private refs
        CharacterController _cc;
        Vector3 _velocity;
        float _pitch;
        float _currentJetpackFuel;
        bool _isSprinting;
        bool _isCrouching;
        float _lastLandSpeed;
        bool _wasGrounded;
        float _stamina;

        // Events
        public System.Action OnDeath;
        public System.Action OnRespawn;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _currentJetpackFuel = jetpackFuel;
            _stamina = maxStamina;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            if (virtualCamera) virtualCamera.Priority = 10;
            Cursor.lockState = CursorLockMode.Locked;
        }

        void Update()
        {
            if (!IsOwner || !IsSpawned) return;
            if (IsDead.Value) return;

            HandleCamera();
            HandleMovement();
            HandleJetpack();
            HandleSurvivalDrain();
            HandleFallDamage();
        }

        // ─── Camera ───────────────────────────────────────────────
        void HandleCamera()
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            _pitch -= mouseY;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

            cameraFollowTarget.localEulerAngles = new Vector3(_pitch, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }

        // ─── Movement ─────────────────────────────────────────────
        void HandleMovement()
        {
            bool grounded = _cc.isGrounded;

            if (grounded && _velocity.y < 0f) _velocity.y = -2f;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 move = (transform.right * h + transform.forward * v).normalized;

            _isSprinting = Input.GetKey(KeyCode.LeftShift) && move.magnitude > 0f && _stamina > 0f;
            _isCrouching = Input.GetKey(KeyCode.LeftControl);

            float speed = _isSprinting ? sprintSpeed : walkSpeed;
            if (_isCrouching) { speed *= 0.5f; SetCrouchHeight(true); }
            else SetCrouchHeight(false);

            // Stamina
            if (_isSprinting) _stamina = Mathf.Max(0f, _stamina - staminaDrainRate * Time.deltaTime);
            else _stamina = Mathf.Min(maxStamina, _stamina + staminaRegenRate * Time.deltaTime);

            _cc.Move(move * speed * Time.deltaTime);

            // Jump
            if (Input.GetButtonDown("Jump") && grounded)
                _velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);

            _velocity.y += gravity * Time.deltaTime;
            _cc.Move(_velocity * Time.deltaTime);

            _wasGrounded = grounded;
        }

        void SetCrouchHeight(bool crouching)
        {
            _cc.height = crouching ? crouchHeight : standHeight;
        }

        // ─── Jetpack ──────────────────────────────────────────────
        void HandleJetpack()
        {
            if (!hasJetpack) return;

            if (Input.GetKey(KeyCode.Space) && !_cc.isGrounded && _currentJetpackFuel > 0f)
            {
                _velocity.y += jetpackForce * Time.deltaTime;
                _currentJetpackFuel -= jetpackFuelDrainRate * Time.deltaTime;
            }
            else if (_cc.isGrounded)
            {
                _currentJetpackFuel = Mathf.Min(jetpackFuel, _currentJetpackFuel + jetpackFuelRechargeRate * Time.deltaTime);
            }
        }

        // ─── Survival Drain ───────────────────────────────────────
        void HandleSurvivalDrain()
        {
            if (!IsServer) return;

            Hunger.Value = Mathf.Max(0f, Hunger.Value - hungerDrainRate * Time.deltaTime);
            Thirst.Value = Mathf.Max(0f, Thirst.Value - thirstDrainRate * Time.deltaTime);

            // Starvation / dehydration damage
            if (Hunger.Value <= 0f || Thirst.Value <= 0f)
                TakeDamage(2f * Time.deltaTime);
        }

        // ─── Fall Damage ──────────────────────────────────────────
        void HandleFallDamage()
        {
            bool grounded = _cc.isGrounded;
            if (!_wasGrounded && grounded)
            {
                float fallSpeed = Mathf.Abs(_velocity.y);
                if (fallSpeed > fallDamageThreshold)
                {
                    float dmg = (fallSpeed - fallDamageThreshold) * 5f;
                    TakeDamageServerRpc(dmg);
                }
            }
        }

        // ─── Damage / Healing ─────────────────────────────────────
        public void TakeDamage(float amount)
        {
            if (!IsServer || IsDead.Value) return;
            Health.Value = Mathf.Max(0f, Health.Value - amount);
            if (Health.Value <= 0f) Die();
        }

        [ServerRpc]
        public void TakeDamageServerRpc(float amount) => TakeDamage(amount);

        public void Heal(float amount)
        {
            if (!IsServer || IsDead.Value) return;
            Health.Value = Mathf.Min(maxHealth, Health.Value + amount);
        }

        public void RestoreOxygen(float amount)
        {
            if (!IsServer) return;
            Oxygen.Value = Mathf.Min(maxOxygen, Oxygen.Value + amount);
        }

        public void ConsumeFood(float hunger, float thirst)
        {
            if (!IsServer) return;
            Hunger.Value = Mathf.Min(maxHunger, Hunger.Value + hunger);
            Thirst.Value = Mathf.Min(maxThirst, Thirst.Value + thirst);
        }

        // ─── Death / Respawn ──────────────────────────────────────
        void Die()
        {
            IsDead.Value = true;
            OnDeath?.Invoke();
            NotifyDeathClientRpc();
        }

        [ClientRpc]
        void NotifyDeathClientRpc()
        {
            if (IsOwner) OnDeath?.Invoke();
        }

        [ServerRpc]
        public void RequestRespawnServerRpc()
        {
            if (!IsDead.Value) return;
            Health.Value = maxHealth * 0.5f;
            Hunger.Value = maxHunger * 0.5f;
            Thirst.Value = maxThirst * 0.5f;
            Oxygen.Value = maxOxygen;
            IsDead.Value = false;

            Vector3 spawnPos = respawnPoint ? respawnPoint.position : Vector3.zero;
            TeleportClientRpc(spawnPos);
        }

        [ClientRpc]
        void TeleportClientRpc(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
            OnRespawn?.Invoke();
        }

        // ─── Oxygen Zone Drain (called by BiomeZone) ──────────────
        public void DrainOxygen(float rate)
        {
            if (!IsServer) return;
            Oxygen.Value = Mathf.Max(0f, Oxygen.Value - rate * Time.deltaTime);
            if (Oxygen.Value <= 0f) TakeDamage(5f * Time.deltaTime);
        }

        // ─── Public Accessors ─────────────────────────────────────
        public float GetStamina() => _stamina;
        public float GetJetpackFuel() => _currentJetpackFuel;
        public bool IsSprinting => _isSprinting;
        public bool IsCrouching => _isCrouching;
    }
}
