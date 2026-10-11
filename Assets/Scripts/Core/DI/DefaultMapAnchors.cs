using System.Collections.Generic;
using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper.Core.DI
{
    /// <summary>
    /// Provedor padrão de âncoras baseado em Tags caso a cena não tenha GameContext.
    /// Garante o contrato de Multi-Map Scalability e suporte a injeção VContainer.
    /// </summary>
    public sealed class DefaultMapAnchors : IMapAnchors
    {
        public Transform ActivePlayer
        {
            get
            {
                var go = GameObject.FindWithTag("Player");
                if (go == null) go = GameObject.FindWithTag("Respawn");
                return go != null ? go.transform : null;
            }
        }

        public Transform PedestalAnchor
        {
            get
            {
                var go = GameObject.FindWithTag("Pedestal");
                if (go == null) go = GameObject.Find("Pedestal");
                return go != null ? go.transform : null;
            }
        }

        public Camera ActiveCamera => Camera.main;

        public IReadOnlyList<Transform> MapSpawnPoints
        {
            get
            {
                var gos = GameObject.FindGameObjectsWithTag("SpawnPoint");
                var list = new List<Transform>(gos.Length);
                for (int i = 0; i < gos.Length; i++)
                {
                    if (gos[i] != null) list.Add(gos[i].transform);
                }
                return list;
            }
        }

        // Aliases de conveniência
        public Transform PlayerSpawnPoint => ActivePlayer;
        public Transform CatPedestalPoint => PedestalAnchor;
        public Transform[] EnemySpawnPoints
        {
            get
            {
                var gos = GameObject.FindGameObjectsWithTag("SpawnPoint");
                var transforms = new Transform[gos.Length];
                for (int i = 0; i < gos.Length; i++)
                {
                    transforms[i] = gos[i].transform;
                }
                return transforms;
            }
        }
    }
}
