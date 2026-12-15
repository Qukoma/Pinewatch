using UnityEngine;

public sealed class Bullet : MonoBehaviour
{
    [SerializeField, Min(1)] float speed = 14;
    Enemy target;
    WaveSpawner waves;
    int damage, frostLevel;
    float splash;
    Vector3 destination;
    bool exploding;
    float age;

    public void Fire(Enemy enemy, WaveSpawner source, int power, float area, int iceLevel)
    {
        target = enemy;
        waves = source;
        damage = power;
        // Снаряд сохраняет характеристики на момент выстрела.
        frostLevel = iceLevel;
        splash = area;
        destination = target.transform.position;
    }

    void Update()
    {
        if (Time.deltaTime == 0) return;
        if (exploding)
        {
            age += Time.deltaTime;
            transform.localScale = new Vector3(1,.08f,1) * (2*splash*age/.16f);
            if (age >= .16f) Destroy(gameObject);
            return;
        }
        // Если цель уже уничтожена, заряд долетает до её последней позиции.
        if (target && target.Alive) destination = target.transform.position;
        transform.position = Vector3.MoveTowards(transform.position, destination, speed*Time.deltaTime);
        if (transform.position != destination) return;
        if (splash <= 0)
        {
            if (target) target.Hit(damage, frostLevel);
            Destroy(gameObject);
            return;
        }
        foreach (Enemy unit in waves.Active)
            if (unit && unit.Alive && (unit.transform.position-destination).sqrMagnitude <= splash*splash)
                unit.Hit(damage, frostLevel);
        exploding = true;
        transform.position = new Vector3(destination.x,.13f,destination.z);
    }
}
