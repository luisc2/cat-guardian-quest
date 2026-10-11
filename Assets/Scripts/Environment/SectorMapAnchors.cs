using System.Collections.Generic;
using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper.Environment
{
    /// <summary>
    /// SectorMapAnchors — Provedor de âncoras para qualquer setor ou arena do jogo.
    /// Implementa IMapAnchors cumprindo estritamente as regras de Multi-Map Scalability.
    /// Garante funcionamento plug-and-play tanto com objetos pré-vinculados quanto com fallback via Tags.
    /// </summary>
    [DisallowMultipleComponent]
    public class SectorMapAnchors : MonoBehaviour, IMapAnchors
    {
        [Header("Scene Anchors")]
        [SerializeField] private Transform activePlayer;
        [SerializeField] private Transform pedestalAnchor;
        [SerializeField] private Camera activeCamera;
        [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

        public Transform ActivePlayer
        {
            get
            {
                if (activePlayer != null) return activePlayer;
                var go = GameObject.FindWithTag("Player") ?? GameObject.FindWithTag("Respawn");
                if (go != null) activePlayer = go.transform;
                return activePlayer;
            }
        }

        public Transform PedestalAnchor
        {
            get
            {
                if (pedestalAnchor != null) return pedestalAnchor;
                var go = GameObject.FindWithTag("Pedestal") ?? GameObject.Find("Pedestal");
                if (go != null) pedestalAnchor = go.transform;
                return pedestalAnchor;
            }
        }

        public Camera ActiveCamera
        {
            get
            {
                if (activeCamera != null) return activeCamera;
                activeCamera = Camera.main;
                return activeCamera;
            }
        }

        public IReadOnlyList<Transform> MapSpawnPoints
        {
            get
            {
                if (spawnPoints != null && spawnPoints.Count > 0) return spawnPoints;

                var gos = GameObject.FindGameObjectsWithTag("SpawnPoint");
                if (spawnPoints == null) spawnPoints = new List<Transform>(gos.Length);
                spawnPoints.Clear();
                for (int i = 0; i < gos.Length; i++)
                {
                    if (gos[i] != null) spawnPoints.Add(gos[i].transform);
                }
                return spawnPoints;
            }
        }

        public void Configure(Transform player, Transform pedestal, Camera cam, IEnumerable<Transform> spawns)
        {
            activePlayer = player;
            pedestalAnchor = pedestal;
            activeCamera = cam;
            if (spawnPoints == null) spawnPoints = new List<Transform>();
            spawnPoints.Clear();
            if (spawns != null) spawnPoints.AddRange(spawns);
        }
    }
}
