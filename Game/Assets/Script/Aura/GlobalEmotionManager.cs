using UnityEngine;
using System;

public class GlobalEmotionManager : MonoBehaviour
{
    public static GlobalEmotionManager Instance;

    public Emotion currentDungeonEmotion;

    public event Action<Emotion> OnEmotionChanged;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }


    public void SetDungeonEmotion(Emotion newEmotion)
    {
        currentDungeonEmotion = newEmotion;
        OnEmotionChanged?.Invoke(newEmotion);
    }
}
