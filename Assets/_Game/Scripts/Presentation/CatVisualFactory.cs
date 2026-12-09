using System.Collections.Generic;
using PB.Utils;
using UnityEngine;

namespace PB.Presentation
{
    /// <summary>Creates and pools CatViews per shape. Gameplay never Instantiate/Destroy; it Gets and Releases.</summary>
    public sealed class CatVisualFactory
    {
        readonly CatCatalog catalog;
        readonly Transform parent;
        readonly CatAnimationSystem system;
        readonly Dictionary<string, ObjectPool<CatView>> pools = new Dictionary<string, ObjectPool<CatView>>();
        ulong seedCounter = 1000;
        bool warmedUp;
        /// <summary>Views instantiated after Prewarm finished (should be 0 in a healthy session; each one is a gameplay-time Instantiate).</summary>
        public int RuntimeCreates { get; private set; }
        public void MarkWarmedUp() { warmedUp = true; }

        public CatVisualFactory(CatCatalog catalog, Transform parent, CatAnimationSystem system)
        {
            this.catalog = catalog; this.parent = parent; this.system = system;
        }

        ObjectPool<CatView> PoolFor(string shapeId)
        {
            if (pools.TryGetValue(shapeId, out var p)) return p;
            if (!catalog.TryGetPrefab(shapeId, out var prefab)) throw new System.InvalidOperationException("No cat prefab for " + shapeId);
            p = new ObjectPool<CatView>(
                () => { if (warmedUp) { RuntimeCreates++; Debug.LogWarning("[pool] runtime Instantiate for " + shapeId + ": prewarm too small"); } return Object.Instantiate(prefab, parent).GetComponent<CatView>(); },
                v => { v.gameObject.SetActive(true); system.Register(v); },
                v => { system.Unregister(v); v.gameObject.SetActive(false); });
            pools[shapeId] = p;
            return p;
        }

        public void Prewarm(string shapeId, int count) => PoolFor(shapeId).Prewarm(count);

        public CatView Get(string shapeId, int styleIndex)
        {
            var v = PoolFor(shapeId).Get();
            v.Init(catalog.VisualSet, styleIndex, seedCounter++);
            return v;
        }

        public void Release(CatView v) => PoolFor(v.ShapeId).Release(v);
    }
}
