using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// ArenaLimboRescue — safety net volume placed beneath the arena floor.
    /// If any key game entity (Player, Cat, or Enemy) falls through physics into the void,
    /// this trigger catches it and safely teleports it back to the arena surface.
    /// Supports dynamic map anchors for multi-map scalability.
    /// </summary>
    [DisallowMultipleComponent]
    public class ArenaLimboRescue : MonoBehaviour
    {
        [Header("Respawn Anchors (Multi-Map Scalable)")]
        [Tooltip("Optional map anchor for player respawn. If null, safePlayerPosition is used.")]
        [SerializeField] private Transform _playerRespawnAnchor;
        [Tooltip("Fallback player respawn coordinate.")]
        [SerializeField] private Vector3 _safePlayerPosition = new Vector3(0f, 1f, -6f);

        [Tooltip("Optional map anchor for cat respawn. If null, safeCatPosition is used.")]
        [SerializeField] private Transform _catRespawnAnchor;
        [Tooltip("Fallback cat respawn coordinate.")]
        [SerializeField] private Vector3 _safeCatPosition = new Vector3(0f, 1f, 0f);

        private void OnTriggerEnter(Collider other)
        {
            // 1. Inimigo caiu: Insta-kill dopaminérgico
            if (other.CompareTag("Enemy"))
            {
                if (other.TryGetComponent(out EnemyHealth enemyHealth))
                {
                    enemyHealth.TakeDamage(new DamageInfo(99999f));
                }
                return;
            }

            // 2. Gato caiu sozinho no abismo: Recupera para o pedestal ativo
            if (other.CompareTag("CatAnchor") || other.CompareTag("Cat"))
            {
                Debug.LogWarning($"[ArenaLimboRescue] Cat '{other.name}' at pos {other.transform.position} triggered rescue!");
                var catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindAnyObjectByType<CatSystem>();
                if (catSystem != null)
                {
                    catSystem.ResetCatToPedestal();
                }
                else
                {
                    Transform targetAnchor = CatPedestalNetwork.Instance != null 
                        ? CatPedestalNetwork.Instance.CurrentSnapTransform 
                        : (_catRespawnAnchor != null ? _catRespawnAnchor : transform);
                    other.transform.position = targetAnchor.position;
                }
                return;
            }

            // 3. Jogador caiu: Resgate com penalidade de HP (sem morte instantânea frustrante)
            if (other.CompareTag("Player"))
            {
                Transform safeSpawn = CatPedestalNetwork.Instance != null 
                    ? CatPedestalNetwork.Instance.CurrentSnapTransform 
                    : (_playerRespawnAnchor != null ? _playerRespawnAnchor : transform);

                // Desativa momentaneamente o CharacterController para teleporte limpo
                if (other.TryGetComponent(out CharacterController cc))
                {
                    cc.enabled = false;
                    other.transform.position = safeSpawn.position + Vector3.up * 0.5f;
                    cc.enabled = true;
                }
                else
                {
                    other.transform.position = safeSpawn.position + Vector3.up * 0.5f;
                }

                Debug.LogWarning($"[ArenaLimboRescue] Player rescued from void to {safeSpawn.position}!");
            }
        }
    }
}
