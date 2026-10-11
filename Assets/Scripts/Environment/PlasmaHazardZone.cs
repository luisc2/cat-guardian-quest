using System.Collections.Generic;
using UnityEngine;
using CatKeeper.Combat;

namespace CatKeeper.Environment
{
    /// <summary>
    /// PlasmaHazardZone — Zona de perigo de plasma para o Setor 02: Reator de Fusão.
    /// Causa dano contínuo leve a cada 1.5s em qualquer entidade (IDamageable) fora das passarelas seguras.
    /// Estritamente Zero-GC com pooling de timestamps e verificação limpa de colliders.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class PlasmaHazardZone : MonoBehaviour
    {
        [Header("Hazard Configuration")]
        [SerializeField] private float damagePerTick = 6f;
        [SerializeField] private float tickInterval = 1.5f;
        [SerializeField] private Color plasmaGlowColor = new Color(1f, 0.25f, 0f, 0.8f);

        private readonly Dictionary<int, float> _entityLastDamageTime = new Dictionary<int, float>(16);
        private readonly List<int> _staleKeys = new List<int>(8);

        private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            _renderer = GetComponent<Renderer>();
            _propBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            // Pulso visual do plasma sem alocação
            if (_renderer != null)
            {
                float pulse = 1f + 0.35f * Mathf.Sin(Time.time * 4f);
                _renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(EmissionColorProp, plasmaGlowColor * pulse);
                _renderer.SetPropertyBlock(_propBlock);
            }

            // Limpeza periódica de chaves obsoletas
            if (Time.frameCount % 120 == 0 && _entityLastDamageTime.Count > 0)
            {
                float now = Time.time;
                _staleKeys.Clear();
                foreach (var kvp in _entityLastDamageTime)
                {
                    if (now - kvp.Value > tickInterval * 4f) _staleKeys.Add(kvp.Key);
                }
                for (int i = 0; i < _staleKeys.Count; i++) _entityLastDamageTime.Remove(_staleKeys[i]);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (other == null) return;

            int id = other.GetInstanceID();
            float now = Time.time;

            if (_entityLastDamageTime.TryGetValue(id, out float lastTime))
            {
                if (now - lastTime < tickInterval) return;
            }

            _entityLastDamageTime[id] = now;

            if (other.TryGetComponent(out IDamageable target) && target.CanBeDamaged && target.IsAlive)
            {
                var dmg = new DamageInfo(damagePerTick, DamageType.Fire)
                {
                    Source = gameObject,
                    HitPoint = other.bounds.center,
                    HitNormal = Vector3.up
                };
                target.TakeDamage(dmg);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other != null) _entityLastDamageTime.Remove(other.GetInstanceID());
        }
    }
}
