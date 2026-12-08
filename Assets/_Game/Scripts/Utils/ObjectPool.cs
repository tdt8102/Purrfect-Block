using System;
using System.Collections.Generic;

namespace PB.Utils
{
    /// <summary>Minimal object pool. Gameplay code never calls Instantiate/Destroy in the loop; it Gets and Releases.</summary>
    public sealed class ObjectPool<T> where T : class
    {
        readonly Stack<T> free = new Stack<T>();
        readonly Func<T> create;
        readonly Action<T> onGet;
        readonly Action<T> onRelease;

        public int CountCreated { get; private set; }
        public int CountFree => free.Count;

        public ObjectPool(Func<T> create, Action<T> onGet = null, Action<T> onRelease = null)
        {
            this.create = create; this.onGet = onGet; this.onRelease = onRelease;
        }

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++) { var t = create(); CountCreated++; onRelease?.Invoke(t); free.Push(t); }
        }

        public T Get()
        {
            T t;
            if (free.Count > 0) t = free.Pop(); else { t = create(); CountCreated++; }
            onGet?.Invoke(t);
            return t;
        }

        public void Release(T t) { onRelease?.Invoke(t); free.Push(t); }
    }
}
