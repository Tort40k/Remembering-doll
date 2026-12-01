using TMPro;
using UnityEngine;
using VContainer;

public class Resource : MonoBehaviour
{
    [SerializeField] private string _resource = "Health";
    [SerializeField] private int _maxValue = 100;
    [SerializeField] private TextMeshProUGUI _resourceText;

    [Header("Enemy & Death")]
    [SerializeField] private bool _isEnemy = false;
    [SerializeField] private float _destroyDelay = 0f;

    [Header("Armor Regeneration")]
    [SerializeField] private bool _enableRegenForArmor = true;
    [SerializeField] private float _regenDelay = 3f;
    [SerializeField] private float _regenPerSecond = 15f;

    private int _currentValue;
    private EventBus _eventBus;
    private bool _isDead;

    private float _timeSinceLastDamage;
    private float _regenAccumulator;

    public string ResourceName => _resource;
    public int CurrentValue => _currentValue;
    public int MaxValue => _maxValue;
    public bool IsEnemy => _isEnemy;

    [Inject]
    public void Construct(EventBus eventBus)
    {
        _eventBus = eventBus;
        SetValue(_maxValue);

        Debug.Log($"{gameObject.name} -> Resource '{_resource}' injected, EventBus is null: {_eventBus == null}");
    }

    private void Update()
    {
        if (!CanRegenerate()) return;

        _timeSinceLastDamage += Time.deltaTime;
        if (_timeSinceLastDamage < _regenDelay) return;

        _regenAccumulator += _regenPerSecond * Time.deltaTime;
        if (_regenAccumulator >= 1f)
        {
            int pointsToAdd = Mathf.FloorToInt(_regenAccumulator);
            _regenAccumulator -= pointsToAdd;
            SetValue(_currentValue + pointsToAdd);
        }
    }

    public void Modify(int delta)
    {
        if (_isDead && _resource == "Health") return;

        if (delta < 0 && _resource == "Armor")
        {
            _timeSinceLastDamage = 0f;
            _regenAccumulator = 0f;
        }

        SetValue(_currentValue + delta);
    }

    private bool CanRegenerate()
    {
        return _enableRegenForArmor
               && _resource == "Armor"
               && !_isDead
               && _currentValue < _maxValue;
    }

    private void SetValue(int newValue)
    {
        _currentValue = Mathf.Clamp(newValue, 0, _maxValue);

        if (_resourceText != null)
            _resourceText.text = $"{_resource}: {_currentValue}/{_maxValue}";

        _eventBus?.Invoke(new ResourceChangedSignal(this, _resource, _currentValue, _maxValue));

        if (_resource == "Health" && _currentValue <= 0 && !_isDead)
        {
            _isDead = true;
            Death();
        }
        // else if (_resource == "Health")
        // {
        //     Debug.Log($"{gameObject.name} HP: {_currentValue}");
        // }
        // else if (_resource == "Armor")
        // {
        //     Debug.Log($"{gameObject.name} Armor: {_currentValue}");
        // }
    }

    private void Death()
    {
        Debug.Log($"{gameObject.name} погиб");

        if (!_isEnemy)
            return;

        Enemy enemyComponent = GetComponentInParent<Enemy>();
        GameObject enemyObject = enemyComponent != null ? enemyComponent.gameObject : gameObject;

        _eventBus?.Invoke(new EnemyDiedSignal(enemyObject));

        if (_destroyDelay > 0f)
            Destroy(enemyObject, _destroyDelay);
        else
            Destroy(enemyObject);
    }
}