using UnityEngine;
using UnityEngine.UI;

public class LanguageButtons : MonoBehaviour
{
    [SerializeField] Button[] buttons = new Button[3];
    [SerializeField] Color selected = new Color(1.00f, 0.69f, 0.13f, 1f);
    [SerializeField] Color normal = new Color(0.20f, 0.29f, 0.47f, 1f);

    void Awake()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            Lang lang = (Lang)i;
            if (buttons[i] != null) buttons[i].onClick.AddListener(() => Loc.Set(lang));
        }
    }

    void OnEnable()
    {
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDisable() => Loc.Changed -= Refresh;

    void Refresh()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            bool on = (int)Loc.Current == i;
            buttons[i].image.color = on ? selected : normal;
            TMPro.TMP_Text t = buttons[i].GetComponentInChildren<TMPro.TMP_Text>(true);
            if (t != null) t.color = on ? new Color(0.08f, 0.09f, 0.14f) : Color.white;
        }
    }
}
