using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Nombre exacto de la escena del nivel")]
    [SerializeField] private string levelSceneName = "SampleScene";

    // Se conecta al botón "Jugar"
    public void PlayGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(levelSceneName);
    }

    // Se conecta al botón "Salir"
    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}