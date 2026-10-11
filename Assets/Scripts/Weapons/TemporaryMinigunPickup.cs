using UnityEngine;

namespace CatKeeper
{
    public class TemporaryMinigunPickup : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 90f;
        [SerializeField] private float bobAmplitude = 0.3f;
        [SerializeField] private float bobFrequency = 2f;
        private Vector3 startPos;

        private void Start()
        {
            startPos = transform.position;
        }
        
        private void Update()
        {
            transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime);
            transform.position = startPos + Vector3.up * Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                Debug.Log("<color=orange>[CatKeeper]</color> Minigun Coletada! Cadência aumentada por 25s.");

                // Apply Minigun buff to PlayerCombat if it exists
                var combat = other.GetComponent<PlayerCombat>();
                if (combat != null) combat.ApplyMinigunBuff(25f);

                Destroy(gameObject);
            }
        }
    }
}
