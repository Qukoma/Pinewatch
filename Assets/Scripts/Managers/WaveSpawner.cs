using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class WaveSpawner : MonoBehaviour
{
    [System.Serializable]
    public sealed class Wave
    {
        public Enemy enemyPrefab;
        [Min(1)] public int enemyCount;
        [Min(.05f)] public float spawnInterval;
        [Min(0)] public float delayBeforeWave = 8;
        [Min(.1f)] public float healthMultiplier = 1;
    }

    [SerializeField] Waypoints waypoints;
    [SerializeField] GameManager game;
    [SerializeField] Wave[] waves;
    readonly List<Enemy> enemies = new List<Enemy>();
    public IReadOnlyList<Enemy> Active => enemies;
    public int CurrentWave { get; private set; }
    public int TotalWaves => waves.Length;
    public bool Waiting { get; private set; } = true;
    public float Seconds { get; private set; }
    public Wave Upcoming => waves[Mathf.Min(CurrentWave, TotalWaves-1)];
    bool requested;
    public const int StormDuration = 3;
    public const int StormCooldown = 30;
    float stormEndsAt;
    float nextStormAt;

    public float Storm => Mathf.Max(0, stormEndsAt - Time.time);
    public float Recharge => Mathf.Max(0, nextStormAt - Time.time);
    public bool Ready => game.Playing && !Waiting && Recharge == 0 && enemies.Exists(e => e && e.Alive);

    public void Blizzard()
    {
        if (!Ready) return;

        // Оба таймера идут с момента нажатия и останавливаются на паузе.
        stormEndsAt = Time.time + StormDuration;
        nextStormAt = Time.time + StormCooldown;
    }

    public void Configure(GameManager manager, Waypoints path, Wave[] settings)
    {
        game = manager;
        waypoints = path;
        waves = settings;
    }

    public void Launch()
    {
        if (game.Playing && Waiting) requested = true;
    }

    bool ShouldWait()
    {
        if (game.Paused) return true;
        if (requested) return false;
        return CurrentWave == 0 || Seconds > 0;
    }

    IEnumerator Start()
    {
        foreach (Wave wave in waves)
        {
            // До первого запуска игрок строит без ограничения времени.
            Waiting = true;
            Seconds = wave.delayBeforeWave;
            while (ShouldWait())
            {
                if (game.Finished) yield break;
                if (game.Playing && CurrentWave > 0)
                    Seconds = Mathf.Max(0, Seconds - Time.deltaTime);
                yield return null;
            }
            requested = false;
            Waiting = false;
            CurrentWave++;
            float health = wave.healthMultiplier * (GameManager.Veteran ? 1.25f : 1f);
            for (int i = 0; i < wave.enemyCount; i++)
            {
                if (game.Finished) yield break;
                Enemy unit = Instantiate(wave.enemyPrefab, waypoints.GetPoint(0), Quaternion.identity);
                unit.Initialize(waypoints, game, health, this);
                enemies.Add(unit);
                if (i+1 < wave.enemyCount) yield return new WaitForSeconds(wave.spawnInterval);
            }
            // Удаляем погибших здесь, когда снаряд уже закончил обход списка.
            while (enemies.Count > 0)
            {
                if (game.Finished) yield break;
                enemies.RemoveAll(e => !e || !e.Alive);
                if (enemies.Count > 0) yield return null;
            }
            if (CurrentWave < TotalWaves) game.Credit(25);
        }
        game.Finish(true);
    }
}
