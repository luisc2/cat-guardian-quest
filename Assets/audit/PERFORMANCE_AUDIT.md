# 🔬 CatKeeper — Auditoria de Performance Profunda

> **Data:** 2026-10-02 | **Escopo:** `Assets/Scripts/` completo  
> **Arquivos analisados:** 50+ scripts (prioritários + varredura global)

---

## Sumário Executivo

| Categoria | Alta | Média | Baixa | Total |
|-----------|------|-------|-------|-------|
| GC Allocations no Update | 3 | 4 | 2 | 9 |
| Find em Runtime | 5 | 8 | 3 | 16 |
| UI Canvas Issues | 2 | 3 | 2 | 7 |
| NavMesh / IA | 1 | 2 | 1 | 4 |
| Instantiate/Destroy gameplay | 4 | 3 | 2 | 9 |
| SaveManager desnecessário | 1 | 3 | 0 | 4 |
| **Total** | **16** | **23** | **10** | **49** |

---

## 🔴 CATEGORIA 1 — Alocações de GC no Update

### 🔴 [ALTA] CatSystem.cs — `FindAnyObjectByType` dentro de `Update()`

- **Arquivo:** `CatSystem.cs`
- **Linhas:** 155, 318, 337
- **Descrição:** `FindAnyObjectByType<PlayerController>()` é chamado dentro do `Update()` sempre que `_boundPlayer == null`. O padrão de null-guard parece seguro, mas durante frames de transição (ex: reset de sessão, respawn), `_boundPlayer` pode ser nulificado e o Find vai rodar num frame quente de gameplay.
- **Código problemático:**
  ```csharp
  // Linha 155 — dentro de Update(), no bloco CatState.Held
  if (_boundPlayer == null)
      _boundPlayer = FindAnyObjectByType<PlayerController>();
  
  // Linha 337 — dentro de NotifyPlayerDamaged() que é chamado frequentemente
  if (_boundPlayer == null)
      _boundPlayer = FindAnyObjectByType<PlayerController>();
  ```
- **Severidade:** 🔴 Alta
- **Impacto:** `FindAnyObjectByType` faz uma varredura linear em todos os MonoBehaviours da cena. Em frames com múltiplos danos, pode ser chamado várias vezes. Causa spike de CPU.
- **Fix:** Resolver em `Awake()` ou `Start()` e nunca nulificar `_boundPlayer` sem reatribuição imediata.

---

### 🔴 [ALTA] UIManager.cs — String Interpolation dentro de Handlers de Update (indireto)

- **Arquivo:** `UIManager.cs`
- **Linhas:** 358, 366, 439, 450, 525, 545, 552, 565-567, 573, 582, 609
- **Descrição:** Todos os métodos de atualização de HUD (`UpdateStability`, `UpdateWave`, `UpdateEnemies`, etc.) usam interpolação de string com `$"..."` diretamente no `text =` do TMP. Embora sejam event-driven (não Update direto), o padrão mais grave está em `UpdateStability` que usa um **loop de concatenação com `+=`**.
- **Código problemático mais severo:**
  ```csharp
  // Linha 521-524 — UpdateStability() — loop com += em string!
  string linksStr = "";  // allocação nova!
  for (int i = 0; i < _cachedMaxLinks; i++)
  {
      linksStr += (i < _cachedLinks) ? "◆" : "◇"; // allocação a cada iteração!
  }
  stabilityLabel.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}  [{linksStr}]";
  ```
  Este handler pode ser chamado toda vez que um inimigo causa dano (que é frequente). Com 3 links, isso são **3 alocações de string intermediárias + 2 finais = 5 alocações por chamada.**
- **Severidade:** 🔴 Alta
- **Impacto:** Alta frequência (a cada dano), 5+ alocações por call. Deve contribuir para GC stutters em combate intenso.
- **Fix:** Usar `StringBuilder` já instanciado (o arquivo já tem `sb` no `MatchEndUI.cs`!) e reaproveitar para `UpdateStability`.

---

### 🟡 [MÉDIA] EnemyAI.cs — `FindWithTag` dentro de `OnEnable` e `Update`

- **Arquivo:** `EnemyAI.cs`  
- **Linhas:** 232, 367
- **Descrição:** `GameObject.FindWithTag("Player")` é chamado em `OnEnable()` (toda vez que um inimigo é tirado do pool) e **dentro do `Update()`** como fallback quando `_playerTransform == null`. Cada spawn de inimigo e cada frame onde o player não foi cacheado corretamente resultam em busca linear por tag.
- **Código problemático:**
  ```csharp
  // Linha 232 — OnEnable (chamado a cada spawn do pool)
  _playerTransform = GameObject.FindWithTag("Player")?.transform;
  
  // Linha 367 — dentro de Update()!
  if (_playerTransform == null)
  {
      _playerTransform = GameObject.FindWithTag("Player")?.transform;
  }
  ```
