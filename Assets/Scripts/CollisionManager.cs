
using System.Collections.Generic;
using UnityEngine;

public class AABBBounds
{
    public Vector3 Center { get; private set; }
    public Vector3 Size { get; private set; }
    public Vector3 Extents { get; private set; }
    public Vector3 Min { get; private set; }
    public Vector3 Max { get; private set; }
    public int ID { get; private set; }
    public bool IsPlayer { get; private set; }
    public bool IsEnemy { get; private set; }
    public Matrix4x4 Matrix { get; set; }

    public AABBBounds(Vector3 center, Vector3 size, int id,
        bool isPlayer = false, bool isEnemy = false)
    {
        ID = id;
        IsPlayer = isPlayer;
        IsEnemy = isEnemy;
        UpdateBounds(center, size);
    }

    public void UpdateBounds(Vector3 center, Vector3 size)
    {
        Center = center;
        Size = size;
        Extents = size * 0.5f;
        Min = center - Extents;
        Max = center + Extents;
    }

    public bool Intersects(AABBBounds other)
    {
        return !(Max.x < other.Min.x || Min.x > other.Max.x ||
                 Max.y < other.Min.y || Min.y > other.Max.y ||
                 Max.z < other.Min.z || Min.z > other.Max.z);
    }
}

public class CollisionManager : MonoBehaviour
{
    private static CollisionManager _instance;

    public static CollisionManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("CollisionManager");
                _instance = go.AddComponent<CollisionManager>();
                DontDestroyOnLoad(go);
            }

            return _instance;
        }
    }

    private readonly Dictionary<int, AABBBounds> _colliders =
        new Dictionary<int, AABBBounds>();

    private int nextID = 0;

    public int RegisterCollider(Vector3 center, Vector3 size,
        bool isPlayer = false, bool isEnemy = false)
    {
        int id = nextID++;

        _colliders[id] = new AABBBounds(
            center, size, id, isPlayer, isEnemy
        );

        return id;
    }

    public void UpdateCollider(int id, Vector3 center, Vector3 size)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
            bounds.UpdateBounds(center, size);
    }

    public void RemoveCollider(int id)
    {
        _colliders.Remove(id);
    }

    public void UpdateMatrix(int id, Matrix4x4 matrix)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
            bounds.Matrix = matrix;
    }

    public bool CheckCollision(
        int id,
        Vector3 newCenter,
        out List<int> collidingIds,
        bool ignoreEnemies = false)
    {
        collidingIds = new List<int>();

        if (!_colliders.TryGetValue(id, out AABBBounds current))
            return false;

        AABBBounds temp = new AABBBounds(
            newCenter, current.Size, -1
        );

        foreach (var kvp in _colliders)
        {
            if (kvp.Key == id)
                continue;

            if (ignoreEnemies && kvp.Value.IsEnemy)
                continue;

            if (temp.Intersects(kvp.Value))
                collidingIds.Add(kvp.Key);
        }

        return collidingIds.Count > 0;
    }

    public bool CheckEnemyCollision(int playerId)
    {
        if (!_colliders.TryGetValue(playerId, out AABBBounds player))
            return false;

        foreach (var kvp in _colliders)
        {
            if (!kvp.Value.IsEnemy)
                continue;

            if (player.Intersects(kvp.Value))
                return true;
        }

        return false;
    }

    public Matrix4x4 GetMatrix(int id)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
            return bounds.Matrix;

        return Matrix4x4.identity;
    }
}
