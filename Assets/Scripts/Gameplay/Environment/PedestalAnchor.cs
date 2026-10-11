using UnityEngine;

namespace CatKeeper
{
    public enum PedestalVisualState
    {
        Inactive,
        Active,
        HazardWarning
    }

    [SelectionBase]
    public class PedestalAnchor : MonoBehaviour
    {
        [Header("Visual References")]
        [SerializeField] private Light _beaconLight;
        [SerializeField] private MeshRenderer _baseRenderer;
        [SerializeField] private Transform _catSnapPoint;

        [Header("State Colors")]
        [SerializeField] private Color _activeColor = new Color(0.2f, 0.8f, 1f, 1f);     // Ciano Quântico
        [SerializeField] private Color _warningColor = new Color(1f, 0.3f, 0.1f, 1f);   // Âmbar/Vermelho Alerta
        [SerializeField] private Color _inactiveColor = new Color(0.1f, 0.1f, 0.15f, 1f); // Apagado

        private static readonly int EmissionColorHash = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _propBlock;

        public Transform CatSnapPoint => _catSnapPoint != null ? _catSnapPoint : transform;
        public bool IsOccupied { get; set; }

        public void PlaceCat(CatSystem catSystem)
        {
            IsOccupied = true;
            SetVisualState(PedestalVisualState.Active);
            if (catSystem != null)
            {
                catSystem.SnapToPedestal(this);
            }
        }

        private void Awake()
        {
            _propBlock = new MaterialPropertyBlock();
            SetVisualState(PedestalVisualState.Inactive);
        }

        public void SetVisualState(PedestalVisualState state)
        {
            Color targetColor = state switch
            {
                PedestalVisualState.Active => _activeColor,
                PedestalVisualState.HazardWarning => _warningColor,
                _ => _inactiveColor
            };

            if (_beaconLight != null)
            {
                _beaconLight.enabled = state != PedestalVisualState.Inactive;
                _beaconLight.color = targetColor;
            }

            if (_baseRenderer != null)
            {
                _baseRenderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(EmissionColorHash, targetColor);
                _baseRenderer.SetPropertyBlock(_propBlock);
            }
        }
    }
}