- **Severidade:** 🟡 Média (o fallback no Update é raro, mas o OnEnable com pool é frequente)
- **Impacto:** Cada enemy spawn (~30 por wave) faz um `FindWithTag`. Com ondas de 30 inimigos, são 30 buscas por wave.
- **Fix:** O `IMapAnchors` injetado já expõe `ActivePlayer` — usar isso preferencialmente. O `FindWithTag` no OnEnable deveria ser um fallback só se `_mapAnchors == null`.

---

### 🟡 [MÉDIA] BossGorgonaAI.cs — `Camera.main?.GetComponent<>` em gameplay

- **Arquivo:** `Enemies/BossGorgonaAI.cs`
- **Linha:** 133
- **Descrição:** `Camera.main?.GetComponent<CameraFeedbackController>()` é chamado toda vez que o boss executa sua onda de choque. `Camera.main` internamente faz uma busca `FindGameObjectWithTag("MainCamera")` a cada acesso.
- **Código problemático:**
  ```csharp
  // Linha 133 — TriggerShockwave() chamado em gameplay
  var camFeedback = Camera.main?.GetComponent<CameraFeedbackController>();
  if (camFeedback != null) { camFeedback.Shake(0.6f, 0.4f); }
  ```
- **Severidade:** 🟡 Média
- **Impacto:** Baixa frequência (a cada ataque do boss), mas é um padrão ruim que pode escalar com mais bosses.
- **Fix:** Cachear em `Awake()` ou `Start()` como `private CameraFeedbackController _camFeedback`.

---

### 🟡 [MÉDIA] OffScreenThreatIndicator.cs — String interpolation `$"{Mathf.RoundToInt(distToPlayer)}m"` no LateUpdate por inimigo

- **Arquivo:** `OffScreenThreatIndicator.cs`
- **Linha:** 273
- **Descrição:** Para cada inimigo fora de tela (até 8), é feita uma nova alocação de string com interpolação dentro do `LateUpdate()`.
- **Código problemático:**
  ```csharp
  // Linha 273 — dentro de LateUpdate(), por cada enemy off-screen
  slot.DistanceText.text = $"{Mathf.RoundToInt(distToPlayer)}m";
  ```
- **Severidade:** 🟡 Média
- **Impacto:** Até 8 alocações de string por frame quando há ameaças fora de tela. Agravado por `ArrowText.text = "▲\n!"` e `ArrowText.text = "▲"` que também alocam toda vez que mudam.
- **Fix:** Usar `StringBuilder` compartilhado + cache do valor anterior para update só quando distância muda significativamente.

---

### 🟡 [MÉDIA] BossSingularityColossus.cs — `new Collider[]` alocado como campo de instância (não static)

> **Nota:** O buffer `_vortexBuffer` já é `static readonly` — CORRETO. Mas veja o campo em `BossGorgonaAI.cs`:

- **Arquivo:** `Enemies/BossGorgonaAI.cs`
- **Linha:** 30
- **Descrição:** `private Collider[] hitColliders = new Collider[16]` é campo de instância, o que está correto (não aloca no Update). Porém não é `readonly` nem `static`, deixando a porta aberta para reatribuição acidental.
- **Severidade:** 🟢 Baixa
- **Fix:** `private static readonly Collider[] _hitBuffer = new Collider[16];`

---

### 🟡 [MÉDIA] QuantumSurgeController.cs — `new List<>` alocado dentro de `DrawCards()`

- **Arquivo:** `Economy/QuantumSurgeController.cs`
- **Linha:** 156
- **Descrição:** Toda vez que o Quantum Surge abre (a cada milestone de onda), `DrawCards()` cria um `new List<QuantumSurgeCardSO>(cardPool)` para shuffle. Não está no Update, mas ocorre em transição de onda quando o jogo já está estressado.
- **Código problemático:**
  ```csharp
  // Linha 156 — dentro de DrawCards(), chamado por TriggerSurge()
  List<QuantumSurgeCardSO> tempPool = new List<QuantumSurgeCardSO>(cardPool); // nova alocação!
  ```
- **Severidade:** 🟡 Média
- **Impacto:** Alocação única por evento (low frequency), mas pode haver lag spike perceptível na transição de onda.
- **Fix:** Manter uma `_shuffleBuffer` pré-alocada e copiar no lugar.

---

### 🟢 [BAIXA] WaveManager.cs — `new List<string>` em `BuildWaveQueue()`

- **Arquivo:** `WaveManager.cs`
- **Linha:** 179
- **Descrição:** Cada vez que uma wave inicia, `BuildWaveQueue()` cria um `new List<string>(32)`. Chamado apenas 1x por onda, não por frame.
- **Severidade:** 🟢 Baixa
- **Fix:** Reusar uma `_waveQueueBuffer` com `.Clear()` em vez de `new List<>`.

---

## 🟠 CATEGORIA 2 — FindObjectOfType em Runtime

### 🔴 [ALTA] BossGorgonaAI.cs — `FindFirstObjectByType<WaveManager>()` na morte

