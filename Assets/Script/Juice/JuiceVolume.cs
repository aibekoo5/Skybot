using UnityEngine;
using UnityEngine.Rendering;

// Деңгейдегі жалпы (global) URP Volume-да тұрады: Bloom, Color Adjustments, Vignette.
// Juice өшірілсе (before/after бейнесі) — Volume салмағы 0, яғни «эффектісіз» сурет.
[RequireComponent(typeof(Volume))]
public class JuiceVolume : MonoBehaviour
{
    Volume volume;

    void Awake()
    {
        volume = GetComponent<Volume>();
        Juice.EnabledChanged += Apply;
        Apply(Juice.Enabled);
    }

    void OnDestroy() => Juice.EnabledChanged -= Apply;

    void Apply(bool on)
    {
        if (volume != null) volume.weight = on ? 1f : 0f;
    }
}
