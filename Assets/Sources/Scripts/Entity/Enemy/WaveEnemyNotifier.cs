using UnityEngine;
using VContainer;

public class WaveEnemyNotifier : MonoBehaviour
{
    private EventBus _eventBus;
    private bool _sent;

    [Inject]
    public void Construct(EventBus eventBus)
    {
        _eventBus = eventBus;
        _sent = false;
    }

    public void NotifyDeath()
    {
        if (_sent)
            return;

        _sent = true;
        _eventBus?.Invoke(new EnemyDiedSignal(gameObject));
    }

    private void OnDestroy()
    {
        NotifyDeath();
    }
}