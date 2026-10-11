using UnityEngine;
using VContainer;
using VContainer.Unity;
using CatKeeper.Core;
using CatKeeper.Player;
using CatKeeper.UI;

namespace CatKeeper.Core.DI
{
    /// <summary>
    /// Escopo de vida central do CatKeeper usando VContainer.
    /// Registra instâncias do Core Loop, Interfaces de Mapa e Gerenciadores de UI.
    /// </summary>
    public sealed class CatKeeperLifetimeScope : LifetimeScope
    {
        [Header("Scene Component Overrides (Opcional - Busca dinâmica se nulo)")]
        [SerializeField] private CatSystem _catSystem;
        [SerializeField] private UIManager _uiManager;
        [SerializeField] private WaveManager _waveManager;
        [SerializeField] private AudioManager _audioManager;

        protected override void Configure(IContainerBuilder builder)
        {
            // 1. Registro de Serviços e Âncoras do Mapa (Multi-Map Scalability)
            RegisterMapAnchors(builder);

            // 2. Registro do Core Loop (Cat, Player, Waves)
            RegisterCoreSystems(builder);

            // 3. Registro de UI e Áudio
            RegisterInterfaceAndAudio(builder);
        }

        private void RegisterMapAnchors(IContainerBuilder builder)
        {
            // Busca o provedor de âncoras da cena atual (GameContext) ou registra o fallback
            var gameContext = FindFirstObjectByType<GameContext>();
            if (gameContext != null)
            {
                builder.RegisterComponent(gameContext).As<IMapAnchors>();
            }
            else
            {
                // Fallback caso a cena não possua GameContext explícito
                builder.Register<DefaultMapAnchors>(Lifetime.Scoped).As<IMapAnchors>();
            }
        }

        private void RegisterCoreSystems(IContainerBuilder builder)
        {
            if (_catSystem != null)
                builder.RegisterComponent(_catSystem);
            else
                builder.RegisterComponentInHierarchy<CatSystem>();

            if (_waveManager != null)
                builder.RegisterComponent(_waveManager);
            else
                builder.RegisterComponentInHierarchy<WaveManager>();

            // Registra busca automática de PlayerController na hierarquia
            builder.RegisterComponentInHierarchy<PlayerController>();
            builder.RegisterComponentInHierarchy<QuantumSurgeManager>();
            builder.RegisterComponentInHierarchy<InRunWallet>();
            builder.RegisterComponentInHierarchy<SaveManager>().As<ISaveService>().AsSelf();
            builder.RegisterComponentInHierarchy<MatchStatsTracker>().As<IMatchStatsService>().AsSelf();
            builder.RegisterComponentInHierarchy<HangarManager>();
            builder.RegisterComponentInHierarchy<HangarUI>();
        }

        private void RegisterInterfaceAndAudio(IContainerBuilder builder)
        {
            if (_uiManager != null)
                builder.RegisterComponent(_uiManager);
            else
                builder.RegisterComponentInHierarchy<UIManager>();

            if (_audioManager != null)
                builder.RegisterComponent(_audioManager).As<IAudioService>().AsSelf();
            else
                builder.RegisterComponentInHierarchy<AudioManager>().As<IAudioService>().AsSelf();

            builder.RegisterComponentInHierarchy<CatKeeperPoolManager>();
            builder.RegisterComponentInHierarchy<PauseMenuUI>();
            builder.RegisterComponentInHierarchy<MatchEndUI>();
        }
    }
}