- **Arquivo:** `Enemies/BossGorgonaAI.cs`
- **Linha:** 168
- **Descrição:** Quando o boss morre, `Die()` chama `Object.FindFirstObjectByType<WaveManager>()`. A morte é um momento dramático com slow-motion ativo (`Time.timeScale = 0.2f`), e esse Find acontece exatamente quando mais frames importam visualmente.
- **Código problemático:**
  ```csharp
  // Linha 168 — dentro de Die()
  WaveManager waveMgr = Object.FindFirstObjectByType<WaveManager>();
  ```
- **Severidade:** 🔴 Alta
- **Impacto:** `FindFirstObjectByType` é O(n) em todos os objetos de cena. Num momento de transição de fase crítica.
- **Fix:** Usar `WaveManager.Instance` (já existe singleton). Linha deveria ser `WaveManager waveMgr = WaveManager.Instance;`

---

### 🔴 [ALTA] BossSingularityColossus.cs — `FindAnyObjectByType<Canvas>()` dentro de `EnsureBossUI()`

- **Arquivo:** `BossSingularityColossus.cs`
- **Linha:** 139
- **Descrição:** `EnsureBossUI()` é chamado por `Start()`, mas também pode ser chamado pelo boss `InitializeBoss()` que pode acontecer em gameplay. O `FindAnyObjectByType<Canvas>()` é extremamente custoso.
- **Código problemático:**
  ```csharp
  // Linha 139 — EnsureBossUI()
  var canvas = FindAnyObjectByType<Canvas>(); // MUITO custoso!
  ```
- **Severidade:** 🔴 Alta
- **Impacto:** `FindAnyObjectByType<Canvas>` precisa percorrer todos os GameObjects procurando Canvas. Pode haver dezenas de Canvas aninhados.
- **Fix:** `BossHealthBarUI` tem singleton. Cachear a referência do Canvas no Awake ou injetar via Inspector.

---

### 🔴 [ALTA] MatchEndUI.cs — `FindFirstObjectByType<WaveManager>()` e `FindFirstObjectByType<MainMenuNavigationController>()` em callbacks de botão

- **Arquivo:** `MatchEndUI.cs`
- **Linhas:** 87, 172
- **Descrição:** Dentro de `ShowGameOverReportRoutine()` e `OnHangarClicked()`, dois Finds adicionais são realizados. Embora sejam one-shot e não no Update, o padrão deveria usar os Singletons disponíveis.
- **Código problemático:**
  ```csharp
  // Linha 87
  var waveMgr = Object.FindFirstObjectByType<WaveManager>();
  // Linha 172 
  var nav = Object.FindFirstObjectByType<MainMenuNavigationController>();
  ```
- **Severidade:** 🟡 Média (one-shot)
- **Fix:** `WaveManager.Instance` já existe. Cachear `MainMenuNavigationController` em `Awake()`.

---

### 🔴 [ALTA] SaveManager.cs — `FindFirstObjectByType<WaveManager>()` dentro de handler de evento

- **Arquivo:** `SaveManager.cs`
- **Linha:** 124
- **Descrição:** `HandleFragmentsChanged()` é um listener do evento `WaveManager.OnDataFragmentsChanged` que dispara **toda vez que um fragmento é coletado durante gameplay**. Dentro desse handler há um `FindFirstObjectByType<WaveManager>()`!
- **Código problemático:**
  ```csharp
  // Linha 124 — handler chamado a cada fragmento coletado!
  private void HandleFragmentsChanged(int total)
  {
      int session = FindFirstObjectByType<WaveManager>()?.DataFragments ?? 0; // 🚨 CRÍTICO!
      PlayerPrefs.SetInt(KEY_TOTAL_FRAGMENTS, lifetime + session);
      // Nota: não chama PlayerPrefs.Save() aqui (correto), mas o Find já é dano
  }
  ```
- **Severidade:** 🔴 Alta — disparado durante gameplay ativo
- **Impacto:** Fragmentos são coletados frequentemente (morte de cada inimigo gera 1+). Cada coleta faz um Find global.
- **Fix:** `WaveManager.Instance` já é singleton. Substituir imediatamente.

---

### 🟡 [MÉDIA] CatSystem.cs — `FindObjectsByType<PedestalAnchor>()` dentro de `OnTossCompleted()`

- **Arquivo:** `CatSystem.cs`
- **Linha:** 445
- **Descrição:** Toda vez que o jogador arremessa o gato e ele aterrissa, `FindObjectsByType<PedestalAnchor>()` percorre a cena inteira.
- **Código problemático:**
  ```csharp
  // Linha 445
  var pedestals = FindObjectsByType<PedestalAnchor>(FindObjectsSortMode.None);
  ```
- **Severidade:** 🟡 Média (frequência moderada — a cada arremesso)
- **Fix:** Cachear a lista de `PedestalAnchor` em `Start()` ou manter uma lista estática em `PedestalAnchor`.

---

### 🟡 [MÉDIA] UIManager.cs — `FindFirstObjectByType<Canvas>()` e `FindFirstObjectByType<CatSystem>()` em `Awake()`

