using UnityEngine;

namespace CatKeeper
{
    [RequireComponent(typeof(SphereCollider))]
    public class CatPickup : MonoBehaviour
    {
        [Tooltip("Desired world-space radius for picking up the cat.")]
        [SerializeField] private float worldPickupRadius = 1.6f;
        private CatSystem _catSystem;

        private void Awake()
        {
            _catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindAnyObjectByType<CatSystem>();

            SphereCollider col = GetComponent<SphereCollider>();
            col.isTrigger = true;

            // Account for transform scale so world radius matches worldPickupRadius
            float scale = Mathf.Max(0.001f, transform.lossyScale.x);
            col.radius = worldPickupRadius / scale;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (_catSystem == null) _catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindAnyObjectByType<CatSystem>();
            if (_catSystem == null) return;
            if (_catSystem.State != CatSystem.CatState.Dropped) return;

            _catSystem.PickUpCat();
        }
    }
}