using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    public Image[] hearts;
    public Color fullColor = Color.white;
    public Color emptyColor = new Color(0.15f, 0.15f, 0.2f, 0.55f);
    public float lowHpPulse = 0.12f;

    int hp;

    public void SetHearts(int value, int max)
    {
        hp = value;
        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;
            hearts[i].enabled = i < max;
            hearts[i].color = i < hp ? fullColor : emptyColor;
            hearts[i].rectTransform.localScale = Vector3.one;
        }
    }

    void Update()
    {
        if (hp != 1 || hearts.Length == 0 || hearts[0] == null) return;
        float s = 1f + lowHpPulse * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
        hearts[0].rectTransform.localScale = new Vector3(s, s, 1f);
    }
}
