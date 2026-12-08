using TMPro;
using UnityEngine;

public class EnemyGate : MonoBehaviour
{
    [SerializeField] GameObject door;
    [SerializeField] GameObject exitTrigger;
    [SerializeField] TextMeshProUGUI counterText;
    [SerializeField] TextMeshProUGUI messageText;
    [SerializeField] float doorSinkSpeed = 2f;

    int total, alive;
    bool opening;

    void Start()
    {
        EnemyBase[] enemies = FindObjectsByType<EnemyBase>();
        total = alive = enemies.Length;
        foreach (EnemyBase e in enemies) e.Died += OnEnemyDied;
        if (exitTrigger != null) exitTrigger.SetActive(total == 0);
        UpdateText();
    }

    void Update()
    {
        if (!opening || door == null) return;
        door.transform.position += Vector3.down * doorSinkSpeed * Time.deltaTime;
        if (door.transform.position.y < -4f) door.SetActive(false);
    }

    void OnEnemyDied(EnemyBase e)
    {
        alive--;
        UpdateText();
        if (alive <= 0) Open();
    }

    void Open()
    {
        opening = true;
        if (exitTrigger != null) exitTrigger.SetActive(true);
        if (messageText != null) messageText.text = Loc.T("Gate open!");
        Invoke(nameof(ClearMessage), 2f);
    }

    void ClearMessage()
    {
        if (messageText != null && messageText.text == Loc.T("Gate open!")) messageText.text = "";
    }

    void UpdateText()
    {
        if (counterText != null) counterText.text = Loc.F("Enemies: {0} / {1}", total - alive, total);
    }
}
