using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelRunner : MonoBehaviour
{
    [SerializeField] ItemValues items;
    [SerializeField] float introTime = 2.5f;
    [SerializeField] float endDelay = 2f;
    [SerializeField] string winScene = "Win";

    public static LevelRunner Current { get; private set; }
    public LevelData Data { get; private set; }
    public int Score { get; private set; }

    Movement movement;
    float timeLeft;
    bool finished;
    int enemiesTotal, enemiesKilled;

    void Awake()
    {
        Current = this;
        Data = GameSession.ResolveForActiveScene();
        if (Data == null)
        {
            Debug.LogError($"No LevelData for scene {SceneManager.GetActiveScene().name}, add it to Resources/LevelList");
            enabled = false;
            return;
        }
        movement = FindAnyObjectByType<Movement>();
        timeLeft = Data.timeLimit;
        SpawnEnemies();
        foreach (HazardWave w in Data.hazardWaves) new GameObject("Hazard Wave").AddComponent<Spawner>().Begin(w);
    }

    void Start()
    {
        if (Data == null) return;
        foreach (EnemyBase e in FindObjectsByType<EnemyBase>())
        {
            enemiesTotal++;
            e.Died += OnEnemyDied;
        }
        if (movement == null) return;
        string intro = $"{Data.levelNumber}. {Loc.T(Data.displayName)}\n<size=70%>{Loc.T(Data.goalText)}</size>";
        Health hp = movement.GetComponent<Health>();
        if (hp != null && hp.BonusHearts > 0)
            intro += "\n<size=60%><color=#FFB021>" + Loc.F("Bonus heart! You start with {0} hearts.", hp.MaxHp) + "</color></size>";
        movement.ShowMessage(intro, introTime);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    void SpawnEnemies()
    {
        if (Data.enemies.Count == 0) return;
        Transform root = new GameObject("Enemies (" + Data.name + ")").transform;

        foreach (EnemySpawn s in Data.enemies)
        {
            if (s.prefab == null) continue;
            EnemyBase e = Instantiate(s.prefab, s.position, Quaternion.Euler(0f, s.yaw, 0f), root);
            if (s.patrolPoints == null || s.patrolPoints.Length == 0) continue;

            Transform[] points = new Transform[s.patrolPoints.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new GameObject($"{e.name} point {i}").transform;
                points[i].SetParent(root, false);
                points[i].position = s.patrolPoints[i];
            }
            e.SetPatrolPoints(points);
        }
    }

    void Update()
    {
        if (finished || Data.timeLimit <= 0f) return;

        timeLeft = Mathf.Max(timeLeft - Time.deltaTime, 0f);
        if (movement != null && movement.timerText != null) movement.timerText.text = Loc.F("Time: {0}", Mathf.CeilToInt(timeLeft));
        if (timeLeft > 0f) return;

        finished = true;
        if (movement != null) movement.EndGame(Loc.T("Time's up!"));
        if (AudioManager.Instance != null) AudioManager.Instance.PlayLose();
        Invoke(nameof(Restart), endDelay);
    }

    public void OnCoinCollected() => Score += items.coinScore;

    public void AddScore(int amount) => Score += amount;

    void OnEnemyDied(EnemyBase e)
    {
        enemiesKilled++;
        Score += e.ScoreValue;
    }

    public bool CanExit(bool allCoinsCollected, out string reason)
    {
        reason = "";
        if (Data.goal == LevelGoal.CollectCoins && !allCoinsCollected) reason = Loc.T("Collect all coins first!");
        if (Data.goal == LevelGoal.DefeatAllEnemies && enemiesKilled < enemiesTotal) reason = Loc.T("Defeat all enemies first!");
        if (Data.goal == LevelGoal.DefeatBoss) reason = Loc.T("Defeat the boss!");
        return reason == "";
    }

    public void Complete()
    {
        if (finished) return;
        finished = true;

        Score += items.levelClearScore;
        if (Data.timeLimit > 0f) Score += Mathf.CeilToInt(timeLeft) * items.timeBonusPerSecond;

        int oldBest = SaveSystem.BestScore(Data.levelNumber);
        bool newBest = SaveSystem.CompleteLevel(Data.levelNumber, Score);

        if (movement != null)
        {
            string best = newBest ? Loc.T("NEW BEST!") : Loc.F("Best: {0}", oldBest);
            movement.EndGame(Loc.F("Level complete!\n<size=70%>Score: {0}   {1}</size>", Score, best));
            movement.PlayWinSound();
            Juice.Play(FxKind.Win, movement.transform.position + Vector3.up * 0.5f);
        }
        Invoke(nameof(LoadNext), endDelay);
    }

    void LoadNext()
    {
        LevelData next = LevelList.Instance != null ? LevelList.Instance.Next(Data) : null;
        AdsManager.BetweenLevels(() =>
        {
            if (next != null) GameSession.Play(next);
            else SceneManager.LoadScene(winScene);
        });
    }

    void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
}
