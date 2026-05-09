using System.Collections.Generic;

namespace QCore.Math.Internal
{
    /// <summary>
    /// Bounded LRU cache used to memoize <see cref="TycoonNumber.Parse(string)"/>.
    /// Tycoon games tend to parse the same canonical strings repeatedly
    /// (offline progress, save/load), so caching the last few hundred
    /// inputs is a meaningful win.
    /// </summary>
    /// <remarks>
    /// Single-thread access only. If multi-thread parse becomes a need,
    /// wrap external calls in a lock or switch to per-thread caches.
    /// </remarks>
    internal sealed class LruCache<TKey, TValue>
    {
        private readonly int _capacity;
        private readonly Dictionary<TKey, LinkedListNode<KeyValuePair<TKey, TValue>>> _map;
        private readonly LinkedList<KeyValuePair<TKey, TValue>> _order;

        public LruCache(int capacity)
        {
            _capacity = capacity;
            _map = new Dictionary<TKey, LinkedListNode<KeyValuePair<TKey, TValue>>>(capacity);
            _order = new LinkedList<KeyValuePair<TKey, TValue>>();
        }

        public bool TryGet(TKey key, out TValue value)
        {
            if (_map.TryGetValue(key, out var node))
            {
                _order.Remove(node);
                _order.AddLast(node);
                value = node.Value.Value;
                return true;
            }
            value = default;
            return false;
        }

        public void Add(TKey key, TValue value)
        {
            if (_map.TryGetValue(key, out var existing))
            {
                _order.Remove(existing);
                var newNode = _order.AddLast(new KeyValuePair<TKey, TValue>(key, value));
                _map[key] = newNode;
                return;
            }

            if (_map.Count >= _capacity)
            {
                var oldest = _order.First;
                _order.RemoveFirst();
                _map.Remove(oldest.Value.Key);
            }

            var node = _order.AddLast(new KeyValuePair<TKey, TValue>(key, value));
            _map[key] = node;
        }

        public int Count => _map.Count;

        public void Clear()
        {
            _map.Clear();
            _order.Clear();
        }
    }
}
