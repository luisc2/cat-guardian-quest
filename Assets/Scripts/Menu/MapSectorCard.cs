// ═══════════════════════════════════════════════════════════════════════════
// MapSectorCard.cs
// Attach : Prefab "MapSectorCard" — instanciado pelo MapSelectPanelUI.
//
// Hierarquia esperada do prefab:
//   MapSectorCard (RectTransform + Button + MapSectorCard)
//     ├── Img_Preview       (Image — preview do mapa)
//     ├── Img_AccentBar     (Image — barra de cor do setor, topo)
//     ├── Txt_SectorCode    (TMP_Text — "SETOR 01")
//     ├── Txt_MapName       (TMP_Text — "LABORATÓRIO ABANDONADO")
//     ├── Overlay_Locked    (GameObject — visível se bloqueado)
//     │     └── Img_Lock    (Image — ícone de cadeado)
//     └── Outline_Selected  (Image — borda de seleção, alpha 0 por padrão)
// ═══════════════════════════════════════════════════════════════════════════

using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace CatKeeper.Menu
{
    public class MapSectorCard : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        // ── Inspector ─────────────────────────────────────────────────────
        [Header("Elementos Visuais")]
        [SerializeField] private Image     imgPreview;
        [SerializeField] private Image     imgAccentBar;
        [SerializeField] private TMP_Text  txtSectorCode;
        [SerializeField] private TMP_Text  txtMapName;
        [SerializeField] private GameObject overlayLocked;
        [SerializeField] private Image     outlineSelected;

        [Header("Animação")]
        [SerializeField] private float hoverScale    = 1.06f;
        [SerializeField] private float animSpeed     = 8f;

        [Header("Áudio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip   hoverSFX;
        [SerializeField] private AudioClip   lockedSFX;

        // ── Estado ────────────────────────────────────────────────────────
        private MapInfo   _info;
        private bool      _unlocked;
        private bool      _selected;
        private bool      _hovered;
        private Action    _onClickCallback;

        public bool IsHovered => _hovered;
        public bool IsSelected => _selected;

        private Vector3   _baseScale;
        private Vector3   _targetScale;

        // ── Inicialização ─────────────────────────────────────────────────
        public void Initialize(MapInfo info, bool unlocked, Action onClickCallback)
        {
            _info            = info;
            _unlocked        = unlocked;
            _onClickCallback = onClickCallback;

            _baseScale  = transform.localScale;
            _targetScale = _baseScale;

            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            if (imgPreview    != null && _info.previewImage != null)
                imgPreview.sprite = _info.previewImage;

            if (imgAccentBar  != null)
                imgAccentBar.color = _info.accentColor;

            if (txtSectorCode != null)
                txtSectorCode.text = _info.sectorCode;

            if (txtMapName    != null)
            {
                txtMapName.text  = _info.displayName;
                txtMapName.color = _unlocked ? Color.white : new Color(0.4f, 0.4f, 0.4f);
            }

            if (overlayLocked != null)
                overlayLocked.SetActive(!_unlocked);

            SetSelected(false);
        }

        // ── Seleção Visual ────────────────────────────────────────────────
        public void SetSelected(bool selected)
        {
            _selected = selected;

            if (outlineSelected != null)
            {
                Color c = _info.accentColor;
                c.a = selected ? 1f : 0f;
                outlineSelected.color = c;
            }
        }

        // ── Hover / Click ─────────────────────────────────────────────────
        public void OnPointerEnter(PointerEventData _)
        {
            _hovered     = true;
            _targetScale = _baseScale * hoverScale;

            if (_unlocked)
                audioSource?.PlayOneShot(hoverSFX);
        }

        public void OnPointerExit(PointerEventData _)
        {
            _hovered     = false;
            _targetScale = _baseScale;
        }

        public void OnPointerClick(PointerEventData _)
        {
            if (!_unlocked)
            {
                audioSource?.PlayOneShot(lockedSFX);
                // TODO: animar cadeado com shake
                return;
            }

            _onClickCallback?.Invoke();
        }

        // ── Animação de Escala ────────────────────────────────────────────
        private void Update()
        {
            // Suavização de hover — sem Coroutine para evitar overhead
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                _targetScale,
                Time.unscaledDeltaTime * animSpeed);
        }
    }
}
