using UnityEngine;

// Ойындағы әр «маңызды сәттің» эффектісі. Juice.Play(FxKind.Hit, ...) осы тізімнен prefab алады.
public enum FxKind { Hit, Muzzle, Pickup, Heal, Death, Land, Win, Hurt }

// Week 13 — Juice Pass. Барлық эффект сандары осы asset-те (Resources/JuiceSettings),
// кодта емес: шайқалу күші, hit stop ұзақтығы, әр оқиғаның бөлшек prefab-ы.
[CreateAssetMenu(menuName = "Cloud Strike/Juice Settings", fileName = "JuiceSettings")]
public class JuiceSettings : ScriptableObject
{
    [System.Serializable]
    public class FxEntry
    {
        public FxKind kind;
        public ParticleSystem prefab;
        [Range(1, 12)] public int poolSize = 4;   // бір уақытта қанша дана ойнай алады
    }

    [Header("Бөлшектер (5+ оқиға)")]
    public FxEntry[] effects;

    [Header("Экран шайқалуы (trauma 0..1, шайқалу = trauma²)")]
    public float shakeMaxOffset = 0.35f;      // метр
    public float shakeMaxRoll = 3f;           // градус
    public float shakeFrequency = 22f;        // Perlin жиілігі
    public float traumaDecay = 1.8f;          // секундына қанша азаяды
    public float shakePlayerHurt = 0.45f;
    public float shakeEnemyDeath = 0.4f;
    public float shakeBossHit = 0.12f;
    public float shakeBossDeath = 0.9f;
    public float shakeHardLanding = 0.15f;

    [Header("Hit stop (уақыт тоқтайды, сосын әрқашан 1-ге қайтады)")]
    public float hitStopScale = 0.05f;        // 0 емес: пауза (timeScale == 0) мен hit stop шатаспасын
    public float hitStopEnemyDeath = 0.06f;
    public float hitStopPlayerHurt = 0.05f;
    public float hitStopBossDeath = 0.12f;

    [Header("Түсу шаңы")]
    public float landMinFallSpeed = 3f;       // м/с — одан баяу түссе шаң жоқ
    public float hardLandingSpeed = 8f;       // м/с — экран сәл шайқалады

    public FxEntry Get(FxKind k)
    {
        if (effects != null)
            foreach (FxEntry e in effects)
                if (e != null && e.kind == k) return e;
        return null;
    }
}
