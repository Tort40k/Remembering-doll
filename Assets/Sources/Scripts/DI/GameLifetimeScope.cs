using UnityEngine;
using VContainer;
using VContainer.Unity;

public class GameLifetimeScope : LifetimeScope
{
    [SerializeField] private string _helloText;

    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterInstance(_helloText);
        // builder.Register<CharacterController>(Lifetime.Singleton);

        builder.RegisterComponentInHierarchy<TestHello>();
        builder.RegisterComponentInHierarchy<EventBus>();
        builder.RegisterComponentInHierarchy<PlayertWeapon>();
        builder.RegisterComponentInHierarchy<WaveController>();
        
        builder.Register<InputSystem_Actions>(Lifetime.Singleton);

        
        builder.RegisterComponentInHierarchy<Character>()
            .As<IControllable>()
            .AsSelf();

        // builder.RegisterComponentInHierarchy<CharacterController>();
        builder.RegisterComponentInHierarchy<CharacterInputController>();

        builder.RegisterComponentInHierarchy<Resource>();

        builder.RegisterComponentInHierarchy<Damageable>()
            .As<IDamageable>()
            .AsSelf();

        builder.RegisterComponentInHierarchy<Healable>()
            .As<IHealable>()
            .AsSelf();

        builder.RegisterBuildCallback(container =>
        {
            foreach (var weapon in FindObjectsByType<PlayertWeapon>(FindObjectsSortMode.None))
            {
                container.Inject(weapon);
            }
                        // foreach(var controller in FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
            // {
            //     container.Inject(controller);
            // }
             
            foreach (var resource in FindObjectsByType<Resource>(FindObjectsSortMode.None))
            {
                container.Inject(resource);
            }

            foreach (var damageable in FindObjectsByType<Damageable>(FindObjectsSortMode.None))
            {
                container.Inject(damageable);
            }

            foreach (var healable in FindObjectsByType<Healable>(FindObjectsSortMode.None))
            {
                container.Inject(healable);
            }

            foreach (var bar in FindObjectsByType<ResourceBar>(FindObjectsSortMode.None))
            {
                container.Inject(bar);
            }

            foreach (var damageTest in FindObjectsByType<PlayerDamageTest>(FindObjectsSortMode.None))
            {
                container.Inject(damageTest);
            }

            foreach (var trap in FindObjectsByType<TrapDamageTest>(FindObjectsSortMode.None))
            {
                container.Inject(trap);
            }

            foreach (var healPickup in FindObjectsByType<HealPickup>(FindObjectsSortMode.None))
            {
                container.Inject(healPickup);
            }
            foreach (var enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                container.Inject(enemy);
            }
            foreach (var waveController in FindObjectsByType<WaveController>(FindObjectsSortMode.None))
            {
                container.Inject(waveController);
            }
        });
    }
}