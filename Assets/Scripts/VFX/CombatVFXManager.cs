// ═══════════════════════════════════════════════════════════════════════════
// CombatVFXManager.cs — Zero-GC Cyberpunk URP Combat & Particle Effects Engine
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

namespace CatKeeper.VFX
{
    /// <summary>
    /// Centralized high-performance visual effects manager for cyberpunk combat.
    /// Manages muzzle flashes, weapon tracers, wall spark deflections, arc beams,
    /// and expanding EMP shockwave rings with zero heap allocation during runtime.
    /// </summary>
    [DisallowMultipleComponent]
    public class CombatVFXManager : MonoBehaviour
    {
        public static CombatVFXManager Instance { get; private set; }

        private IObjectResolver _resolver;

        [Inject]
        public void Construct(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        // ── Cyberpunk Palette ─────────────────────────────────────────────────
        private static readonly Color CyanNeon    = new Color(0.12f, 0.95f, 1.0f, 1.0f);
        private static readonly Color VioletPlasma = new Color(0.72f, 0.15f, 1.0f, 1.0f);
        private static readonly Color PurpleEMP    = new Color(0.65f, 0.05f, 0.95f, 1.0f);
        private static readonly Color GoldSparks   = new Color(1.0f, 0.85f, 0.35f, 1.0f);

        // ── Shared URP Materials (Cached once, Zero-GC) ───────────────────────
        private Material _cyanUnlitMat;
        private Material _plasmaUnlitMat;
        private Material _purpleEMPMat;
        private Material _sparkUnlitMat;

        // ── Tracers & Line Beam Pools ─────────────────────────────────────────
        private const int TRACER_POOL_SIZE = 24;
        private const int ARC_POOL_SIZE    = 16;
        private const int SPARK_POOL_SIZE  = 16;

        private class ActiveTracer
        {
            public LineRenderer Line;
            public float Lifetime;
            public float MaxLifetime;
            public Vector3 StartPos;
            public Vector3 EndPos;
            public Color StartColor;
            public bool IsActive;
        }

        private class ActiveArcBeam
        {
            public LineRenderer Line;
            public float Lifetime;
            public float MaxLifetime;
            public Vector3 StartPos;
            public Vector3 TargetPos;
            public Color BeamColor;
            public int Segments;
            public bool IsActive;
        }

        private class ActiveEMPShockwave
        {
            public LineRenderer Ring;
            public ParticleSystem Sparks;
            public Light PulseLight;
            public float Elapsed;
            public float Duration;
            public float MaxRadius;
            public Vector3 Center;
            public bool IsActive;
        }

        private readonly List<ActiveTracer> _tracerPool = new List<ActiveTracer>(TRACER_POOL_SIZE);
        private readonly List<ActiveArcBeam> _arcPool = new List<ActiveArcBeam>(ARC_POOL_SIZE);
        private readonly List<ParticleSystem> _sparkPool = new List<ParticleSystem>(SPARK_POOL_SIZE);
        private readonly List<ActiveEMPShockwave> _empPool = new List<ActiveEMPShockwave>(4);

        // ── Overlap Buffers ───────────────────────────────────────────────────
        private static readonly Collider[] _empOverlapBuffer = new Collider[48];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (Instance == null && FindFirstObjectByType<CombatVFXManager>() == null)
            {
                GameObject go = new GameObject("CombatVFXManager", typeof(CombatVFXManager));
                if (Application.isPlaying) DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);

            InitializeMaterials();
            BuildTracerPool();
            BuildArcPool();
            BuildSparkPool();
            BuildEMPShockwavePool();
        }

        private void InitializeMaterials()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");

            _cyanUnlitMat = CreateEmissiveMaterial(unlitShader, CyanNeon, 3.5f);
            _plasmaUnlitMat = CreateEmissiveMaterial(unlitShader, VioletPlasma, 4.0f);
            _purpleEMPMat = CreateEmissiveMaterial(unlitShader, PurpleEMP, 4.5f);
            _sparkUnlitMat = CreateEmissiveMaterial(unlitShader, GoldSparks, 3.0f);
        }

