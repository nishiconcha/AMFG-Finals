
using System.Collections.Generic;
using UnityEngine;

public class PlayerController
{
    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float speed;
    private readonly float gravity;

    private Vector3 position;
    private Vector3 velocity;
    private bool isGrounded;

    private readonly float jumpForce = 8f;
    private readonly float fallGravityMultiplier = 0.5f;

    // JUMP
    private readonly float jumpBufferDuration = 0.2f;
    private float jumpBufferTimer = 0f;

    // HP
    public int MaxHP { get; private set; } = 3;
    public int CurrentHP { get; private set; } = 3;

    private readonly float damageCooldown = 1f;
    private float damageTimer = 0f;
    private bool isGameOver = false;

    // FIREBALL
    private float facingDirection = 1f;
    private readonly float fireballCooldown = 0.4f;
    private float fireballTimer = 0f;

    // END GOAL
    public bool IsLevelComplete { get; private set; } = false;

    public PlayerController(
        BoxWorld world,
        PlayerCameraFollow cameraFollow,
        Vector3 startPosition,
        float speed,
        float gravity)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.gravity = gravity;

        position = startPosition;
    }

    public void Tick(float deltaTime)
    {
        if (isGameOver || IsLevelComplete)
            return;

        if (damageTimer > 0f)
            damageTimer -= deltaTime;

        if (fireballTimer > 0f)
            fireballTimer -= deltaTime;

        HandleJump(deltaTime);

        ApplyGravity(deltaTime);
        MoveHorizontal(deltaTime);

        if (isGameOver)
            return;

        MoveVertical(deltaTime);

        if (isGameOver)
            return;

        world.MovePlayer(position);

        cameraFollow?.SetPlayerPosition(position);

        // CHECK END GOAL
        if (world.HasPlayerReachedEndGoal(position))
        {
            IsLevelComplete = true;
            Debug.Log("LEVEL COMPLETE!");
            return;
        }

        HandleFireball();

        // COLLECT EXTRA LIFE
        CollectExtraLives();

        // CHECK ENEMY DAMAGE
        CheckEnemyDamage();
    }

    // JUMP
    private void HandleJump(float deltaTime)
    {
        // Remember the jump input briefly.
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferTimer = jumpBufferDuration;
        }
        else if (jumpBufferTimer > 0f)
        {
            jumpBufferTimer -= deltaTime;
        }

        if (isGrounded && jumpBufferTimer > 0f)
        {
            velocity.y = jumpForce;
            isGrounded = false;
            jumpBufferTimer = 0f;
        }
    }

    // GRAVITY
    private void ApplyGravity(float deltaTime)
    {
        if (isGrounded)
        {
            velocity.y = 0f;
        }
        else
        {
            float currentGravity = gravity;

            if (velocity.y < 0f)
                currentGravity *= fallGravityMultiplier;

            velocity.y -= currentGravity * deltaTime;
        }
    }

    // HORIZONTAL MOVEMENT (A AND D)
    private void MoveHorizontal(float deltaTime)
    {
        float input = 0f;

        if (Input.GetKey(KeyCode.A))
            input -= 1f;

        if (Input.GetKey(KeyCode.D))
            input += 1f;

        if (input < 0f)
            facingDirection = -1f;
        else if (input > 0f)
            facingDirection = 1f;

        float currentSpeed = isGrounded
            ? speed
            : speed * 0.5f;

        Vector3 target = position;
        target.x += input * currentSpeed * deltaTime;

        if (!IsBlocked(target))
            position.x = target.x;
    }

    // VERTICAL MOVEMENT
    private void MoveVertical(float deltaTime)
    {
        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        if (IsBlocked(target))
        {
            if (velocity.y < 0f)
                isGrounded = true;

            velocity.y = 0f;
        }
        else
        {
            position.y = target.y;
            isGrounded = false;
        }
    }

    // COLLISION CHECK
    private bool IsBlocked(Vector3 proposedPosition)
    {
        bool hasCollision = CollisionManager.Instance.CheckCollision(
            world.PlayerId,
            proposedPosition,
            out List<int> collidingIds,
            true
        );

        if (!hasCollision)
            return false;

        foreach (int id in collidingIds)
        {
            // EXTRA LIFE CAN BE COLLECTED BY TOUCHING IT
            if (world.IsExtraLifePowerup(id))
                continue;

            // END GOAL SHOULD NOT BLOCK MOVEMENT
            if (world.IsEndGoal(id))
                continue;

            // INSTANT-KILL OBSTACLE
            if (world.IsInstantKillObstacle(id))
            {
                TriggerGameOver();
                return true;
            }

            // OTHER SOLID OBJECTS BLOCK MOVEMENT
            return true;
        }

        return false;
    }

    // EXTRA LIFE
    private void CollectExtraLives()
    {
        int collected = world.CollectExtraLifePowerups(position);

        if (collected > 0)
        {
            CurrentHP += collected;
            MaxHP += collected;

            Debug.Log(
                "HP: " +
                CurrentHP + "/" + MaxHP
            );
        }
    }

    // FIREBALL ATTACK
    private void HandleFireball()
    {
        if (Input.GetKeyDown(KeyCode.F) && fireballTimer <= 0f)
        {
            Vector3 fireballPosition = position +
                Vector3.right * facingDirection * 0.8f;

            world.SpawnFireball(
                fireballPosition,
                facingDirection
            );

            fireballTimer = fireballCooldown;
        }
    }

    // ENEMY DAMAGE
    private void CheckEnemyDamage()
    {
        if (damageTimer > 0f)
            return;

        if (CollisionManager.Instance.CheckEnemyCollision(world.PlayerId))
            TakeDamage();
    }

    private void TakeDamage()
    {
        CurrentHP--;
        damageTimer = damageCooldown;

        Debug.Log("Player HP: " + CurrentHP + "/" + MaxHP);

        if (CurrentHP <= 0)
            TriggerGameOver();
    }

    // GAME OVER
    private void TriggerGameOver()
    {
        if (isGameOver)
            return;

        CurrentHP = 0;
        isGameOver = true;
    }
}