- **Arquivo:** `UIManager.cs`
- **Linhas:** 73-76, 93
- **Descrição:** Finds em `Awake()` são aceitáveis (one-shot), mas `FindFirstObjectByType<CatSystem>()` como fallback e `FindFirstObjectByType<Canvas>()` em `EnsureDamageNumberSetup()` também chamado do Awake representam 3+ Finds no startup.
- **Severidade:** 🟡 Média (startup apenas, mas impacta tempo de carregamento)
- **Fix:** Usar `CatSystem.Instance`, injeting via Inspector.

---

## 🎨 CATEGORIA 3 — UI Canvas Issues

### 🔴 [ALTA] UIManager.cs — String allocation em labels de HUD muito frequentes

- **Arquivo:** `UIManager.cs`
- **Linhas:** 545, 552, 565-567, 573, 582
- **Descrição:** As funções de update de HUD usam interpolação de string `$"..."` sem `StringBuilder`. Essas funções são event-driven, mas alguns eventos são disparados com alta frequência:
  - `UpdateEnemies()` — dispara a cada morte de inimigo
  - `UpdateFragments()` — dispara a cada fragmento coletado  
  - `UpdateAmmo()` — dispara a cada tiro disparado
  - `UpdateCountdown()` — dispara 1x por segundo
- **Código problemático:**
  ```csharp
  // Linha 552 — a cada morte de inimigo
  enemiesLabel.text = $"ENEMIES: {count}";
  
  // Linha 573 — a cada tiro (alta frequência!)
  ammoLabel.text = $"{current} / {max}";
  
  // Linha 545 — a cada wave
  waveLabel.text = (wave % 5 == 0 && wave > 0) ? $"WAVE {wave} [ALERTA: CHEFE]" : $"WAVE {wave}";
  ```
- **Severidade:** 🔴 Alta — `UpdateAmmo` é o mais crítico (dispara a cada tiro)
- **Impacto:** Com fogo automático, `UpdateAmmo` pode ser chamado 10+ vezes/segundo, cada vez alocando uma string nova.
- **Fix:** Usar `StringBuilder` compartilhado (já existe padrão em `MatchEndUI.cs` e `CatHUDWidget.cs`). Para ammo especificamente, cache o valor anterior e só atualiza quando muda.

---

### 🟡 [MÉDIA] OffScreenThreatIndicator.cs — `SetActive` em slots no LateUpdate (Canvas Rebatch)

- **Arquivo:** `OffScreenThreatIndicator.cs`
- **Linhas:** 241, 284
- **Descrição:** Dentro do `LateUpdate()`, slots de indicadores são ativados/desativados com `RootGO.SetActive(true/false)` toda vez que um inimigo entra ou sai do campo visual. `SetActive` em elementos de Canvas força um **rebatch completo do Canvas** naquele frame.
- **Código problemático:**
  ```csharp
  // Linha 241 — dentro de LateUpdate() a cada frame!
  slot.RootGO.SetActive(true);
  
  // Linha 284
  _slots[j].RootGO.SetActive(false);
  ```
- **Severidade:** 🟡 Média
- **Impacto:** Com combates de muitos inimigos, inimigos entram e saem da tela constantemente, gerando rebatches frequentes.
- **Fix:** Usar `CanvasGroup.alpha = 0/1` em vez de `SetActive`. O `CanvasGroup` já existe no slot (`CanvasGrp`). Adicionar flag `_isVisible` separado do `IsActive`.

---

### 🟡 [MÉDIA] UIManager.cs — `furyActiveOverlay.SetActive()` e `countdownLabel.gameObject.SetActive()` acionados por evento

- **Arquivo:** `UIManager.cs`
- **Linhas:** 537-538, 547
- **Descrição:** Elementos de UI têm `SetActive` chamado por eventos, mas estão provavelmente no mesmo Canvas que elementos estáticos, causando invalidação desnecessária da geometria do Canvas.
- **Severidade:** 🟡 Média
- **Fix:** Mover elementos de HUD dinâmicos (fury overlay, countdown) para um Canvas separado ou usar `CanvasGroup.alpha`.

---

### 🟡 [MÉDIA] CatOffScreenIndicator.cs — `SetVisible(false/true)` com `alpha = 0/1` a cada frame, mesmo sem mudança

- **Arquivo:** `UI/CatOffScreenIndicator.cs`
- **Linhas:** 22-32, 78-80
- **Descrição:** O `Update()` chama `SetVisible(false)` e `SetVisible(true)` todo frame, mesmo quando o estado não mudou. `SetVisible` escreve no `CanvasGroup.alpha`, que já é uma propriedade com overhead.
- **Código problemático:**
  ```csharp
  // Linhas 22-32 — Update() chama SetVisible a cada frame sem cache de estado
  if (CatSystem.Instance == null || mainCam == null)
  {
      SetVisible(false); // escrevendo alpha todo frame!
      return;
  }
  if (CatSystem.Instance.State == CatSystem.CatState.Held)
  {
      SetVisible(false); // escrevendo alpha todo frame!
      return;
  }
  ```
- **Severidade:** 🟡 Média
- **Fix:** Cache `_lastVisible` bool e só chama `SetVisible` quando o estado muda.

---

### 🟢 [BAIXA] EnemyHealthBarBillboard.cs — Canvas WorldSpace por inimigo

