
using UnityEngine;

public class EnhancedMeshGenerator : MonoBehaviour
{
    [Header("Rendering")]
    public Material material;
    public int instanceCount = 100;
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("Player")]
    public float movementSpeed = 5f;
    public float gravity = 25f;

    [Header("Enemies")]
    public int enemyCount = 3;
    public float enemySpeed = 3f;
    public float enemyPatrolDistance = 5f;

    [Header("Fireball")]
    public float fireballSpeed = 15f;

    [Header("Extra Life Powerups")]
    public int extraLifeCount = 3;

    [Header("Obstacles")]
    public int normalObstacleCount = 6;
    public int instantKillObstacleCount = 3;

    [Header("End Goal")]
    [Range(-100f, 100f)]
    public float endGoalX = 45f;

    public Vector3 endGoalScale = new Vector3(2f, 3f, 1f);

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

    [Header("World Layout")]
    public float constantZPosition = 0f;
    public float minX = -50f;
    public float maxX = 50f;
    public float minY = -50f;
    public float maxY = 50f;

    [Header("Ground")]
    public float groundY = -20f;
    public float groundWidth = 200f;
    public float groundDepth = 200f;

    private BoxWorld world;
    private PlayerController player;
    private InstancedBoxRenderer boxRenderer;

    // TIMER
    private float gameTimer = 0f;

    // UI STYLE
    private GUIStyle hpStyle;
    private GUIStyle timerStyle;
    private GUIStyle gameOverStyle;
    private GUIStyle levelCompleteStyle;

    void Start()
    {
        SetupCamera();

        Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
        boxRenderer = new InstancedBoxRenderer(mesh, material);

        world = new BoxWorld(width, height, depth);

        Vector3 playerStart = new Vector3(
            0,
            10,
            constantZPosition
        );

        world.CreatePlayer(playerStart);

        world.CreateGround(
            new Vector3(0, groundY, constantZPosition),
            groundWidth,
            groundDepth
        );

        int randomBoxCount = Mathf.Max(
            0,
            instanceCount - 2 - enemyCount
        );

        world.SpawnRandomBoxes(
            randomBoxCount,
            new Vector2(minX, maxX),
            new Vector2(minY, maxY),
            constantZPosition
        );

        // SPAWN ENEMIES
        world.CreateEnemies(
            enemyCount,
            new Vector2(minX, maxX),
            groundY + 1f,
            constantZPosition,
            enemyPatrolDistance
        );

        // SPAWN OBSTACLES
        world.SpawnObstacles(
            normalObstacleCount,
            instantKillObstacleCount,
            new Vector2(minX, maxX),
            groundY + 1f,
            constantZPosition
        );

        // SPAWN EXTRA LIFE POWERUPS
        world.SpawnExtraLifePowerups(
            extraLifeCount,
            new Vector2(minX, maxX),
            groundY + 1f,
            constantZPosition
        );

        // SPAWN END GOAL
        world.SpawnEndGoal(
            new Vector3(
                endGoalX,
                groundY + endGoalScale.y * 0.5f - 1f,
                constantZPosition
            ),
            endGoalScale
        );

        player = new PlayerController(
            world,
            cameraFollow,
            playerStart,
            movementSpeed,
            gravity
        );
    }

    void Update()
    {
        if (player == null)
            return;

        if (player.CurrentHP > 0 && !player.IsLevelComplete)
            gameTimer += Time.deltaTime;

        if (player.CurrentHP > 0 && !player.IsLevelComplete)
        {
            world.MoveEnemies(Time.deltaTime, enemySpeed);
            world.MoveFireballs(Time.deltaTime, fireballSpeed);
            player.Tick(Time.deltaTime);
        }

        boxRenderer.Render(world.Matrices);
    }

    void OnGUI()
    {
        if (player == null)
            return;

        SetupUIStyles();

        GUI.Label(
            new Rect(20, 20, 250, 40),
            "HP: " + player.CurrentHP + "/" + player.MaxHP,
            hpStyle
        );

        int minutes = Mathf.FloorToInt(gameTimer / 60f);
        int seconds = Mathf.FloorToInt(gameTimer % 60f);

        GUI.Label(
            new Rect(20, 60, 250, 40),
            "TIME: " + minutes.ToString("00") + ":" +
            seconds.ToString("00"),
            timerStyle
        );

        if (player.CurrentHP <= 0)
        {
            GUI.Label(
                new Rect(
                    Screen.width / 2f - 200,
                    Screen.height / 2f - 50,
                    400,
                    100
                ),
                "GAME OVER",
                gameOverStyle
            );
        }
        else if (player.IsLevelComplete)
        {
            GUI.Label(
                new Rect(
                    Screen.width / 2f - 300,
                    Screen.height / 2f - 60,
                    600,
                    120
                ),
                "LEVEL COMPLETE!",
                levelCompleteStyle
            );
        }
    }

    // GUI TEXT STYLES
    private void SetupUIStyles()
    {
        if (hpStyle != null)
            return;

        hpStyle = new GUIStyle(GUI.skin.label);
        hpStyle.fontSize = 28;
        hpStyle.fontStyle = FontStyle.Bold;
        hpStyle.normal.textColor = Color.white;

        timerStyle = new GUIStyle(GUI.skin.label);
        timerStyle.fontSize = 22;
        timerStyle.fontStyle = FontStyle.Bold;
        timerStyle.normal.textColor = Color.white;

        gameOverStyle = new GUIStyle(GUI.skin.label);
        gameOverStyle.fontSize = 48;
        gameOverStyle.fontStyle = FontStyle.Bold;
        gameOverStyle.alignment = TextAnchor.MiddleCenter;
        gameOverStyle.normal.textColor = Color.red;

        levelCompleteStyle = new GUIStyle(GUI.skin.label);
        levelCompleteStyle.fontSize = 48;
        levelCompleteStyle.fontStyle = FontStyle.Bold;
        levelCompleteStyle.alignment = TextAnchor.MiddleCenter;
        levelCompleteStyle.normal.textColor = Color.green;
    }

    private void SetupCamera()
    {
        if (cameraFollow != null)
            return;

        Camera mainCamera = Camera.main;

        if (mainCamera != null)
        {
            cameraFollow =
                mainCamera.GetComponent<PlayerCameraFollow>();

            if (cameraFollow == null)
            {
                cameraFollow =
                    mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
            }
        }
        else
        {
            GameObject cameraObj = new GameObject("PlayerCamera");

            Camera cam = cameraObj.AddComponent<Camera>();

            cameraFollow =
                cameraObj.AddComponent<PlayerCameraFollow>();

            cam.tag = "MainCamera";
        }

        cameraFollow.offset = new Vector3(0, 0, -15);
        cameraFollow.smoothSpeed = 0.1f;
    }

    public void AddRandomBox()
    {
        world.AddRandomBox(
            new Vector2(minX, maxX),
            new Vector2(minY, maxY),
            constantZPosition
        );
    }
}
