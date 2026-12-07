using UnityEngine;
using UnityEngine.Rendering;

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

    void Apply(bool on) => volume.weight = on ? 1f : 0f;
}