        private Material CreateEmissiveMaterial(Shader shader, Color baseColor, float emissionMultiplier)
        {
            var mat = new Material(shader)
            {
                color = baseColor
            };
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", baseColor * emissionMultiplier);
            return mat;
        }

        // ── Pool Initialization ───────────────────────────────────────────────
        private void BuildTracerPool()
        {
            GameObject root = new GameObject("_TracerPool");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < TRACER_POOL_SIZE; i++)
            {
                GameObject go = new GameObject($"Tracer_{i}");
                go.transform.SetParent(root.transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.useWorldSpace = true;
                lr.material = _cyanUnlitMat;
                lr.startWidth = 0.08f;
                lr.endWidth = 0.04f;
                lr.alignment = LineAlignment.View;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;

                _tracerPool.Add(new ActiveTracer
                {
                    Line = lr,
                    IsActive = false
                });
            }
        }

        private void BuildArcPool()
        {
            GameObject root = new GameObject("_ArcPool");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < ARC_POOL_SIZE; i++)
            {
                GameObject go = new GameObject($"ArcBeam_{i}");
                go.transform.SetParent(root.transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 8;
                lr.useWorldSpace = true;
                lr.material = _plasmaUnlitMat;
                lr.startWidth = 0.12f;
                lr.endWidth = 0.07f;
                lr.alignment = LineAlignment.View;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;

                _arcPool.Add(new ActiveArcBeam
                {
                    Line = lr,
                    Segments = 8,
                    IsActive = false
                });
            }
        }

