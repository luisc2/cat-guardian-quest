using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// AlarmLightFlicker — pulses or flickers an emergency alarm light.
    /// Mobile-optimized: zero heap allocation, single Math sine pulse.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class AlarmLightFlicker : MonoBehaviour
    {
        [Tooltip("Minimum light intensity during pulse.")]
        [SerializeField] private float minIntensity = 0.6f;

        [Tooltip("Maximum light intensity during pulse.")]
        [SerializeField] private float maxIntensity = 2.8f;

        [Tooltip("Pulse speed in cycles per second.")]
        [SerializeField] private float pulseSpeed = 2.5f;

        [Tooltip("Optional phase offset so multiple lights don't pulse identically.")]
        [SerializeField] private float phaseOffset = 0f;

        private Light _light;

        private void Awake()
        {
            _light = GetComponent<Light>();
        }

        private void Update()
        {
            if (_light == null) return;

            float wave = (Mathf.Sin((Time.time * pulseSpeed) + phaseOffset) + 1f) * 0.5f;
            _light.intensity = Mathf.Lerp(minIntensity, maxIntensity, wave);
        }
    }
}
