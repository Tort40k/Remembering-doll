using System;
using System.Collections.Generic;
using UnityEngine;

public class ComponentPool<T> where T : Component
{
    private readonly T _prefab;
    private readonly Transform _parent;
    private readonly Queue<T> _available = new Queue<T>();

    public ComponentPool(T prefab, int initialSize, Transform parent = null)
    {
        _prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
        _parent = parent;

        for (int i = 0; i < Mathf.Max(0, initialSize); i++)
        {
            T instance = CreateNew(activeByDefault: false);
            _available.Enqueue(instance);
        }
    }

    public T Get(Vector3 position, Quaternion rotation)
    {
        T item = _available.Count > 0
            ? _available.Dequeue()
            : CreateNew(activeByDefault: false);

        Transform itemTransform = item.transform;
        itemTransform.SetPositionAndRotation(position, rotation);
        item.gameObject.SetActive(true);

        if (item is IPoolable poolable)
            poolable.OnSpawned();

        return item;
    }

    public void Return(T item)
    {
        if (item == null)
            return;

        if (item is IPoolable poolable)
            poolable.OnDespawned();

        item.gameObject.SetActive(false);

        if (_parent != null && item.transform.parent != _parent)
            item.transform.SetParent(_parent);

        _available.Enqueue(item);
    }

    private T CreateNew(bool activeByDefault)
    {
        T instance = UnityEngine.Object.Instantiate(_prefab, _parent);
        instance.gameObject.SetActive(activeByDefault);
        return instance;
    }
}