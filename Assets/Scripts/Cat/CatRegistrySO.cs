using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    [CreateAssetMenu(menuName = "CatKeeper/Meta/Cat Registry", fileName = "CatRegistry")]
    public class CatRegistrySO : ScriptableObject
    {
        [SerializeField] private CatArchetypeSO[] _allCats;

        public IReadOnlyList<CatArchetypeSO> AllCats => _allCats;

        public CatArchetypeSO GetCatById(string id)
        {
            if (_allCats == null) return null;
            for (int i = 0; i < _allCats.Length; i++)
            {
                if (_allCats[i].ArchetypeName == id)
                    return _allCats[i];
            }
            return null;
        }
    }
}