- **Arquivo:** `EnemyHealthBarBillboard.cs`
- **Linha:** 238-282 (BuildBarHierarchy)
- **Descrição:** Cada inimigo instancia um Canvas WorldSpace próprio. Com 30 inimigos em tela, são 30 Canvas WorldSpace independentes, cada um com seu próprio draw call e shader batch.
- **Severidade:** 🟢 Baixa (WorldSpace Canvas tem menos impacto que ScreenSpace)
- **Fix:** Considerar um Canvas WorldSpace compartilhado gerenciado pelo `UIManager`, ou usar `MeshRenderer` direto com material para a barra.

---

## 🗺️ CATEGORIA 4 — NavMesh e IA

### 🔴 [ALTA] BossSingularityColossus.cs — `SetDestination` todo frame sem throttle

- **Arquivo:** `BossSingularityColossus.cs`
- **Linhas:** 201, 232
- **Descrição:** O boss chama `_agent.SetDestination(targetPos)` dentro do `Update()` sem nenhum throttle ou verificação de distância. Toda frame, o NavMesh recalcula o caminho mesmo que o alvo tenha se movido menos de 0.01m.
- **Código problemático:**
  ```csharp
  // Linha 198-202 — HandlePhase1() chamado todo Update()
  if (!_agent.isStopped)
  {
      if (chargeSpeed > 0.1f) _agent.speed = chargeSpeed;
      _agent.SetDestination(targetPos); // TODO FRAME! sem throttle
  }
  
  // Linha 230-233 — HandlePhase2() — mesmo problema
  if (!_agent.isStopped)
  {
      _agent.SetDestination(targetPos); // TODO FRAME! sem throttle
  }
  ```
- **Severidade:** 🔴 Alta
- **Impacto:** O `EnemyAI.cs` genérico tem `destinationUpdateInterval = 0.2f` como throttle — o Boss não tem esse padrão aplicado. NavMesh recalculation é operação síncrona pesada.
- **Fix:** Implementar o mesmo padrão de throttle do `EnemyAI`:
  ```csharp
  private float _nextBossDestTime;
  // Na Update:
  if (Time.time >= _nextBossDestTime) {
      _agent.SetDestination(targetPos);
      _nextBossDestTime = Time.time + 0.2f;
  }
  ```

---

### 🟡 [MÉDIA] BossGorgonaAI.cs — `SetDestination` todo frame no estado Pursuing

- **Arquivo:** `Enemies/BossGorgonaAI.cs`
- **Linhas:** 61-64
- **Descrição:** Mesmo problema — `Update()` chama `agent.SetDestination(target.position)` todo frame quando `CurrentState == BossState.Pursuing`.
- **Código problemático:**
  ```csharp
  // Linhas 61-64 — dentro de Update(), estado Pursuing
  if (target != null && agent != null && agent.isOnNavMesh)
  {
      agent.SetDestination(target.position); // todo frame, sem throttle
  }
  ```
- **Severidade:** 🟡 Média
- **Fix:** Adicionar `_nextDestTime` com intervalo de 0.15–0.2s.

---

### 🟡 [MÉDIA] BossSingularityColossus.cs — `ApplySingularityVortexForces()` modifica `Transform.position` diretamente

- **Arquivo:** `BossSingularityColossus.cs`
- **Linhas:** 402, 415
- **Descrição:** Durante o vórtex, o boss move diretamente `_playerTransform.position` e `catTrans.position` todo frame sem usar `CharacterController.Move()` ou `NavMeshAgent`. Isso pode quebrar a física e causar comportamento erático.
- **Severidade:** 🟡 Média (comportamento + performance)
- **Fix:** Usar `PlayerController.PerformDash()` ou `CharacterController.Move()` para aplicar forças ao player.

---

### 🟢 [BAIXA] EnemyAI.cs — `GetInstanceID()` usado no Update para cálculo de flankOffset

- **Arquivo:** `EnemyAI.cs`
- **Linha:** 472
- **Descrição:** `(float)GetInstanceID()` é usado no cálculo de flank offset para variar a frequência de Mathf.Sin por inimigo. `GetInstanceID()` é rápido mas desnecessário no Update — pode ser cacheado.
- **Fix:** `private float _instanceIdHash; // em Awake: _instanceIdHash = (float)GetInstanceID();`

---

## 🏭 CATEGORIA 5 — Object Pooling (Instantiate/Destroy em Gameplay)

### 🔴 [ALTA] BossSingularityColossus.cs — `Instantiate` de PlasmaOrbs durante Barrage (hot path)

- **Arquivo:** `BossSingularityColossus.cs`
- **Linhas:** 284, 347, 374
- **Descrição:** Durante o combate de boss, três tipos de `Instantiate` sem pool:
  1. **Linha 284:** `Instantiate(shockwavePrefab)` a cada Ground Slam (cooldown 5s)
  2. **Linha 347:** `Instantiate(plasmaOrbPrefab)` **3x a cada 4 segundos** no Phase 1, **3x a cada 3s** no Phase 2
  3. **Linha 374:** `new GameObject("SingularityVortexAura")` a cada ativação do vórtex
