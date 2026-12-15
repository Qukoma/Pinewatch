using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameManager : MonoBehaviour
{
    [SerializeField, Min(1)] int startingGold = 180, startingLives = 10;
    public int Gold { get; private set; }
    public int Lives { get; private set; }
    public int Kills { get; private set; }
    public bool Finished { get; private set; }
    public bool Won { get; private set; }
    public bool Paused { get; private set; }
    public bool Fast { get; private set; }
    public bool Playing => !Paused && !Finished;

    public static bool Veteran;
    public static int Best(int map) {
#if PINEWATCH_TEST
        return testScores[map, Veteran ? 1 : 0];
#else
        return PlayerPrefs.GetInt("best."+map+"."+Veteran);
#endif
    }
#if PINEWATCH_TEST
    static readonly int[,] testScores=new int[LevelCatalog.Scenes.Length,2];
#endif
    void Record()
    {
        int map=LevelCatalog.Current;
        if (Lives<=Best(map)) return;
#if PINEWATCH_TEST
        testScores[map,Veteran ? 1 : 0]=Lives;
#else
        PlayerPrefs.SetInt("best."+map+"."+Veteran,Lives);
        PlayerPrefs.Save();
#endif
    }

    void Awake()
    {
        Time.timeScale = 1;
        Gold = startingGold;
        Landscape.Create();
        Lives = startingLives;
    }

    public bool Spend(int cost)
    {
        if (!Playing || cost < 0 || Gold < cost) return false;
        Gold -= cost;
        return true;
    }

    public void Credit(int amount) { if (!Finished) Gold += amount; }
    public void Reward(int amount) { if (!Finished) { Kills++; Credit(amount); } }

    public void Leak(int damage)
    {
        if (Finished) return;
        Lives = Mathf.Max(0, Lives - damage);
        if (Lives == 0) Finish(false);
    }

    public void Finish(bool victory)
    {
        if (Finished) return;
        Won = victory;
        if (victory) Record();
        Finished = true;
        Time.timeScale = 0;
    }

    public void TogglePause()
    {
        if (Finished) return;
        Paused = !Paused;
        Time.timeScale = Paused ? 0 : (Fast ? 2 : 1);
    }

    public void Speed()
    {
        if (!Playing) return;
        Fast = !Fast;
        Time.timeScale = Fast ? 2 : 1;
    }

    public void Restart()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(gameObject.scene.name);
    }
}
