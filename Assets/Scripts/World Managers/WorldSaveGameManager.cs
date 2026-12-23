using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.EventSystems;

public class WorldSaveGameManager : MonoBehaviour
{
    public static WorldSaveGameManager Instance;

    [SerializeField] int worldSceneIndex = 1;
    [SerializeField] GameObject playerPrefab;
    [SerializeField] Vector3 playerSpawnPosition;
    [SerializeField] float playerSpawnRotationY;
    [SerializeField] GameObject enemyPrefab;
    [SerializeField] string enemySpawnRegionName = "EnemySpawnRegion";
    [SerializeField, Min(0.5f)] float enemySpawnSpacing = 1.5f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    public IEnumerator LoadNewGame()
    {
        if (playerPrefab == null)
        {
            Debug.LogError("Cannot start the game: Player Prefab is not assigned on WorldSaveGameManager.", this);
            yield break;
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(worldSceneIndex);
        if (loadOperation == null)
        {
            Debug.LogError($"Cannot load world scene at build index {worldSceneIndex}.", this);
            yield break;
        }

        while (!loadOperation.isDone)
            yield return null;

        GameObject player = Instantiate(
            playerPrefab,
            playerSpawnPosition,
            Quaternion.Euler(0f, playerSpawnRotationY, 0f));
        if (player == null)
        {
            Debug.LogError("Player prefab instantiation failed.", this);
            yield break;
        }

        Debug.Log($"Spawned player '{player.name}' at {player.transform.position}.", player);

        if (!TrySpawnEnemy(out _))
            Debug.LogWarning($"Could not spawn the initial enemy. Check that '{enemySpawnRegionName}' exists and has free space.", this);
    }

    public bool TrySpawnEnemy(out GameObject spawnedEnemy)
    {
        spawnedEnemy = null;
        if (enemyPrefab == null)
        {
            Debug.LogWarning("Cannot spawn an enemy because Enemy Prefab is not assigned.", this);
            return false;
        }

        GameObject regionObject = GameObject.Find(enemySpawnRegionName);
        if (regionObject == null)
        {
            Debug.LogWarning($"Cannot spawn an enemy because '{enemySpawnRegionName}' was not found in the active scene.", this);
            return false;
        }

        Transform region = regionObject.transform;
        Vector3 scale = region.lossyScale;
        float halfWidth = Mathf.Max(0f, Mathf.Abs(scale.x) * 0.5f - enemySpawnSpacing * 0.5f);
        float halfDepth = Mathf.Max(0f, Mathf.Abs(scale.z) * 0.5f - enemySpawnSpacing * 0.5f);
        int maxColumn = Mathf.FloorToInt(halfWidth / enemySpawnSpacing);
        int maxRow = Mathf.FloorToInt(halfDepth / enemySpawnSpacing);
        Vector3 right = Vector3.ProjectOnPlane(region.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(region.forward, Vector3.up).normalized;
        if (right.sqrMagnitude < 0.01f) right = Vector3.right;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;

        int maxRing = maxColumn + maxRow;
        for (int ring = 0; ring <= maxRing; ring++)
        {
            for (int row = -ring; row <= ring; row++)
            {
                for (int column = -ring; column <= ring; column++)
                {
                    if (Mathf.Abs(row) + Mathf.Abs(column) != ring ||
                        Mathf.Abs(row) > maxRow || Mathf.Abs(column) > maxColumn)
                        continue;

                    Vector3 candidate = region.position + right * (column * enemySpawnSpacing) + forward * (row * enemySpawnSpacing);
                    if (!IsCharacterSpaceFree(candidate)) continue;

                    spawnedEnemy = Instantiate(enemyPrefab, candidate, Quaternion.LookRotation(forward, Vector3.up));
                    return spawnedEnemy != null;
                }
            }
        }

        Debug.LogWarning("Enemy spawn region has no free adjacent spawn slots.", this);
        return false;
    }

    private bool IsCharacterSpaceFree(Vector3 candidate)
    {
        float minimumSpacing = Mathf.Max(0.75f, enemySpawnSpacing * 0.9f);
        float minimumSpacingSquared = minimumSpacing * minimumSpacing;
        CharacterManager[] characters = FindObjectsByType<CharacterManager>(FindObjectsSortMode.None);
        foreach (CharacterManager character in characters)
        {
            if (character == null || !character.isActiveAndEnabled || character.isDead) continue;

            Vector3 offset = character.transform.position - candidate;
            offset.y = 0f;
            if (offset.sqrMagnitude < minimumSpacingSquared)
                return false;
        }

        return true;
    }

    public int GetWorldSceneIndex()
    {
        return worldSceneIndex;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        PlayerManager.ResetSessionExperienceProgressionModel();
        CharacterManager[] characters = FindObjectsByType<CharacterManager>(FindObjectsSortMode.None);
        foreach (CharacterManager character in characters)
            if (character != null) Destroy(character.gameObject);

        if (PlayerCamera.Instance != null) Destroy(PlayerCamera.Instance.gameObject);
        if (PlayerInputManager.Instance != null) Destroy(PlayerInputManager.Instance.gameObject);
        if (PlayerUIManager.Instance != null) Destroy(PlayerUIManager.Instance.gameObject);
        if (EventSystem.current != null) Destroy(EventSystem.current.gameObject);

        SceneManager.LoadScene(0);
    }
}
