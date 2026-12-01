using System;
using UnityEngine;

[Serializable]
public class EnemySpawnGroup
{
    public GameObject enemyPrefab;
    public int count = 3;
    public float spawnInterval = 0.75f;
    public float startDelay = 0f;
}

[Serializable]
public class Wave
{
    public string waveName;
    public EnemySpawnGroup[] groups;
}