using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>Donne la couleur de leur terre aux salles qui n'ont ni réglage d'image ni brume à elles.</summary>
public static class RoomMood
{
    public static void Settle(Scene scene, Story.Land land)
    {
        if (land == null || scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<Volume>(true) != null))
            return;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(land.color, Color.white, 0.5f) * 0.55f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.02f;
        RenderSettings.fogColor = land.color * 0.25f;

        var volume = new GameObject("Ambiance").AddComponent<Volume>();
        VolumeProfile profile = volume.profile;
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
        var bloom = profile.Add<Bloom>();
        bloom.intensity.Override(0.7f);
        bloom.threshold.Override(0.95f);
        profile.Add<Vignette>().intensity.Override(0.3f);
        var colors = profile.Add<ColorAdjustments>();
        colors.contrast.Override(8f);
        colors.postExposure.Override(0.25f);
        colors.colorFilter.Override(Color.Lerp(Color.white, land.color, 0.12f));

        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Camera view in root.GetComponentsInChildren<Camera>(true))
                if (view.targetTexture == null)
                    view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
    }
}
