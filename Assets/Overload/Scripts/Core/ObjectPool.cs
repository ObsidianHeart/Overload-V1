using System;
using System.Collections.Generic;
using UnityEngine;

namespace Overload
{
    public class ObjectPool<T> where T : Component
    {
        private readonly Func<T> _create;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;
        private readonly Stack<T> _items;
        private readonly Transform _parent;

        public int CountInactive => _items.Count;

        public ObjectPool(Func<T> create, int prewarm = 0, Transform parent = null, Action<T> onGet = null,
            Action<T> onRelease = null)
        {
            _create = create;
            _onGet = onGet;
            _onRelease = onRelease;
            _parent = parent;
            _items = new Stack<T>(Mathf.Max(4, prewarm));

            for (int i = 0; i < prewarm; i++)
            {
                T item = _create();
                item.transform.SetParent(_parent, false);
                item.gameObject.SetActive(false);
                _items.Push(item);
            }
        }

        public T Get()
        {
            T item = _items.Count > 0 ? _items.Pop() : _create();
            if (_parent != null)
            {
                item.transform.SetParent(_parent, false);
            }
            item.gameObject.SetActive(true);
            _onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null)
            {
                return;
            }
            _onRelease?.Invoke(item);
            item.gameObject.SetActive(false);
            _items.Push(item);
        }
    }
}
