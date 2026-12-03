using System.Collections.Generic;
using UnityEngine;

public class BoxWorld
{
    public List<Matrix4x4> Matrices { get; } =
        new List<Matrix4x4>();

    public int PlayerId { get; private set; } = -1;

    private readonly float width;
    private readonly float height;
    private readonly float depth;

    private int playerMatrixIndex = -1;

    // END GOAL
    private int endGoalId = -1;
    private bool endGoalActive = false;

    // ENEMY
    private class EnemyData
    {
        public int id;
        public int matrixIndex;
        public Vector3 position;
        public float leftLimit;
        public float rightLimit;
        public float direction = 1f;
    }

    // FIREBALL
    private class FireballData
    {
        public int id;
        public int matrixIndex;
        public Vector3 position;
        public float direction;
        public float lifetime = 2.5f;
        public bool active = true;
    }

    // EXTRA LIFE
    private class ExtraLifeData
    {
        public int id;
        public int matrixIndex;
        public Vector3 position;
        public bool active = true;
    }

    private readonly List<EnemyData> enemies =
        new List<EnemyData>();

    private readonly List<FireballData> fireballs =
        new List<FireballData>();

    private readonly List<ExtraLifeData> extraLives =
        new List<ExtraLifeData>();

    // INSTANTKILL OBSTACLE
    private readonly List<int> instantKillObstacleIds =
        new List<int>();

    public BoxWorld(float width, float height, float depth)
    {
        this.width = width;
        this.height = height;
        this.depth = depth;
    }

    // PLAYER
    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddBox(
            position,
            Quaternion.identity,
            Vector3.one,
            ScaledSize(Vector3.one),
            true
        );