- **Código problemático:**
  ```csharp
  // Linha 347 — CoFirePlasmaBarrage(), chamado toda barrage
  orb = Instantiate(plasmaOrbPrefab, spawnOrigin, Quaternion.identity);
  
  // Linha 284 — CoExecuteSuperGroundSlam()
  Instantiate(shockwavePrefab, ...);
  
  // Linha 374 — CoChannelSingularityVortex() — new GameObject!
  GameObject vortexVFX = new GameObject("SingularityVortexAura", typeof(EMPShockwaveEffect));
  ```
- **Severidade:** 🔴 Alta — PlasmaOrbs especialmente (frequência alta durante boss fight)
- **Impacto:** Cada `Instantiate` causa: alocação de memória, deserialização de prefab, inicialização de componentes, registro no physics engine. Com o boss disparando 3 orbs a cada 4s, são ~0.75 Instantiate/segundo constantes no boss fight.
- **Fix:** Criar pool de `PlasmaOrbProjectile` e `EMPShockwaveEffect` no `CatKeeperPoolManager`. O shockwave VFX pode ser um objeto reutilizado com reset.

---

### 🔴 [ALTA] EnemyHealth.cs — `Instantiate` de ParticleSystem a cada morte de inimigo

- **Arquivo:** `EnemyHealth.cs`
- **Linha:** 183-187
- **Descrição:** A cada morte de inimigo, um `dissolveVFXPrefab` é instanciado **e destruído com `Destroy()`**. Com 30 inimigos por onda, são 30 Instantiate + 30 Destroy por onda.
- **Código problemático:**
  ```csharp
  // Linhas 183-187 — Die(), chamado a cada morte
  ParticleSystem vfx = Instantiate(dissolveVFXPrefab,
                                   transform.position,
                                   Quaternion.identity);
  vfx.Play();
  Destroy(vfx.gameObject, vfx.main.duration + vfx.main.startLifetime.constantMax);
  ```
- **Severidade:** 🔴 Alta — ocorre em massa durante gameplay
- **Impacto:** 30+ Instantiate/Destroy por onda causa fragmentation de heap e GC spikes.
- **Fix:** Pool de ParticleSystem gerenciado pelo `CatKeeperPoolManager` com auto-return após `duration`.

---

### 🔴 [ALTA] Abilities — `Instantiate` de VFX em Abilities sem pool

- **Arquivos:** `Abilities/Ability_TemporalStasisSO.cs` (L41), `Abilities/Ability_EMPPulseSO.cs` (L102), `Abilities/Ability_HealingAuraSO.cs` (L62)
- **Descrição:** Habilidades especiais instanciam VFX sem pool. Embora sejam low-frequency, representam alocações desnecessárias.
- **Severidade:** 🟡 Média (baixa frequência)
- **Fix:** Pooling ou VFX persistente com reset.

---

### 🔴 [ALTA] WaveManager.cs — `Instantiate` de boss e fragmentos como fallback

- **Arquivo:** `WaveManager.cs`
- **Linhas:** 325, 524
- **Descrição:** O `SpawnBossColossus()` e `SpawnFragmentDrop()` têm fallbacks que usam `Instantiate` quando o pool não tem o objeto.
  ```csharp
  // Linha 325 — fallback sem pool
  bossObj = Instantiate(bossPrefab, spawnPos, Quaternion.identity);
  
  // Linha 524 — fragmentos sem pool
  obj = Instantiate(dataFragmentPrefab, position, Quaternion.identity);
  ```
- **Severidade:** 🟡 Média (são fallbacks, mas com pool mal configurado viram o caminho principal)
- **Impacto:** Se o pool de `DataFragment` não estiver configurado corretamente, cada morte de inimigo (que gera 1-3 fragmentos) usará `Instantiate`.
- **Fix:** Garantir que os pools estejam sempre configurados; remover o fallback de `Instantiate` ou logar erro explícito.

---

### 🟡 [MÉDIA] BossGorgonaAI.cs — `Destroy(gameObject, 0.5f)` em vez de retornar ao pool

- **Arquivo:** `Enemies/BossGorgonaAI.cs`
- **Linha:** 174
- **Descrição:** O boss destrói o objeto na morte em vez de retorná-lo ao pool, impedindo reuso.
- **Código problemático:**
  ```csharp
  // Linha 174
  Destroy(gameObject, 0.5f);
  ```
- **Severidade:** 🟡 Média
- **Fix:** Integrar com `IPoolable` e retornar ao pool via `EnemyHealth.ForceDie()` → `PooledObject.ReturnToPool()`.

---

## 💾 CATEGORIA 6 — SaveManager — PlayerPrefs.Save() Frequente

### 🔴 [ALTA] SaveManager.cs — `PlayerPrefs.Save()` em 9 locais diferentes, incluindo callbacks frequentes

