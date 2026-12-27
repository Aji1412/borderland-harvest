using System.Collections.Generic;
using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Lightweight generic ObjectPool for zero-GC particles & floating UI icons.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _inactive = new Stack<T>(16);

        public ObjectPool(T prefab, Transform parent, int prewarmCount = 0)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < prewarmCount; i++)
            {
                var inst = Object.Instantiate(_prefab, _parent);
                inst.gameObject.SetActive(false);
                _inactive.Push(inst);
            }
        }

        public T Get()
        {
            T item = _inactive.Count > 0 ? _inactive.Pop() : Object.Instantiate(_prefab, _parent);
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            _inactive.Push(item);
        }
    }
}