        playerMatrixIndex = Matrices.Count - 1;
    }

    // GROUND
    public void CreateGround(
        Vector3 position,
        float groundWidth,
        float groundDepth)
    {
        Vector3 scale = new Vector3(
            groundWidth,
            1f,
            groundDepth
        );

        AddBox(
            position,
            Quaternion.identity,
            scale,
            scale,
            false
        );
    }

    // RANDOM BOXES
    public void SpawnRandomBoxes(
        int count,
        Vector2 xRange,
        Vector2 yRange,
        float z)
    {
        for (int i = 0; i < count; i++)
        {
            AddRandomBox(xRange, yRange, z);
        }
    }

    public void AddRandomBox(
        Vector2 xRange,
        Vector2 yRange,
        float z)
    {
        Vector3 position = new Vector3(
            Random.Range(xRange.x, xRange.y),
            Random.Range(yRange.x, yRange.y),
            z
        );

        Quaternion rotation = Quaternion.Euler(
            0,
            0,
            Random.Range(0f, 360f)
        );

        Vector3 scale = new Vector3(
            Random.Range(0.5f, 3f),
            Random.Range(0.5f, 3f),
            Random.Range(0.5f, 3f)
        );

        AddBox(
            position,
            rotation,
            scale,
            ScaledSize(scale),
            false
        );
    }

    // NORMAL AND INSTANTKILL OBSTACLES
    public void SpawnObstacles(
        int normalCount,
        int instantKillCount,
        Vector2 xRange,
        float y,
        float z)
    {
        normalCount = Mathf.Max(0, normalCount);
        instantKillCount = Mathf.Max(0, instantKillCount);

        int totalCount = normalCount + instantKillCount;

        if (totalCount <= 0)
            return;

        int normalRemaining = normalCount;
        int instantRemaining = instantKillCount;

        for (int i = 0; i < totalCount; i++)
        {
            float x = Mathf.Lerp(
                xRange.x,
                xRange.y,
                (float)(i + 1) / (totalCount + 1)
            );

            bool isInstantKill =
                (i % 2 == 1 && instantRemaining > 0)
                || normalRemaining <= 0;

            if (isInstantKill)
                instantRemaining--;
            else
                normalRemaining--;

            Vector3 scale;
            Vector3 position;

            if (isInstantKill)
            {
                scale = new Vector3(0.7f, 1.4f, 1f);
                position = new Vector3(x, y + 0.2f, z);
            }
            else
            {
                scale = Vector3.one;
                position = new Vector3(x, y, z);
            }

            int id = AddBox(
                position,
                Quaternion.identity,
                scale,
                ScaledSize(scale),
                false
            );

            if (isInstantKill)
                instantKillObstacleIds.Add(id);
        }
    }

    public bool IsInstantKillObstacle(int id)
    {
        return instantKillObstacleIds.Contains(id);
    }

    // END GOAL
    public void SpawnEndGoal(Vector3 position, Vector3 scale)
    {
        if (endGoalActive)
            return;

        endGoalId = AddBox(
            position,
            Quaternion.identity,
            scale,
            ScaledSize(scale),
            false
        );

        endGoalActive = true;

        Debug.Log("End goal spawned!");
    }

    public bool IsEndGoal(int id)
    {
        return endGoalActive && id == endGoalId;
    }

    public bool HasPlayerReachedEndGoal(Vector3 playerPosition)
    {
        if (!endGoalActive)
            return false;

        CollisionManager.Instance.CheckCollision(
            PlayerId,
            playerPosition,
            out List<int> collidingIds,
            true
        );

        return collidingIds.Contains(endGoalId);
    }

    // ENEMIES
    public void CreateEnemies(
        int count,
        Vector2 xRange,
        float y,
        float z,
        float patrolDistance)
    {
        for (int i = 0; i < count; i++)
        {
            float x = count == 1
                ? (xRange.x + xRange.y) * 0.5f
                : Mathf.Lerp(
                    xRange.x,
                    xRange.y,
                    (float)i / (count - 1)
                );

            Vector3 position = new Vector3(x, y, z);

            int id = AddBox(
                position,
                Quaternion.identity,
                Vector3.one,
                ScaledSize(Vector3.one),
                false,
                true
            );

            enemies.Add(new EnemyData
            {
                id = id,
                matrixIndex = Matrices.Count - 1,
                position = position,
                leftLimit = Mathf.Max(
                    xRange.x,
                    x - patrolDistance
                ),
                rightLimit = Mathf.Min(
                    xRange.y,
                    x + patrolDistance
                ),
                direction = 1f
            });
        }
    }

    public void MoveEnemies(float deltaTime, float speed)
    {
        foreach (EnemyData enemy in enemies)
        {
            enemy.position.x +=
                enemy.direction * speed * deltaTime;

            if (enemy.position.x >= enemy.rightLimit)
            {
                enemy.position.x = enemy.rightLimit;
                enemy.direction = -1f;
            }
            else if (enemy.position.x <= enemy.leftLimit)
            {
                enemy.position.x = enemy.leftLimit;
                enemy.direction = 1f;
            }

            Matrix4x4 matrix = Matrix4x4.TRS(
                enemy.position,
                Quaternion.identity,
                Vector3.one
            );

            Matrices[enemy.matrixIndex] = matrix;

            CollisionManager.Instance.UpdateCollider(
                enemy.id,
                enemy.position,
                ScaledSize(Vector3.one)
            );

            CollisionManager.Instance.UpdateMatrix(
                enemy.id,
                matrix
            );
        }
    }

    // FIREBALLS
    public void SpawnFireball(
        Vector3 position,
        float direction)
    {
        Vector3 scale = Vector3.one * 0.4f;

        int id = AddBox(
            position,
            Quaternion.identity,
            scale,
            ScaledSize(scale),
            false
        );

        fireballs.Add(new FireballData
        {
            id = id,
            matrixIndex = Matrices.Count - 1,
            position = position,
            direction = direction >= 0f ? 1f : -1f
        });
    }

    public void MoveFireballs(float deltaTime, float speed)
    {
        foreach (FireballData fireball in fireballs)
        {
            if (!fireball.active)
                continue;

            fireball.lifetime -= deltaTime;

            if (fireball.lifetime <= 0f)
            {
                DeactivateFireball(fireball);
                continue;
            }

            Vector3 nextPosition = fireball.position;
            nextPosition.x +=
                fireball.direction * speed * deltaTime;

            CollisionManager.Instance.CheckCollision(
                fireball.id,
                nextPosition,
                out List<int> collidingIds
            );

            bool hitEnemy = false;

            for (int i = 0; i < collidingIds.Count; i++)
            {
                int hitId = collidingIds[i];

                for (int j = 0; j < enemies.Count; j++)
                {
                    if (enemies[j].id == hitId)
                    {
                        DestroyEnemy(j);
                        hitEnemy = true;
                        break;
                    }
                }

                if (hitEnemy)
                    break;
            }

            if (hitEnemy)
            {
                DeactivateFireball(fireball);
                continue;
            }

            fireball.position = nextPosition;

            Matrix4x4 matrix = Matrix4x4.TRS(
                fireball.position,
                Quaternion.identity,
                Vector3.one * 0.4f
            );

            Matrices[fireball.matrixIndex] = matrix;

            CollisionManager.Instance.UpdateCollider(
                fireball.id,
                fireball.position,
                ScaledSize(Vector3.one * 0.4f)
            );

            CollisionManager.Instance.UpdateMatrix(
                fireball.id,
                matrix
            );
        }
    }

    private void DestroyEnemy(int index)
    {
        EnemyData enemy = enemies[index];

        Matrices[enemy.matrixIndex] = Matrix4x4.TRS(
            enemy.position,
            Quaternion.identity,
            Vector3.zero
        );

        CollisionManager.Instance.RemoveCollider(enemy.id);

        enemies.RemoveAt(index);

        Debug.Log("Enemy defeated!");
    }

    private void DeactivateFireball(FireballData fireball)
    {
        if (!fireball.active)
            return;

        fireball.active = false;

        Matrices[fireball.matrixIndex] = Matrix4x4.TRS(
            fireball.position,
            Quaternion.identity,
            Vector3.zero
        );

        CollisionManager.Instance.RemoveCollider(fireball.id);
    }

    // EXTRA LIFE
    public void SpawnExtraLifePowerups(
        int count,
        Vector2 xRange,
        float y,
        float z)
    {
        if (count <= 0)
            return;

        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Lerp(
                xRange.x,
                xRange.y,
                (float)(i + 1) / (count + 1)
            );

            Vector3 position = new Vector3(x, y, z);
            Vector3 scale = Vector3.one * 0.7f;

            int id = AddBox(
                position,
                Quaternion.identity,
                scale,
                ScaledSize(scale),
                false
            );

            extraLives.Add(new ExtraLifeData
            {
                id = id,
                matrixIndex = Matrices.Count - 1,
                position = position
            });
        }
    }

    public int CollectExtraLifePowerups(Vector3 playerPosition)
    {
        int collected = 0;

        CollisionManager.Instance.CheckCollision(
            PlayerId,
            playerPosition,
            out List<int> collidingIds,
            true
        );

        for (int i = 0; i < extraLives.Count; i++)
        {
            ExtraLifeData powerup = extraLives[i];

            if (!powerup.active)
                continue;

            if (collidingIds.Contains(powerup.id))
            {
                powerup.active = false;

                Matrices[powerup.matrixIndex] = Matrix4x4.TRS(
                    powerup.position,
                    Quaternion.identity,
                    Vector3.zero
                );

                CollisionManager.Instance.RemoveCollider(
                    powerup.id
                );

                collected++;

                Debug.Log("Extra life collected!");
            }
        }

        return collected;
    }

    public bool IsExtraLifePowerup(int id)
    {
        foreach (ExtraLifeData powerup in extraLives)
        {
            if (powerup.active && powerup.id == id)
                return true;
        }

        return false;
    }

    // enemy destroy when touched by player
    public int DestroyEnemiesTouchingPlayer(Vector3 playerPosition)
    {
        CollisionManager.Instance.CheckCollision(
            PlayerId,
            playerPosition,
            out List<int> collidingIds,
            false
        );

        int defeated = 0;

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            bool touching = false;

            for (int j = 0; j < collidingIds.Count; j++)
            {
                if (collidingIds[j] == enemies[i].id)
                {
                    touching = true;
                    break;
                }
            }

            if (touching)
            {
                DestroyEnemy(i);
                defeated++;
            }
        }

        return defeated;
    }

    // player move
    public void MovePlayer(Vector3 position)
    {
        Matrix4x4 matrix = Matrix4x4.TRS(
            position,
            Quaternion.identity,
            Vector3.one
        );

        Matrices[playerMatrixIndex] = matrix;

        CollisionManager.Instance.UpdateCollider(
            PlayerId,
            position,
            ScaledSize(Vector3.one)
        );

        CollisionManager.Instance.UpdateMatrix(
            PlayerId,
            matrix
        );
    }

    // colliderr size
    private Vector3 ScaledSize(Vector3 scale)
    {
        return new Vector3(
            width * scale.x,
            height * scale.y,
            depth * scale.z
        );
    }

    // add box
    private int AddBox(
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        Vector3 colliderSize,
        bool isPlayer,
        bool isEnemy = false)
    {
        int id = CollisionManager.Instance.RegisterCollider(
            position,
            colliderSize,
            isPlayer,
            isEnemy
        );

        Matrix4x4 matrix = Matrix4x4.TRS(
            position,
            rotation,
            scale
        );

        Matrices.Add(matrix);

        CollisionManager.Instance.UpdateMatrix(id, matrix);

        return id;
    }
}