- **Arquivo:** `SaveManager.cs`
- **Linhas:** 115, 168, 176, 187, 198, 211, 218, 233, 277, 296
- **Descrição:** `PlayerPrefs.Save()` é chamado em **10 locais diferentes** do SaveManager. O pior caso é:
  - **Linha 115:** `HandleWaveStarted()` — chamado a cada início de nova wave
  - **Linha 187:** `AddResonanceData()` — chamado no fim de cada partida
  - **Linha 198:** `TrySpendResonanceData()` — chamado a cada compra no meta-shop
  - **Linha 211:** `UnlockCat()` — chamado ao desbloquear um gato
  - **Linha 218:** `SetSelectedCat()` — chamado ao selecionar
  - **Linha 233:** `SetUpgradeLevel()` — chamado a cada compra de upgrade
  
  `PlayerPrefs.Save()` faz I/O síncrono em disco. Em mobile, isso pode causar hitches de **10-50ms** dependendo do dispositivo.
- **Código mais crítico:**
  ```csharp
  // Linha 109-116 — HandleWaveStarted() dispara a cada onda
  private void HandleWaveStarted(int wave)
  {
      if (wave <= HighestWave) return;
      HighestWave = wave;
      PlayerPrefs.SetInt(KEY_HIGHEST_WAVE, HighestWave);
      PlayerPrefs.Save(); // 🚨 I/O SÍNCRONO A CADA NOVA WAVE
  }
  ```
- **Severidade:** 🔴 Alta (especialmente `HandleWaveStarted` — pode causar hitch perceptível a cada transição de onda)
- **Impacto:** Hitches de I/O no início de cada onda exatamente quando há spawns acontecendo.
- **Fix Correto:**
  1. Remover `PlayerPrefs.Save()` de todos os setters individuais.
  2. Marcar um flag `_isDirty = true`.
  3. Salvar apenas em `OnApplicationPause(true)` e `OnApplicationQuit()` (já implementados!).
  4. Opcionalmente, salvar em `SubmitMatchResults()` (fim de partida).
  
  ```csharp
  // Pattern recomendado:
  private bool _isDirty;
  
  private void HandleWaveStarted(int wave)
  {
      if (wave <= HighestWave) return;
      HighestWave = wave;
      PlayerPrefs.SetInt(KEY_HIGHEST_WAVE, HighestWave);
      _isDirty = true; // sem .Save() aqui!
  }
  
  private void OnApplicationPause(bool paused) { if (paused && _isDirty) { PlayerPrefs.Save(); _isDirty = false; } }
  ```

---

### 🟡 [MÉDIA] SaveManager.cs — `string.Join(",", _unlockedCats)` em `UnlockCat()`

- **Arquivo:** `SaveManager.cs`
- **Linha:** 209
- **Descrição:** `string.Join(",", _unlockedCats)` cria uma nova string ao desbloquear gatos. Baixa frequência mas padrão desnecessário.
- **Severidade:** 🟢 Baixa

---

### 🟡 [MÉDIA] RecordManager.cs — `PlayerPrefs.Save()` em `SubmitMatchStats()`

- **Arquivo:** `RecordManager.cs`
- **Linha:** 234
- **Descrição:** `PlayerPrefs.Save()` é chamado também no `RecordManager`, duplicando o I/O no fim de partida (SaveManager + RecordManager ambos chamam Save).
- **Severidade:** 🟡 Média
- **Fix:** Centralizar todo I/O no `SaveManager.ForceSave()`.

---

## 📊 Ranking de Prioridade de Correção

| # | Arquivo | Problema | Severidade | Esforço |
|---|---------|----------|------------|--------|
| 1 | `SaveManager.cs` L115 | `PlayerPrefs.Save()` em every-wave handler | 🔴 Alta | Baixo |
| 2 | `BossGorgonaAI.cs` L168 | `FindFirstObjectByType<WaveManager>` na morte | 🔴 Alta | Mínimo |
| 3 | `EnemyHealth.cs` L183 | `Instantiate` + `Destroy` de VFX a cada morte | 🔴 Alta | Médio |
| 4 | `BossSingularityColossus.cs` L201,232 | `SetDestination` todo frame sem throttle | 🔴 Alta | Mínimo |
| 5 | `BossSingularityColossus.cs` L347 | `Instantiate` PlasmaOrbs no hot path do boss | 🔴 Alta | Médio |
| 6 | `SaveManager.cs` L124 | `FindFirstObjectByType<WaveManager>` em handler de evento | 🔴 Alta | Mínimo |
| 7 | `UIManager.cs` L522-525 | String `+=` em loop em `UpdateStability` | 🔴 Alta | Baixo |
| 8 | `UIManager.cs` L573 | `$"{cur} / {max}"` a cada tiro disparado | 🔴 Alta | Baixo |
| 9 | `BossSingularityColossus.cs` L139 | `FindAnyObjectByType<Canvas>` no boss spawn | 🔴 Alta | Baixo |
| 10 | `CatSystem.cs` L155 | `FindAnyObjectByType<PlayerController>` no Update | 🔴 Alta | Baixo |
| 11 | `BossGorgonaAI.cs` L63 | `SetDestination` todo frame no Pursuing | 🟡 Média | Mínimo |
| 12 | `OffScreenThreatIndicator.cs` L273 | String alloc no LateUpdate por inimigo | 🟡 Média | Baixo |
| 13 | `OffScreenThreatIndicator.cs` L241,284 | `SetActive` em Canvas no LateUpdate | 🟡 Média | Baixo |
| 14 | `QuantumSurgeController.cs` L156 | `new List<>` em DrawCards | 🟡 Média | Baixo |
| 15 | `EnemyAI.cs` L232,367 | `FindWithTag` no OnEnable e Update | 🟡 Média | Baixo |

