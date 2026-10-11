// ═══════════════════════════════════════════════════════════════════════════
// OptionsPanelUI.cs
// Attach : GameObject "Panel_Options".
//
// Opções disponíveis:
//   • Volume de música (slider)
//   • Volume de SFX (slider)
//   • Vibração / Haptics (toggle) — mobile
//   • Qualidade gráfica (Low / Medium / High) — afeta renderScale
//   • Idioma (preparado para localização futura)
//
// Persistência via PlayerPrefs — mesmas keys usadas pelo SoundManager
// e MobileHaptics em jogo, garantindo consistência entre sessões.
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.Menu
{
    public class OptionsPanelUI : MonoBehaviour
    {
        // ── PlayerPrefs Keys (mesmas usadas pelos sistemas em jogo) ───────
        private const string KEY_MUSIC_VOL   = "CK_MusicVolume";
        private const string KEY_SFX_VOL     = "CK_SFXVolume";
        private const string KEY_HAPTICS     = "CK_HapticsEnabled";
        private const string KEY_QUALITY     = "CK_GraphicsQuality";

        // ── Inspector ─────────────────────────────────────────────────────
        [Header("Áudio")]
        [SerializeField] private Slider   sliderMusic;
        [SerializeField] private Slider   sliderSFX;
        [SerializeField] private TMP_Text labelMusicValue;
        [SerializeField] private TMP_Text labelSFXValue;

        [Header("Haptics (Mobile)")]
        [SerializeField] private Toggle   toggleHaptics;
        [SerializeField] private GameObject hapticsRow;   // ocultar no PC

        [Header("Qualidade Gráfica")]
        [SerializeField] private Button   btnQualityLow;
        [SerializeField] private Button   btnQualityMed;
        [SerializeField] private Button   btnQualityHigh;
        [SerializeField] private Color    selectedQualityColor   = new Color(0f, 1f, 0.93f);
        [SerializeField] private Color    deselectedQualityColor = new Color(0.2f, 0.2f, 0.2f);

        // ── Qualidade → RenderScale mapeamento ────────────────────────────
        // Mantido separado do código de jogo para não criar dependência
        private static readonly float[] QualityRenderScale = { 0.75f, 0.90f, 1.00f };

        private int _currentQuality = 1;  // padrão: Medium

        // ── Unity ─────────────────────────────────────────────────────────
        private void OnEnable()
        {
            LoadAndApplySettings();
            BindEvents();

            // Esconder haptics em plataformas não-mobile
#if !UNITY_ANDROID && !UNITY_IOS
            if (hapticsRow != null) hapticsRow.SetActive(false);
#endif
        }

        private void OnDisable()
        {
            UnbindEvents();
            SaveSettings();
        }

        // ── Carregamento ──────────────────────────────────────────────────
        private void LoadAndApplySettings()
        {
            // Volume
            float musicVol = PlayerPrefs.GetFloat(KEY_MUSIC_VOL, 0.7f);
            float sfxVol   = PlayerPrefs.GetFloat(KEY_SFX_VOL,   0.9f);

            if (sliderMusic != null) { sliderMusic.value = musicVol; UpdateMusicLabel(musicVol); }
            if (sliderSFX   != null) { sliderSFX.value   = sfxVol;   UpdateSFXLabel(sfxVol); }

            // Haptics
            bool haptics = PlayerPrefs.GetInt(KEY_HAPTICS, 1) == 1;
            if (toggleHaptics != null) toggleHaptics.isOn = haptics;

            // Qualidade
            _currentQuality = PlayerPrefs.GetInt(KEY_QUALITY, 1);
            ApplyQualityVisual(_currentQuality);
        }

        // ── Bind/Unbind ───────────────────────────────────────────────────
        private void BindEvents()
        {
            if (sliderMusic     != null) sliderMusic.onValueChanged.AddListener(OnMusicChanged);
            if (sliderSFX       != null) sliderSFX.onValueChanged.AddListener(OnSFXChanged);
            if (toggleHaptics   != null) toggleHaptics.onValueChanged.AddListener(OnHapticsChanged);
            if (btnQualityLow   != null) btnQualityLow.onClick.AddListener(()  => SetQuality(0));
            if (btnQualityMed   != null) btnQualityMed.onClick.AddListener(()  => SetQuality(1));
            if (btnQualityHigh  != null) btnQualityHigh.onClick.AddListener(() => SetQuality(2));
        }

        private void UnbindEvents()
        {
            if (sliderMusic     != null) sliderMusic.onValueChanged.RemoveListener(OnMusicChanged);
            if (sliderSFX       != null) sliderSFX.onValueChanged.RemoveListener(OnSFXChanged);
            if (toggleHaptics   != null) toggleHaptics.onValueChanged.RemoveListener(OnHapticsChanged);
            if (btnQualityLow   != null) btnQualityLow.onClick.RemoveAllListeners();
            if (btnQualityMed   != null) btnQualityMed.onClick.RemoveAllListeners();
            if (btnQualityHigh  != null) btnQualityHigh.onClick.RemoveAllListeners();
        }

        // ── Handlers de UI ────────────────────────────────────────────────
        private void OnMusicChanged(float value)
        {
            UpdateMusicLabel(value);
            // SoundManager em jogo lê de PlayerPrefs ao iniciar cena
            // Aqui enviamos via evento estático se o SoundManager estiver ativo
            GameEvents.RaiseMusicVolumeChanged(value);
        }

        private void OnSFXChanged(float value)
        {
            UpdateSFXLabel(value);
            GameEvents.RaiseSFXVolumeChanged(value);
        }

        private void OnHapticsChanged(bool enabled)
        {
            // MobileHaptics.cs lê este PlayerPrefs antes de vibrar
            PlayerPrefs.SetInt(KEY_HAPTICS, enabled ? 1 : 0);
        }

        private void SetQuality(int level)
        {
            _currentQuality = Mathf.Clamp(level, 0, 2);
            ApplyQualityVisual(_currentQuality);
            // AdaptivePerformanceScaler respeita este valor como baseline
            GameEvents.RaiseGraphicsQualityChanged(_currentQuality);
        }

        // ── Visuais de Qualidade ──────────────────────────────────────────
        private void ApplyQualityVisual(int level)
        {
            SetButtonColor(btnQualityLow,  level == 0);
            SetButtonColor(btnQualityMed,  level == 1);
            SetButtonColor(btnQualityHigh, level == 2);
        }

        private void SetButtonColor(Button btn, bool selected)
        {
            if (btn == null) return;
            ColorBlock cb = btn.colors;
            cb.normalColor = selected ? selectedQualityColor : deselectedQualityColor;
            btn.colors = cb;
        }

        // ── Labels ────────────────────────────────────────────────────────
        private void UpdateMusicLabel(float v)
        {
            if (labelMusicValue != null)
                labelMusicValue.text = Mathf.RoundToInt(v * 100f).ToString();
        }

        private void UpdateSFXLabel(float v)
        {
            if (labelSFXValue != null)
                labelSFXValue.text = Mathf.RoundToInt(v * 100f).ToString();
        }

        // ── Persistência ─────────────────────────────────────────────────
        private void SaveSettings()
        {
            if (sliderMusic   != null) PlayerPrefs.SetFloat(KEY_MUSIC_VOL, sliderMusic.value);
            if (sliderSFX     != null) PlayerPrefs.SetFloat(KEY_SFX_VOL,   sliderSFX.value);
            PlayerPrefs.SetInt(KEY_QUALITY, _currentQuality);
            PlayerPrefs.Save();
        }
    }
}
