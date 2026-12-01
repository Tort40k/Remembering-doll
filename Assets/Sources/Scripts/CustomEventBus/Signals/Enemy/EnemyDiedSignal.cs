using UnityEngine;
public class EnemyDiedSignal
{
    public readonly GameObject Enemy;

    public EnemyDiedSignal(GameObject enemy)
    {
        Enemy = enemy;
    }
}