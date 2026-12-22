using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ScreenFader : MonoBehaviour
{
    public Image fadeImage;
    public float fadeDuration = 1f;

    private static ScreenFader instance;

    public static bool IsFading { get; private set; }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            IsFading = false;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static void FadeAndLoadScene(string sceneName, float duration)
    {
        if (IsFading)
            return;

        // Le fondu n'existe que si le jeu a démarré par « Design world ».
        if (instance == null)
        {
            SaveAndLoad(sceneName);
            return;
        }

        IsFading = true;
        instance.StartCoroutine(instance.FadeOutAndLoad(sceneName, duration));
    }

    private IEnumerator FadeOutAndLoad(string sceneName, float duration)
    {
        yield return Fade(0f, 1f, duration);
        SaveAndLoad(sceneName);
        yield return null;
        IsFading = false;
        yield return Fade(1f, 0f, duration);
    }

    private static void SaveAndLoad(string sceneName)
    {
        // La scène suivante relit la sauvegarde : elle doit être à jour.
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        Color color = fadeImage.color;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            color.a = Mathf.Lerp(from, to, elapsed / duration);
            fadeImage.color = color;
            yield return null;
        }
        color.a = to;
        fadeImage.color = color;
    }
}
