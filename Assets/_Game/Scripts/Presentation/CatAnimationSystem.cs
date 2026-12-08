using System.Collections.Generic;
using UnityEngine;

namespace PB.Presentation
{
    /// <summary>Single ticker for all cat animation. No per-cat Update(), no Animator components.</summary>
    public sealed class CatAnimationSystem : MonoBehaviour
    {
        readonly List<CatView> cats = new List<CatView>(80);

        public void Register(CatView v) { if (!cats.Contains(v)) cats.Add(v); }
        public void Unregister(CatView v) { cats.Remove(v); }
        public int Count => cats.Count;

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < cats.Count; i++)
                if (cats[i] != null && cats[i].Anim != null) cats[i].Anim.Tick(dt);
        }
    }
}
