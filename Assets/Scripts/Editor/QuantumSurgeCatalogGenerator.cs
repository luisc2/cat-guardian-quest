#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatKeeper.Editor
{
    public static class QuantumSurgeCatalogGenerator
    {
        private const string FOLDER_PATH = "Assets/CatKeeper/Data/QuantumSurgeCards";

        [MenuItem("CatKeeper/Generate/Cards")]
        [MenuItem("CatKeeper/Generate/QuantumSurgeCards")]
        public static void GenerateCards()
        {
            if (!Directory.Exists(FOLDER_PATH))
            {
                Directory.CreateDirectory(FOLDER_PATH);
                AssetDatabase.Refresh();
            }

            CreateOrUpdateCard("surge_synaptic_overclock", "Overclock Sinaptico",
                "Sobrecarga neural: +25% na cadencia de disparo de todas as armas ativas.",
                CardEffectType.SynapticOverclock, 0.25f, CardRarity.Common, 15);

            CreateOrUpdateCard("surge_positron_lead", "Chumbo de Positrons",
                "Municao quantica: +35% no dano cinetico e energetico de todos os disparos.",
                CardEffectType.PositronLead, 0.35f, CardRarity.Rare, 25);

            CreateOrUpdateCard("surge_vacuum_stabilizer", "Estabilizador de Vacuo",
                "Modulador de entropia: o Gato perde 30% menos estabilidade fora do pedestal.",
                CardEffectType.VacuumStabilizer, 0.30f, CardRarity.Common, 15);

            CreateOrUpdateCard("surge_zero_point_thrust", "Impulso de Ponto Zero",
                "Propulsores inerciais: +20% na velocidade de deslocamento do jogador.",
                CardEffectType.ZeroPointThrust, 0.20f, CardRarity.Common, 15);

            CreateOrUpdateCard("surge_kinetic_resonance", "Ressonancia Cinetica",
                "Onda expansiva: o Dash emite uma onda de choque que repele e atordoa ameacas.",
                CardEffectType.KineticResonance, 1.0f, CardRarity.Rare, 25);

            CreateOrUpdateCard("surge_quantum_coil", "Bobina Quantica",
                "Inducao em cadeia: feixes e disparos ricocheteiam em +1 alvo adicional.",
                CardEffectType.QuantumCoil, 1.0f, CardRarity.Rare, 25);

            CreateOrUpdateCard("surge_containment_field", "Campo de Contencao",
                "Fluxo amplificado: +1.5m no raio de atracao magnetica do pedestal.",
                CardEffectType.ContainmentField, 1.5f, CardRarity.Common, 15);

            CreateOrUpdateCard("surge_entropy_shield", "Escudo de Entropia",
                "Defesa temporal: ignora 1 impacto com forcador de drop a cada 25 segundos.",
                CardEffectType.EntropyShield, 25.0f, CardRarity.QuantumOverload, 40);

            CreateOrUpdateCard("surge_hyper_reload", "Hiper-Recarga",
                "Sincronia perfeita: zona ativa de recarga rapida aumentada em 50%.",
                CardEffectType.HyperReload, 0.50f, CardRarity.Common, 15);

            CreateOrUpdateCard("surge_critical_explosion", "Explosao Critica",
                "Detonacao de singularidade: inimigos eliminados por critico explodem em area.",
                CardEffectType.CriticalExplosion, 1.0f, CardRarity.Rare, 25);

            CreateOrUpdateCard("surge_residual_magnetism", "Magnetismo Residual",
                "Campo atrator: Orbes de Entropia e coletaveis sao atraidos de 3x mais longe.",
                CardEffectType.ResidualMagnetism, 3.0f, CardRarity.Common, 15);

            CreateOrUpdateCard("surge_feline_singularity", "Singularidade Felina",
                "Distorcao de massa: o arremesso do gato cria um vortice gravitacional temporario.",
                CardEffectType.FelineSingularity, 1.0f, CardRarity.QuantumOverload, 40);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=green>[QuantumSurgeCatalogGenerator]</color> Arsenal de 12 Cartas gerado com sucesso em " + FOLDER_PATH);
        }

        private static void CreateOrUpdateCard(string id, string title, string desc, CardEffectType type, float value, CardRarity rarity, int cost = 15)
        {
            string assetPath = $"{FOLDER_PATH}/{id}.asset";
            var card = AssetDatabase.LoadAssetAtPath<QuantumSurgeCardSO>(assetPath);
            if (card == null)
            {
                card = ScriptableObject.CreateInstance<QuantumSurgeCardSO>();
                AssetDatabase.CreateAsset(card, assetPath);
            }

            card.Initialize(id, title, desc, type, value, rarity, cost);
            EditorUtility.SetDirty(card);
        }
    }
}
#endif
