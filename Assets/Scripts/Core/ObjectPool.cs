using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Keyed object pool: avoids Instantiate/Destroy during a run (no GC spikes).
    /// </summary>
    public class ObjectPool : MonoBehaviour
    {
        private readonly Dictionary<string, Stack<PooledObject>> _free = new Dictionary<string, Stack<PooledObject>>();

        public int CreatedCount { get; private set; }

        public PooledObject Get(string key, Func<GameObject> factory, Transform parent)
        {
            Stack<PooledObject> stack;
            PooledObject obj = null;
            if (_free.TryGetValue(key, out stack))
            {
                while (stack.Count > 0 && obj == null) obj = stack.Pop();
            }
            if (obj == null)
            {
                var go = factory();
                if (go == null) return null;
                obj = go.GetComponent<PooledObject>();
                if (obj == null) obj = go.AddComponent<PooledObject>();
                obj.poolKey = key;
                obj.owner = this;
                CreatedCount++;
            }
            obj.inPool = false;
            obj.transform.SetParent(parent, false);
            obj.gameObject.SetActive(true);
            return obj;
        }

        public void Release(PooledObject obj)
        {
            if (obj == null || obj.inPool) return;
            obj.inPool = true;
            obj.gameObject.SetActive(false);
            obj.transform.SetParent(transform, false);
            Stack<PooledObject> stack;
            if (!_free.TryGetValue(obj.poolKey, out stack))
            {
                stack = new Stack<PooledObject>();
                _free[obj.poolKey] = stack;
            }
            stack.Push(obj);
        }

        /// <summary>Pre-instantiates objects so the first seconds of a run do not stutter.</summary>
        public void Prewarm(string key, Func<GameObject> factory, int count)
        {
            var tmp = new List<PooledObject>();
            for (int i = 0; i < count; i++)
            {
                var o = Get(key, factory, transform);
                if (o != null) tmp.Add(o);
            }
            foreach (var o in tmp) Release(o);
        }
    }
}