---

## ✅ O que está CORRETO (padrões bem implementados)

| Arquivo | Padrão Correto |
|---------|---------------|
| `PlayerCombat.cs` L91 | `static readonly Collider[] _overlapBuffer` — Zero-GC ✅ |
| `EnemyAI.cs` L134 | `static readonly Collider[] _explosionHitBuffer` — Zero-GC ✅ |
| `BossSingularityColossus.cs` L72 | `static readonly Collider[] _vortexBuffer` — Zero-GC ✅ |
| `EnemyAI.cs` L93 | `destinationUpdateInterval = 0.2f` com throttle no SetDestination ✅ |
| `CatHUDWidget.cs` L26 | `StringBuilder sb` para UpdateShieldText — Zero-GC ✅ |
| `MatchEndUI.cs` L31 | `StringBuilder sb` para todos os textos ✅ |
| `InRunWalletHUD.cs` L13 | `StringBuilder sb` — Zero-GC ✅ |
| `EnemyAI.cs` L41 | `static List<EnemyAI> ActiveEnemies` — sem Find na cena ✅ |
| `PickupBase.cs` L17 | `static List<PickupBase> ActivePickups` — sem Find ✅ |
| `WaveManager.cs` | Usa `CatKeeperPoolManager` / `ObjectPooler` para spawns ✅ |
| `CatKeeperPoolManager.cs` | Pool nativo UnityEngine.Pool implementado ✅ |
| `UIManager.cs` | Completamente event-driven, sem Update polling ✅ |
| `SaveManager.cs` | `OnApplicationPause` + `OnApplicationQuit` para ForceSave ✅ |

---

## 🛠️ Plano de Ação Rápido (Quick Wins)

### Fix 1 — Eliminar PlayerPrefs.Save() frequente (5 minutos)
```csharp
// SaveManager.cs — adicionar flag dirty
private bool _isDirty;

// Em HandleWaveStarted, substituir:
// PlayerPrefs.Save();  // REMOVER
_isDirty = true;  // ADICIONAR

// Em OnApplicationPause:
private void OnApplicationPause(bool paused) { if (paused) { if (_isDirty) PlayerPrefs.Save(); _isDirty = false; } }
```

### Fix 2 — SaveManager L124 — Substituir FindFirstObjectByType por Singleton (30 segundos)
```csharp
// DE:
int session = FindFirstObjectByType<WaveManager>()?.DataFragments ?? 0;
// PARA:
int session = WaveManager.Instance?.DataFragments ?? 0;
```

### Fix 3 — BossGorgonaAI.cs L168 — Usar Singleton (30 segundos)
```csharp
// DE:
WaveManager waveMgr = Object.FindFirstObjectByType<WaveManager>();
// PARA:
WaveManager waveMgr = WaveManager.Instance;
```

### Fix 4 — Boss SetDestination Throttle (2 minutos)
```csharp
// BossSingularityColossus.cs — adicionar:
private float _nextDestTime;
// Em HandlePhase1:
if (Time.time >= _nextDestTime) {
    _agent.SetDestination(targetPos);
    _nextDestTime = Time.time + 0.18f;
}
```

### Fix 5 — UIManager UpdateAmmo com cache (3 minutos)
```csharp
private int _lastAmmo = -1, _lastMaxAmmo = -1;

private void UpdateAmmo(int current, int max)
{
    if (current == _lastAmmo && max == _lastMaxAmmo) return;
    _lastAmmo = current; _lastMaxAmmo = max;
    
    _sb.Clear();
    _sb.Append(current).Append(" / ").Append(max);
    if (ammoLabel != null) ammoLabel.text = _sb.ToString();
}
```

### Fix 6 — UIManager UpdateStability StringBuilder (5 minutos)
```csharp
// Substituir a string += em loop:
private static readonly StringBuilder _sb = new StringBuilder(64);

private void UpdateStability(float current, float max)
{
    float fraction = max > 0.001f ? current / max : 0f;
    if (stabilitySlider != null) stabilitySlider.value = fraction;
    if (stabilityLabel != null)
    {
        _sb.Clear();
        _sb.Append(Mathf.CeilToInt(current));
        _sb.Append(" / ");
        _sb.Append(Mathf.CeilToInt(max));
        _sb.Append("  [");
        for (int i = 0; i < _cachedMaxLinks; i++)
            _sb.Append(i < _cachedLinks ? '◆' : '◇');
        _sb.Append(']');
        stabilityLabel.text = _sb.ToString();
    }
}
```

---

*Relatório gerado por auditoria automática em 2026-10-02.*