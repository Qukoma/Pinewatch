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
    float stormEnd = -100;
    public float Storm => Mathf.Max(0,stormEnd-Time.time);
    public float Recharge => Mathf.Max(0,stormEnd+27-Time.time);
    public bool Ready => game.Playing && Recharge<=0 && !Waiting && enemies.Exists(e=>e && e.Alive);
    public void Blizzard()
    {
        if (Ready) stormEnd=Time.time+3;
    }

    public void Configure(GameManager manager, Waypoints path, Wave[] settings)
    {
        game = manager;
        waypoints = path;
        waves = settings;
    }

    public void Launch() { if (game.Playing && Waiting) requested = true; }

    IEnumerator Start()
    {
        foreach (Wave wave in waves)
        {
            // До первого запуска игрок строит без ограничения времени.
            Waiting = true;
            Seconds = wave.delayBeforeWave;
            while (game.Paused || (!requested && (CurrentWave == 0 || Seconds > 0)))
            {
                if (game.Finished) yield break;
                if (game.Playing && CurrentWave > 0)
                    Seconds = Mathf.Max(0, Seconds - Time.deltaTime);
                yield return null;
            }
            requested = false;
            Waiting = false;
            CurrentWave++;
            for (int i = 0; i < wave.enemyCount; i++)
            {
                if (game.Finished) yield break;
                Enemy unit = Instantiate(wave.enemyPrefab, waypoints.GetPoint(0), Quaternion.identity);
                unit.Initialize(waypoints, game, wave.healthMultiplier*(GameManager.Veteran ? 1.25f : 1f),this);
                enemies.Add(unit);
                if (i+1 < wave.enemyCount) yield return new WaitForSeconds(wave.spawnInterval);
            }
            // Список не меняется в момент перебора при взрыве снаряда.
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
