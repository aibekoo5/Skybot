using UnityEngine;

public enum FxKind { Hit, Muzzle, Pickup, Heal, Death, Land, Win, Hurt }

[CreateAssetMenu(menuName = "Cloud Strike/Juice Settings", fileName = "JuiceSettings")]
public class JuiceSettings : ScriptableObject
{
    [System.Serializable]
    public class FxEntry
    {
        public FxKind kind;
        public ParticleSystem prefab;
        [Range(1, 12)] public int poolSize = 4;
    }

    [Header("Particles")]
    public FxEntry[] effects;

    [Header("Screen shake")]
    public float shakeMaxOffset = 0.35f;
    public float shakeMaxRoll = 3f;
    public float shakeFrequency = 22f;
    public float traumaDecay = 1.8f;
    public float shakePlayerHurt = 0.45f;
    public float shakeEnemyDeath = 0.4f;
    public float shakeBossHit = 0.12f;
    public float shakeBossDeath = 0.9f;
    public float shakeHardLanding = 0.15f;

    [Header("Hit stop")]
    public float hitStopScale = 0.05f;
    public float hitStopEnemyDeath = 0.06f;
    public float hitStopPlayerHurt = 0.05f;
    public float hitStopBossDeath = 0.12f;

    [Header("Landing dust")]
    public float landMinFallSpeed = 3f;
    public float hardLandingSpeed = 8f;

    public FxEntry Get(FxKind k) => effects == null ? null : System.Array.Find(effects, e => e != null && e.kind == k);
}
