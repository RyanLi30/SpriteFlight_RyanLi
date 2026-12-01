/**************************************************************
 * This script is attached to each Obstacle prefab instance.
 * Its purpose is to give each obstacle a random size and speed.
 * This lesson creates the component; the next adds that behavior.
 *
 * Ryan Li
 * December 1, 2026 - v1.0
 **************************************************************/
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(PolygonCollider2D))]
public class ObstacleController : MonoBehaviour
{
}
