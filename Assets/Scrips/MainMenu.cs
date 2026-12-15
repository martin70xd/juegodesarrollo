using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Nombre exacto de la escena del nivel")]
    [SerializeField] private string levelSceneName = "SampleScene";

    [Header("Fundido a negro antes de cargar (opcional)")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private float fadeOutDuration = 0.35f;

    // Se conecta al botón "Jugar"
    public void PlayGame()
    {
        Time.timeScale = 1f;

        if (fadeOverlay != null)
            StartCoroutine(FadeAndLoad());
        else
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

    private IEnumerator FadeAndLoad()
    {
        fadeOverlay.gameObject.SetActive(true);
        fadeOverlay.blocksRaycasts = true;

        float alpha = fadeOverlay.alpha;
        float t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Lerp(alpha, 1f, t / fadeOutDuration);
            yield return null;
        }

        fadeOverlay.alpha = 1f;
        SceneManager.LoadScene(levelSceneName);
    }
}
