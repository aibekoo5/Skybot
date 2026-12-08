using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] string key;

    public string Key
    {
        get => key;
        set { key = value; Apply(); }
    }

    void OnEnable()
    {
        Loc.Changed += Apply;
        Apply();
    }

    void OnDisable() => Loc.Changed -= Apply;

    void Apply()
    {
        if (string.IsNullOrEmpty(key)) return;
        string s = Loc.T(key);
        if (TryGetComponent(out TMP_Text tmp)) tmp.text = s;
        else if (TryGetComponent(out Text legacy)) legacy.text = s;
    }
}
