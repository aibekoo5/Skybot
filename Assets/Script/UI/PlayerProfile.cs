using TMPro;
using UnityEngine;

public class PlayerProfile : MonoBehaviour
{
    static readonly Color[] Palette =
    {
        new Color(0.34f, 0.68f, 0.75f),
        new Color(0.36f, 0.78f, 0.42f),
        new Color(0.95f, 0.72f, 0.25f),
    };

    public TextMeshProUGUI nameText;

    void Start()
    {
        SettingsData s = SaveSystem.Settings;
        if (nameText != null) nameText.text = string.IsNullOrWhiteSpace(s.playerName) ? Loc.T("Player") : s.playerName;
        if (s.playerColor >= Palette.Length) return;

        foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
            if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Body"))
                r.material.color = Palette[s.playerColor];
    }
}
