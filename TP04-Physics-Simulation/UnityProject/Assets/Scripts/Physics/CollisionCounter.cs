// =====================================================================================
//  CollisionCounter.cs
//  Responsibility: tiny component added to every object spawned by the experiments.
//  It registers the Rigidbody with the PerformanceMonitor (awake-body count) and counts
//  collision-enter events (collision events per second). Same cost for every variant, so
//  comparisons stay fair.
// =====================================================================================
using UnityEngine;

namespace TP4
{
    [RequireComponent(typeof(Rigidbody))]
    public class CollisionCounter : MonoBehaviour
    {
        private Rigidbody body;

        private void OnEnable()
        {
            body = GetComponent<Rigidbody>();
            PerformanceMonitor.Register(body);
        }

        private void OnDisable() => PerformanceMonitor.Unregister(body);

        private void OnCollisionEnter(Collision collision) => PerformanceMonitor.NotifyCollision();
    }
}
