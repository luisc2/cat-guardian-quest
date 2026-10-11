using System;
using UnityEngine;
using CatKeeper.Combat;
using CatKeeper.Core;

namespace CatKeeper.Player
{
    /// <summary>
    /// Controla vida do jogador e força o arremesso da âncora ao receber impactos severos.
    /// Implementa IDamageable para compatibilidade total com o ecossistema do jogo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerHealthAndDropController : MonoBehaviour, IDamageable
    {
        [Header("Health Settings")]
        [SerializeField] private float _maxHealth = 100f;
        [SerializeField] private float _currentHealth;

        [Header("Cat Drop Mechanics")]
        [Tooltip("Dano mínimo em um único golpe para forçar a soltura do gato.")]
        [SerializeField] private float _minDamageToForceDrop = 5f;
        [Tooltip("Força com que o gato é ejetado para longe ao sofrer impacto.")]
        [SerializeField] private float _catEjectionForce = 4.5f;
        [Tooltip("Cooldown de segurança (segundos) entre quedas forçadas consecutivas.")]
        [SerializeField] private float _dropCooldown = 1.2f;

        private float _lastDropTime = -10f;

        // Eventos desacoplados estáticos (Zero-GC)
        public static event Action<DamageData> OnPlayerDamaged;
        public static event Action<Vector3, float> OnForceDropCat;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public float HealthPercent => _maxHealth > 0f ? _currentHealth / _maxHealth : 0f;
        public bool IsAlive => _currentHealth > 0f;
        public bool CanBeDamaged => true;

        private void Awake()
        {
            _maxHealth += HangarManager.PermanentBonusHP;
            _currentHealth = _maxHealth;
        }

        /// <summary>
        /// Ponto de entrada chamado por ataques de Voidlings e projéteis.
        /// </summary>
        public void TakeDamage(DamageData damage)
        {
            if (_currentHealth <= 0f) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - damage.Amount);
            OnPlayerDamaged?.Invoke(damage);

            bool isCarryingCat = CatSystem.Instance != null && CatSystem.Instance.IsCarryingCat;
            bool cooldownExpired = (Time.time - _lastDropTime) >= _dropCooldown;

            if (isCarryingCat && damage.CausesForceDrop && damage.Amount >= _minDamageToForceDrop && cooldownExpired)
            {
                if (QuantumSurgeManager.TryConsumeEntropyShield())
                {
                    // Escudo de Entropia anulou a queda forçada do gato
                    return;
                }

                _lastDropTime = Time.time;

                Vector3 ejectDirection = damage.HitDirection.sqrMagnitude > 0.01f
                    ? damage.HitDirection.normalized
                    : -transform.forward;

                ejectDirection.y = 0f;
                ejectDirection.Normalize();

                OnForceDropCat?.Invoke(ejectDirection, _catEjectionForce);
            }
        }

        public DamageResult TakeDamage(DamageInfo info)
        {
            TakeDamage(new DamageData(info.GetFinalDamage(), -info.HitNormal, 5f, true));
            return new DamageResult
            {
                DamageDealt = info.GetFinalDamage(),
                WasKilled = _currentHealth <= 0f,
                DamageType = info.Type
            };
        }

        public void Kill()
        {
            TakeDamage(new DamageData(_currentHealth, -transform.forward, 5f, true));
        }

        public void Heal(float amount)
        {
            _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
        }

        public void ResetHealth()
        {
            _currentHealth = _maxHealth;
            _lastDropTime = -10f;
        }
    }
}
