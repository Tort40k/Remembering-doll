using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using VContainer;
using VContainer.Unity;

public class WaveController : MonoBehaviour
{
    public enum SpawnSelectionMode
    {
        RoundRobin,
        Random
    }

    [Header("Spawners & UI")]
    [SerializeField] private Transform[] _spawnPoints;
    [SerializeField] private SpawnSelectionMode _spawnMode = SpawnSelectionMode.RoundRobin;
    [SerializeField] private TextMeshProUGUI _waveCountText;
    [SerializeField] private TextMeshProUGUI _waveProgressText;
    [SerializeField] private TextMeshProUGUI _aliveEnemiesText;

    [Header("Target Override")]
    [SerializeField] private Transform _targetOverride;

    [Header("Waves")]
    [SerializeField] private Wave[] _waves;
    [SerializeField] private float _timeBetweenWaves = 5f;
    [SerializeField] private float _initialCountdown = 2f;

    private readonly List<Transform> _activeSpawnPoints = new List<Transform>();
    private readonly HashSet<GameObject> _trackedEnemies = new HashSet<GameObject>();

    private IObjectResolver _resolver;
    private EventBus _eventBus;
    private Transform _playerTarget;
    private float _countdown;
    private int _waveIndex;
    private int _completedWaves;
    private int _spawnPointIndex;
    private int _aliveEnemies;
    private bool _isSpawning;
    private bool _waveInProgress;
    private bool _countdownActive;
    private bool _isSubscribed;

    public int AliveEnemies => _aliveEnemies;
    public int CompletedWaves => _completedWaves;
    public int TotalWaves => _waves != null ? _waves.Length : 0;

    [Inject]
    public void Construct(IObjectResolver resolver, EventBus eventBus, Character player = null)
    {
        _resolver = resolver;
        _eventBus = eventBus;
        _playerTarget = _targetOverride != null ? _targetOverride : (player != null ? player.transform : null);
        _countdown = _initialCountdown;
        _countdownActive = false;

        RebuildSpawnPoints();
        UpdateWaveProgressUI();
        UpdateAliveEnemiesUI();
        UpdateCountdownUI(active: false);

        if (!_isSubscribed && _eventBus != null)
        {
            _eventBus.Subscribe<EnemyDiedSignal>(OnEnemyDied);
            _isSubscribed = true;
        }
    }

    private void OnDestroy()
    {
        if (_isSubscribed && _eventBus != null)
        {
            _eventBus.Unsubscribe<EnemyDiedSignal>(OnEnemyDied);
            _isSubscribed = false;
        }
    }

    private void OnTransformChildrenChanged()
    {
        RebuildSpawnPoints();
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        if (_isSpawning || _aliveEnemies > 0)
        {
            _countdownActive = false;
            UpdateCountdownUI(active: false);
            return;
        }

        if (_waveInProgress)
        {
            _waveInProgress = false;
            _completedWaves++;
            UpdateWaveProgressUI();
        }

        if (_waves == null || _waveIndex >= _waves.Length)
        {
            if (_waveCountText != null)
                _waveCountText.text = "DONE";

            UpdateWaveProgressUI();
            enabled = false;
            return;
        }

        if (!_countdownActive)
        {
            _countdown = _waveIndex == 0 ? _initialCountdown : _timeBetweenWaves;
            _countdownActive = true;
            UpdateCountdownUI(active: true);
        }

        if (_countdown <= 0f)
        {
            _countdownActive = false;
            _waveInProgress = true;
            UpdateCountdownUI(active: false);
            StartCoroutine(SpawnWaveRoutine(_waves[_waveIndex]));
            _waveIndex++;
            return;
        }

        _countdown = Mathf.Max(0f, _countdown - Time.deltaTime);
        UpdateCountdownUI(active: true);
    }

    private void OnEnemyDied(EnemyDiedSignal signal)
    {
        if (signal?.Enemy != null)
        {
            if (!_trackedEnemies.Remove(signal.Enemy))
                return;
        }

        _aliveEnemies = Mathf.Max(0, _aliveEnemies - 1);
        UpdateAliveEnemiesUI();
    }

    private IEnumerator SpawnWaveRoutine(Wave wave)
    {
        _isSpawning = true;

        if (wave != null && wave.groups != null)
        {
            for (int g = 0; g < wave.groups.Length; g++)
            {
                EnemySpawnGroup group = wave.groups[g];
                if (group == null || group.enemyPrefab == null || group.count <= 0)
                    continue;

                if (group.startDelay > 0f)
                    yield return new WaitForSeconds(group.startDelay);

                float interval = Mathf.Max(0.01f, group.spawnInterval);

                for (int i = 0; i < group.count; i++)
                {
                    SpawnSingleEnemy(group.enemyPrefab);
                    if (i < group.count - 1)
                        yield return new WaitForSeconds(interval);
                }
            }
        }

        _isSpawning = false;
    }

    private void SpawnSingleEnemy(GameObject prefab)
    {
        Transform point = GetNextSpawnPoint();
        Vector3 pos = point != null ? point.position : transform.position;
        Quaternion rot = point != null ? point.rotation : transform.rotation;

        GameObject instance = Instantiate(prefab, pos, rot);

        Transform target = _targetOverride != null ? _targetOverride : _playerTarget;
        if (target != null && instance.TryGetComponent<Enemy>(out var enemy))
        {
            enemy.SetTarget(target);
        }

        _resolver?.InjectGameObject(instance);

        _trackedEnemies.Add(instance);
        _aliveEnemies++;
        UpdateAliveEnemiesUI();
        _eventBus?.Invoke(new EnemySpawnedSignal(instance));
    }

    private void UpdateCountdownUI(bool active)
    {
        if (_waveCountText == null)
            return;

        _waveCountText.text = active ? $"{_countdown:00.00}" : "--";
    }

    private void UpdateWaveProgressUI()
    {
        if (_waveProgressText != null)
            _waveProgressText.text = $"{_completedWaves}/{TotalWaves}";
    }

    private void UpdateAliveEnemiesUI()
    {
        if (_aliveEnemiesText != null)
            _aliveEnemiesText.text = $"{_aliveEnemies}";
    }

    private Transform GetNextSpawnPoint()
    {
        if (_activeSpawnPoints.Count == 0)
            RebuildSpawnPoints();

        if (_activeSpawnPoints.Count == 0)
            return transform;

        if (_spawnMode == SpawnSelectionMode.Random)
        {
            int idx = Random.Range(0, _activeSpawnPoints.Count);
            return _activeSpawnPoints[idx];
        }

        Transform point = _activeSpawnPoints[_spawnPointIndex % _activeSpawnPoints.Count];
        _spawnPointIndex = (_spawnPointIndex + 1) % _activeSpawnPoints.Count;
        return point;
    }

    private void RebuildSpawnPoints()
    {
        _activeSpawnPoints.Clear();

        if (_spawnPoints != null && _spawnPoints.Length > 0)
        {
            for (int i = 0; i < _spawnPoints.Length; i++)
            {
                if (_spawnPoints[i] != null && _spawnPoints[i] != transform)
                    _activeSpawnPoints.Add(_spawnPoints[i]);
            }

            if (_activeSpawnPoints.Count > 0)
                return;
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child != null && child.gameObject.activeSelf)
                _activeSpawnPoints.Add(child);
        }
    }
}