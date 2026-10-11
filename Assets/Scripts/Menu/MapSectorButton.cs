using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.Menu
{
    [RequireComponent(typeof(Button))]
    public class MapSectorButton : MonoBehaviour
    {
        [SerializeField] private MainMenuManager _manager;
        [SerializeField] private int _targetBuildIndex;
        [SerializeField] private TMP_Text _label;

        private void Reset()
        {
            _manager = FindFirstObjectByType<MainMenuManager>();
            _label = GetComponentInChildren<TMP_Text>();
        }

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() =>
            {
                if (_manager != null)
                {
                    _manager.LoadSector(_targetBuildIndex);
                }
                else
                {
                    Debug.LogError("[MapSectorButton] MainMenuManager reference missing!");
                }
            });
        }
    }
}
