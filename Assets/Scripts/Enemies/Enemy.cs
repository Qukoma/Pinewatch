using UnityEngine;

public sealed class Enemy : MonoBehaviour
{
    [SerializeField] string title;
    [SerializeField, Min(.1f)] float moveSpeed;
    [SerializeField, Min(1)] int health, reward, baseDamage;
    [SerializeField] Transform bar;
    public string Title => title;
    public bool Alive { get; private set; }
    GameManager game;
    WaveSpawner wave;
    Waypoints path;
    int next, hp, maximum;

    // У каждого уровня свой таймер. Слабый эффект не продлевает сильный.
    readonly float[] frostUntil = new float[3];
    Renderer body;
    MaterialPropertyBlock iceTint;
    int visibleFrost;

    public static int SlowPercent(int level) => level == 0 ? 0 : 30 + 10 * level;
    public const float FrostSeconds = 1.6f;

    float SpeedFactor()
    {
        int strongest = 0;
        for (int i = frostUntil.Length - 1; i >= 0; i--)
            if (Time.time < frostUntil[i]) { strongest = i + 1; break; }

        if (wave.Storm > 0) strongest=4;
        if (strongest != visibleFrost)
        {
            visibleFrost = strongest;
            if (iceTint == null)
            {
                iceTint = new MaterialPropertyBlock();
                iceTint.SetColor("_Color", new Color32(104, 210, 255, 255));
            }
            body.SetPropertyBlock(strongest > 0 ? iceTint : null);
        }
        return strongest==4 ? 0 : 1f - SlowPercent(strongest) / 100f;
    }

    public void Configure(string label, float speed, int life, int coins, int damage, Transform fill)
    {
        title = label;
        moveSpeed = speed;
        health = life;
        reward = coins;
        baseDamage = damage;
        bar = fill;
    }

    public void Initialize(Waypoints route, GameManager manager, float multiplier, WaveSpawner source)
    {
        wave=source;
        body = GetComponent<Renderer>();
        path = route;
        game = manager;
        next = 1;
        hp = maximum = Mathf.CeilToInt(health * multiplier);
        Alive = true;
    }

    void Update()
    {
        if (!Alive || !game.Playing) return;
        float step = moveSpeed * SpeedFactor() * Time.deltaTime;
        while (step > 0 && next < path.Count)
        {
            Vector3 target = path.GetPoint(next);
            float distance = Vector3.Distance(transform.position, target);
            if (distance > step)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, step);
                return;
            }
            transform.position = target;
            step -= distance;
            next++;
        }
        if (next >= path.Count)
        {
            Alive = false;
            game.Leak(baseDamage);
            Destroy(gameObject);
        }
    }

    public void Hit(int amount, int frostLevel = 0)
    {
        // Destroy откладывается до конца кадра. Награду выдаём только один раз.
        if (!Alive || game.Finished) return;
        hp -= amount;
        if (hp <= 0)
        {
            Alive = false;
            game.Reward(reward);
            Destroy(gameObject);
            return;
        }
        if (frostLevel > 0 && frostLevel <= frostUntil.Length)
            frostUntil[frostLevel - 1] = Time.time + FrostSeconds;
        float fraction = (float)hp / maximum;
        bar.localScale = new Vector3(.94f*fraction,.08f,.04f);
        bar.localPosition = Vector3.left * (.47f*(1-fraction)) + Vector3.back*.035f;
    }
}
