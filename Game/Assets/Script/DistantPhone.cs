using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Au Refuge, le téléphone de la chambre s'entend parfois, étouffé et sans direction.</summary>
[RequireComponent(typeof(AudioSource))]
public class DistantPhone : MonoBehaviour
{
    public float firstDelay = 15f;
    public Vector2 silence = new Vector2(60f, 120f);
    [Range(0f, 1f)] public float volume = 0.5f;
    [TextArea] public string thought;

    public int Rings { get; private set; }

    private void OnEnable() => StartCoroutine(Ring());

    private IEnumerator Ring()
    {
        var source = GetComponent<AudioSource>();
        yield return new WaitForSeconds(firstDelay);
        while (true)
        {
            while (Busy())
                yield return new WaitForSeconds(1f);
            source.volume = volume * (SoundManager.Instance != null ? SoundManager.Instance.EffectsVolume : 1f);
            source.Play();
            if (Rings++ == 0)
                Intruder.Say(thought);
            yield return new WaitForSeconds(Random.Range(silence.x, silence.y));
        }
    }

    private static bool Busy() => FinalWave.Running != null || Interlude.IsOpen || HeroSelect.IsOpen || ShopManager.IsOpen
        || SceneManager.GetSceneByName("MenuScene").isLoaded;
}
