#if UNITY_EDITOR
using UnityEditor;

namespace CatKeeper.Editor
{
    public static class CreateSurgeCardsUtility
    {
        [MenuItem("Tools/CatKeeper/Generate Quantum Surge Cards")]
        public static void GenerateAllCards()
        {
            QuantumSurgeCatalogGenerator.GenerateCards();
        }
    }
}
#endif