        private void BuildSparkPool()
        {
            GameObject root = new GameObject("_SparkPool");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < SPARK_POOL_SIZE; i++)
            {
                GameObject go = new GameObject($"SparkSystem_{i}");
                go.transform.SetParent(root.transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                var psRenderer = go.GetComponent<ParticleSystemRenderer>();
                psRenderer.material = _sparkUnlitMat;

                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.35f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(6.0f, 14.0f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
                main.startColor = GoldSparks;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.rateOverTime = 0;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 25f;
                shape.radius = 0.05f;

                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _sparkPool.Add(ps);
            }
        }

        private void BuildEMPShockwavePool()
        {
            GameObject root = new GameObject("_EMPShockwavePool");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < 4; i++)
            {
                GameObject shockwaveGO = new GameObject($"EMPShockwave_{i}");
                shockwaveGO.transform.SetParent(root.transform, false);

                // Ring LineRenderer on XZ plane
                var lr = shockwaveGO.AddComponent<LineRenderer>();
                lr.positionCount = 48 + 1;
                lr.loop = true;
                lr.useWorldSpace = true;
                lr.alignment = LineAlignment.TransformZ;
                lr.material = _purpleEMPMat;
                lr.startWidth = 0.35f;
                lr.endWidth = 0.35f;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;

                // Particle sparks
                GameObject sparksObj = new GameObject("Sparks");
                sparksObj.transform.SetParent(shockwaveGO.transform, false);
                var ps = sparksObj.AddComponent<ParticleSystem>();
                var psRen = sparksObj.GetComponent<ParticleSystemRenderer>();
                psRen.material = _purpleEMPMat;

                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.45f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                main.startColor = PurpleEMP;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.rateOverTime = 0;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 32) });

                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                // Light Pulse
                GameObject lightObj = new GameObject("LightPulse");
                lightObj.transform.SetParent(shockwaveGO.transform, false);
                var pl = lightObj.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = PurpleEMP;
                pl.range = 8f;
                pl.intensity = 0f;
                pl.enabled = false;

                _empPool.Add(new ActiveEMPShockwave
                {
                    Ring = lr,
                    Sparks = ps,
                    PulseLight = pl,
                    IsActive = false
                });
            }
        }

        // ── Runtime Update (Zero-GC) ──────────────────────────────────────────
        private void Update()
        {
            float dt = Time.deltaTime;

            // 1. Update Tracers (Linear Dissipation)
            for (int i = 0; i < _tracerPool.Count; i++)
            {
                var tr = _tracerPool[i];
                if (!tr.IsActive) continue;

                tr.Lifetime += dt;
                float progress = tr.Lifetime / tr.MaxLifetime;

                if (progress >= 1.0f)
                {
                    tr.Line.enabled = false;
                    tr.IsActive = false;
                }
                else
                {
                    float alpha = 1.0f - progress;
                    Color c = tr.StartColor;
                    c.a = alpha;
                    tr.Line.startColor = c;
                    tr.Line.endColor = new Color(c.r, c.g, c.b, alpha * 0.4f);
                    tr.Line.startWidth = Mathf.Lerp(0.08f, 0.01f, progress);
                    tr.Line.endWidth = Mathf.Lerp(0.04f, 0.005f, progress);
                }
            }

            // 2. Update Arc Beams (Pulsing jitter line)
            for (int i = 0; i < _arcPool.Count; i++)
            {
                var arc = _arcPool[i];
                if (!arc.IsActive) continue;

                arc.Lifetime += dt;
                float progress = arc.Lifetime / arc.MaxLifetime;

                if (progress >= 1.0f)
                {
                    arc.Line.enabled = false;
                    arc.IsActive = false;
                }
                else
                {
                    UpdateArcGeometry(arc, progress);
                }
            }

            // 3. Update EMP Shockwaves
            for (int i = 0; i < _empPool.Count; i++)
            {
                var emp = _empPool[i];
                if (!emp.IsActive) continue;

                emp.Elapsed += dt;
                float progress = emp.Elapsed / emp.Duration;

                if (progress >= 1.0f)
                {
                    emp.Ring.enabled = false;
                    if (emp.PulseLight != null) emp.PulseLight.enabled = false;
                    emp.IsActive = false;
                }
                else
                {
                    UpdateEMPRingGeometry(emp, progress);
                }
            }
        }

        // ── Public API: Binary Rifle ──────────────────────────────────────────

        /// <summary>
        /// Fires a rapid cyan muzzle flash (0.05s) and neon cyan linear tracer trail.
        /// </summary>
        public void SpawnBinaryRifleShot(Vector3 origin, Vector3 hitPoint, Vector3 normal, bool hitTarget)
        {
            // 1. Tracer neon ciano com dissipação linear
            ActiveTracer tracer = GetAvailableTracer();
            if (tracer != null)
            {
                tracer.StartPos = origin;
                tracer.EndPos = hitPoint;
                tracer.StartColor = CyanNeon;
                tracer.Lifetime = 0f;
                tracer.MaxLifetime = 0.08f;
                tracer.IsActive = true;

                tracer.Line.SetPosition(0, origin);
                tracer.Line.SetPosition(1, hitPoint);
                tracer.Line.startColor = CyanNeon;
                tracer.Line.endColor = new Color(CyanNeon.r, CyanNeon.g, CyanNeon.b, 0.35f);
                tracer.Line.startWidth = 0.09f;
                tracer.Line.endWidth = 0.04f;
                tracer.Line.enabled = true;
            }

            // 2. Faíscas reflexivas na parede ou ponto de impacto
            if (!hitTarget)
            {
                Vector3 incoming = (hitPoint - origin).normalized;
                Vector3 reflectDir = Vector3.Reflect(incoming, normal);
                SpawnReflectiveSparks(hitPoint, reflectDir, GoldSparks);
            }
        }

        // ── Public API: Scatter Plasma Shotgun ────────────────────────────────

        /// <summary>
        /// Dispersão cônica de 5 esferas de plasma com faíscas reflexivas ao atingir superfícies.
        /// </summary>
        public void SpawnPlasmaPelletTracer(Vector3 origin, Vector3 hitPoint, Vector3 normal, bool hitWall)
        {
            ActiveTracer tracer = GetAvailableTracer();
            if (tracer != null)
            {
                tracer.StartPos = origin;
                tracer.EndPos = hitPoint;
                tracer.StartColor = VioletPlasma;
                tracer.Lifetime = 0f;
                tracer.MaxLifetime = 0.12f;
                tracer.IsActive = true;

                tracer.Line.SetPosition(0, origin);
                tracer.Line.SetPosition(1, hitPoint);
                tracer.Line.startColor = VioletPlasma;
                tracer.Line.endColor = new Color(VioletPlasma.r * 0.7f, VioletPlasma.g, 1f, 0.4f);
                tracer.Line.startWidth = 0.14f;
                tracer.Line.endWidth = 0.07f;
                tracer.Line.enabled = true;
            }

            if (hitWall)
            {
                Vector3 incoming = (hitPoint - origin).normalized;
                Vector3 reflectDir = Vector3.Reflect(incoming, normal);
                SpawnReflectiveSparks(hitPoint, reflectDir, VioletPlasma);
            }
        }

        // ── Public API: Quantum Arc Beam ──────────────────────────────────────

        /// <summary>
        /// Linha de arco elétrico pulsante que conecta o jogador ao alvo e ricocheteia nos alvos secundários.
        /// </summary>
        public void SpawnQuantumArcBeam(Vector3 start, Vector3 target, Color? beamColor = null)
        {
            ActiveArcBeam arc = GetAvailableArc();
            if (arc == null) return;

            arc.StartPos = start;
            arc.TargetPos = target;
            arc.BeamColor = beamColor ?? CyanNeon;
            arc.Lifetime = 0f;
            arc.MaxLifetime = 0.18f;
            arc.IsActive = true;
            arc.Line.enabled = true;

            UpdateArcGeometry(arc, 0f);
        }

        private void UpdateArcGeometry(ActiveArcBeam arc, float progress)
        {
            Vector3 diff = arc.TargetPos - arc.StartPos;
            float dist = diff.magnitude;
            if (dist < 0.001f) return;

            Vector3 dir = diff / dist;
            Vector3 perp = Vector3.Cross(dir, Vector3.up);
            if (perp.sqrMagnitude < 0.01f) perp = Vector3.right;
            perp.Normalize();

            float alpha = 1.0f - progress;
            Color c = arc.BeamColor;
            c.a = alpha;
            arc.Line.startColor = c;
            arc.Line.endColor = new Color(c.r, c.g, c.b, alpha * 0.5f);

            int count = arc.Segments;
            arc.Line.positionCount = count;
            arc.Line.SetPosition(0, arc.StartPos);
            arc.Line.SetPosition(count - 1, arc.TargetPos);

            float jitterAmplitude = Mathf.Lerp(0.35f, 0.05f, progress);
            for (int s = 1; s < count - 1; s++)
            {
                float t = (float)s / (count - 1);
                Vector3 baseline = Vector3.Lerp(arc.StartPos, arc.TargetPos, t);
                // Deterministic high-frequency sine noise (Zero-GC)
                float noise = Mathf.Sin((s * 73.1f) + (arc.Lifetime * 65.0f)) * jitterAmplitude;
                float verticalNoise = Mathf.Cos((s * 41.7f) + (arc.Lifetime * 50.0f)) * (jitterAmplitude * 0.5f);
                Vector3 offset = (perp * noise) + (Vector3.up * verticalNoise);
                arc.Line.SetPosition(s, baseline + offset);
            }
        }

        // ── Public API: EMP Shockwave ─────────────────────────────────────────

        /// <summary>
        /// Anel de choque expansivo no chão (raio de 6 metros) com distorção e partículas roxas
        /// desacelerando os Voidlings por 3 segundos.
        /// </summary>
        public void TriggerEMPShockwave(Vector3 center, float maxRadius = 6.0f)
        {
            ActiveEMPShockwave emp = GetAvailableEMP();
            if (emp == null) return;

            center.y = 0.08f; // Flat on floor
            emp.Center = center;
            emp.MaxRadius = maxRadius;
            emp.Duration = 0.42f;
            emp.Elapsed = 0f;
            emp.IsActive = true;

            emp.Ring.transform.position = center;
            emp.Ring.startWidth = 0.35f;
            emp.Ring.endWidth = 0.35f;
            emp.Ring.enabled = true;

            if (emp.Sparks != null)
            {
                emp.Sparks.transform.position = center;
                emp.Sparks.Play(true);
            }

            if (emp.PulseLight != null)
            {
                emp.PulseLight.transform.position = center + Vector3.up * 0.5f;
                emp.PulseLight.range = maxRadius * 1.2f;
                emp.PulseLight.intensity = 5.0f;
                emp.PulseLight.enabled = true;
            }

            // Desacelera Voidlings e inimigos na área por 3.0 segundos
            SlowVoidlingsInRadius(center, maxRadius, 3.0f, 0.35f);
        }

        private void UpdateEMPRingGeometry(ActiveEMPShockwave emp, float progress)
        {
            float curRadius = Mathf.Lerp(0.5f, emp.MaxRadius, Mathf.Sqrt(progress));
            float alpha = 1.0f - progress;
            float width = Mathf.Lerp(0.35f, 0.06f, progress);

            Color col = PurpleEMP;
            col.a = alpha;
            emp.Ring.startColor = col;
            emp.Ring.endColor = col;
            emp.Ring.startWidth = width;
            emp.Ring.endWidth = width;

            int segments = 48;
            float step = (2.0f * Mathf.PI) / segments;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * step;
                float x = Mathf.Cos(angle) * curRadius;
                float z = Mathf.Sin(angle) * curRadius;
                emp.Ring.SetPosition(i, emp.Center + new Vector3(x, 0f, z));
            }

            if (emp.PulseLight != null)
            {
                emp.PulseLight.intensity = Mathf.Lerp(5.0f, 0f, progress);
            }
        }

        private void SlowVoidlingsInRadius(Vector3 center, float radius, float duration, float slowSpeedMultiplier)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, _empOverlapBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider col = _empOverlapBuffer[i];
                if (col == null) continue;

                var enemyAI = col.GetComponentInParent<EnemyAI>();
                if (enemyAI != null)
                {
                    enemyAI.ApplySlow(slowSpeedMultiplier, duration);
                }
            }
            Array.Clear(_empOverlapBuffer, 0, count);
        }

        // ── Helper: Reflective Sparks ─────────────────────────────────────────

        public void SpawnReflectiveSparks(Vector3 hitPoint, Vector3 reflectionDir, Color sparkColor)
        {
            for (int i = 0; i < _sparkPool.Count; i++)
            {
                var ps = _sparkPool[i];
                if (!ps.isPlaying)
                {
                    ps.transform.position = hitPoint;
                    ps.transform.rotation = Quaternion.LookRotation(reflectionDir);
                    var main = ps.main;
                    main.startColor = sparkColor;
                    ps.Play(true);
                    return;
                }
            }
        }

        // ── Helper Getters ────────────────────────────────────────────────────

        private ActiveTracer GetAvailableTracer()
        {
            for (int i = 0; i < _tracerPool.Count; i++)
            {
                if (!_tracerPool[i].IsActive) return _tracerPool[i];
            }
            return _tracerPool[0]; // Recycle oldest
        }

        private ActiveArcBeam GetAvailableArc()
        {
            for (int i = 0; i < _arcPool.Count; i++)
            {
                if (!_arcPool[i].IsActive) return _arcPool[i];
            }
            return _arcPool[0]; // Recycle oldest
        }

        private ActiveEMPShockwave GetAvailableEMP()
        {
            for (int i = 0; i < _empPool.Count; i++)
            {
                if (!_empPool[i].IsActive) return _empPool[i];
            }
            return _empPool[0]; // Recycle oldest
        }
    }
}
