using UnityEngine;

namespace CatKeeper
{
    public class Sector04VacuumZone : MonoBehaviour
    {
        [SerializeField] private float _dragMultiplier = 0.4f;      // 60% menos atrito
        [SerializeField] private float _dashMultiplier = 1.5f;      // 1.5x distância de dash

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") && other.TryGetComponent(out IMicroGravityTarget target))
            {
                target.OnEnterMicroGravity(_dragMultiplier, _dashMultiplier);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") && other.TryGetComponent(out IMicroGravityTarget target))
            {
                target.OnExitMicroGravity();
            }
        }
    }
}
