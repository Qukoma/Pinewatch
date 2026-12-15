using UnityEngine;

public sealed class Turret : MonoBehaviour
{
    [SerializeField] string title;
    [SerializeField] Transform head, muzzle;
    [SerializeField] Bullet projectile;
    [SerializeField, Min(1)] int price, damage;
    [SerializeField, Min(.1f)] float range, interval;
    [SerializeField, Min(0)] float splash;
    [SerializeField] bool freezes;
    public int FrostLevel => freezes ? Level : 0;
    public string Title => title;
    public int Price => price;
    public int Level { get; private set; } = 1;
    public int UpgradePrice => price * Level * 3 / 4;
    public int Refund => invested * 7 / 10;
    const float RangeStep = 0.45f;
    public float Range => range + RangeStep * (Level - 1);
    public float NextRange => Range + RangeStep;
    public int Damage => DamageAt(Level);
    public int NextDamage => DamageAt(Level + 1);

    int DamageAt(int level) => Mathf.RoundToInt(damage * (1 + 0.65f * (level - 1)));

    public float Splash => splash;
    int invested;
    float cooldown;
    WaveSpawner waves;

    public void Configure(string label, Transform pivot, Transform tip, Bullet shot,
        int cost, int power, float radius, float delay, float area, bool ice = false)
    {
        title = label;
        head = pivot;
        muzzle = tip;
        projectile = shot;
        price = cost;
        damage = power;
        range = radius;
        interval = delay;
        splash = area;
        freezes = ice;
    }

    public void Place(WaveSpawner source) { waves = source; invested = price; }

    public void Upgrade(GameManager game)
    {
        if (Level >= 3 || !game.Spend(UpgradePrice)) return;
        invested += UpgradePrice;
        Level++;
        head.localScale *= 1.08f;
    }

    Enemy FindNearestEnemy()
    {
        // Высота модели не влияет на дальность. Сравниваем квадраты расстояний.
        float bestDistanceSquared = Range * Range;
        Enemy nearest = null;
        foreach (Enemy unit in waves.Active)
        {
            if (!unit || !unit.Alive) continue;
            Vector3 offset = unit.transform.position - transform.position;
            offset.y = 0;
            float distanceSquared = offset.sqrMagnitude;
            if (distanceSquared > bestDistanceSquared) continue;
            bestDistanceSquared = distanceSquared;
            nearest = unit;
        }
        return nearest;
    }

    void Update()
    {
        if (!waves || Time.deltaTime == 0) return;
        cooldown -= Time.deltaTime;
        Enemy target = FindNearestEnemy();
        if (!target) return;
        Vector3 direction = target.transform.position - head.position;
        direction.y = 0;
        if (direction.sqrMagnitude < .0001f) return;
        Quaternion aim = Quaternion.LookRotation(direction);
        head.rotation = Quaternion.RotateTowards(head.rotation, aim, 420 * Time.deltaTime);
        if (cooldown > 0 || Quaternion.Angle(head.rotation, aim) > 8) return;
        Instantiate(projectile, muzzle.position, head.rotation).Fire(target, waves, Damage, splash, FrostLevel);
        cooldown = interval / (1 + .12f*(Level-1));
    }
}
