using UnityEngine;
using UnityEngine.SceneManagement;

namespace InkBlade
{
    public sealed class PracticeEntry : MonoBehaviour
    {
        [SerializeField] private string practiceScenePath = "Assets/Scenes/Practice.unity";

        private void Start()
        {
            SceneManager.LoadSceneAsync(practiceScenePath, LoadSceneMode.Single);
        }
    }
}
