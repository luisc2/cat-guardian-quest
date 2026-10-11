# 🐾 CatKeeper — Documentação de Arquitetura & Guia do Projeto

> **Engine:** Unity 6 (6000.0.74f1)  
> **Render Pipeline:** Universal Render Pipeline (URP)  
> **Target Platforms:** PC / Mobile (Android/iOS) / WebGL Mobile  
> **Web Platform:** Vite + React + Tailwind + Supabase (Lovable)  
> **Gênero:** Top-Down Sci-Fi Roguelite / Arena Defense  

---

## 📑 Sumário Executivo

**CatKeeper** é um jogo de ação tática e sobrevivência em visão isométrica/top-down. O jogador explora instalações científicas abandonadas pós-colapso dimensional enquanto protege uma criatura fundamental: o **Gato Quântico** (Âncora de Realidade). 

O projeto foi construído sobre três pilares de engenharia:
1. **Escalabilidade Multi-Mapas:** Desacoplamento total de coordenadas absolutas e dados de cena para suportar múltiplos mapas e biomas.
2. **Polimorfismo e Reusabilidade:** Hierarquias de classes abstratas e interfaces (`IDamageable`, `WeaponBase`, `PickupBase`, `IAudioService`, `ISaveService`, `IMatchStatsService`) que permitem adicionar novos conteúdos sem alterar lógica existente.
3. **Simulação vs. Apresentação (Zero-GC):** Lógica pura de gameplay desacoplada de efeitos visuais e áudio, com pooling de objetos (`CatKeeperPoolManager`) e alocações nulas durante o combate.

---

## 🎮 Core Loop do Jogo

```mermaid
flowchart TD
    Start([Início da Partida]) --> Pedestal[Gato repousa no Pedestal]
    Pedestal --> Combat[Início da Onda: Inimigos invadem]
    Combat --> Strategy{Decisão Tática}
    Strategy -->|Largar Gato| SoloCombat[Combate Ágil / Tiro Preciso / Gato Vulnerável]
    Strategy -->|Carregar Gato| BuffedCombat[Aura Quântica / Magnetismo Expandido / Foco dos Inimigos]
    SoloCombat --> KillEnemies[Inimigos Derrotados]
    BuffedCombat --> KillEnemies
    KillEnemies --> Drops[Drops Físicos de Fragmentos de Dados]
    Drops --> Collect[Coleta Magnética de Recursos]
    Collect --> EndWave{Fim da Onda}
    EndWave -->|Inter-Wave| Shop[Nomad Station: Loja de Upgrades & Quantum Surge]
    Shop --> NextWave[Próxima Onda com Dificuldade Escalonada]
    NextWave --> Combat
    Combat -->|Estabilidade = 0| GameOver([Colapso da Realidade])
```

---

## 🏗️ Princípios de Arquitetura & Clean Code

O projeto segue rigorosamente os princípios **SOLID**, injeção de dependências **VContainer** e as melhores práticas do ecossistema Unity:

### 1. Separação Estrita: Simulação vs. Apresentação
- Classes de mecânica (`EnemyHealth`, `WaveManager`, `CatSystem`) processam dados, fórmulas de dano e estados.
- Feedbacks visuais e sonoros (`EnemyHitFeedback`, `CameraFeedbackController`, `CatAuraEffect`, `AudioManager`) escutam eventos ou reagem de forma desacoplada via interfaces.

### 2. Comunicação Orientada a Eventos & Injeção de Dependência
- Dependências são injetadas via método `[VContainer.Inject] public void Construct(...)`.
- `MatchEndUI` recebe `IAudioService`, `ISaveService` e `IMatchStatsService` via VContainer.
- `WaveManager` descobre âncoras da arena via `IMapAnchors`.

### 3. Alta Performance & Zero-GC em Runtime
- **Object Pooling Centralizado (`CatKeeperPoolManager` / `ObjectPooler`):** Projéteis, partículas de impacto, morte quântica e pickups são reciclados em memória pré-alocada.
- **MaterialPropertyBlock (`EnemyHitFeedback.cs`):** Flash de hit nos inimigos sem clonar materiais em runtime.

---

## 🗺️ Escalabilidade Multi-Mapas (Multi-Map Architecture)

Qualquer nova cena é plug-and-play implementando o contrato de mapa:
1. **Âncoras de Infiltração:** Marcadas com Tag `"SpawnPoint"` ou fornecidas via `IMapAnchors.MapSpawnPoints`.
2. **Âncora da Relíquia/Pedestal:** Marcada com Tag `"Pedestal"` ou fornecida via `IMapAnchors.PedestalAnchor`.
3. **Superfície NavMesh Válida:** O `WaveManager.ResolveSafeSpawnPosition()` resolve no NavMesh automaticamente.
4. **Volume de Limbo Rescue:** `ArenaLimboRescue` abaixo do chão para resgate de entidades caídas.

---

## 🌐 Web Portal, Backend & WebGL Bridge (Lovable / Supabase)

O ecossistema **CatKeeper** inclui uma plataforma web interativa com ranking global e cofre de dados em tempo real:
- **Build WebGL Mobile/Desktop:** Hospedada na pasta `public/game/` (`index.html`, `Build/CatKeeper.data`, `Build/CatKeeper.wasm`).
- **Bridge WebGL (`CatKeeperBridge.jslib`):** Comunicação entre Unity e a página web via `window.parent.postMessage({ type: "catkeeper_run", ... })` ao término de cada partida.
- **Backend & Database:** Drizzle ORM + Supabase PostgreSQL gerenciando persistência de recordes e perfis de Guardiões.

### Desenvolvimento Web Local:
```sh
npm install
npm run dev
```

### Desenvolvimento Unity:
- Abra o projeto com Unity 6 (6000.0.74f1) Universal Render Pipeline (URP).
- Para compilar a solução: `dotnet build CatKeep.sln`.
