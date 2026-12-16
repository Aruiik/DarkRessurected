using UnityEngine;

public class EnemyHealthBar : MonoBehaviour
{
    [SerializeField] private float width = 0.9f;
    [SerializeField] private float height = 0.09f;
    [SerializeField] private float heightAboveCharacter = 0.25f;

    private EnemyManager enemy;
    private EnemyStatsManager stats;
    private Transform barRoot;
    private Transform fill;
    private Camera targetCamera;
    private Material fillMaterial;

    private void Awake()
    {
        enemy = GetComponent<EnemyManager>();
        stats = GetComponent<EnemyStatsManager>();
        targetCamera = Camera.main;
        CreateBar();
    }

    private void LateUpdate()
    {
        if (barRoot == null || enemy == null || stats == null) return;

        float characterHeight = enemy.characterController != null ? enemy.characterController.height : 1.8f;
        barRoot.position = transform.position + Vector3.up * (characterHeight + heightAboveCharacter);
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera != null)
            barRoot.rotation = Quaternion.LookRotation(targetCamera.transform.position - barRoot.position, Vector3.up);

        float healthRatio = stats.MaxHealth > 0 ? (float)stats.CurrentHealth / stats.MaxHealth : 0f;
        fill.localScale = new Vector3(width * healthRatio, height * 0.65f, height * 0.35f);
        fill.localPosition = new Vector3((-width + width * healthRatio) * 0.5f, 0f, height * 0.6f);
        Color fillColor = Color.Lerp(new Color(0.75f, 0.04f, 0.025f), new Color(0.12f, 0.9f, 0.18f), healthRatio);
        fillMaterial.color = fillColor;
        if (fillMaterial.HasProperty("_BaseColor"))
            fillMaterial.SetColor("_BaseColor", fillColor);
        barRoot.gameObject.SetActive(!enemy.isDead);
    }

    private void CreateBar()
    {
        barRoot = new GameObject("Enemy HP Bar").transform;
        barRoot.SetParent(transform, true);

        Transform background = CreateSegment("Background", barRoot, width, height, new Color(0.06f, 0.06f, 0.06f, 0.95f));
        background.localPosition = Vector3.zero;
        fill = CreateSegment("Fill", barRoot, width, height * 0.65f, Color.green);
        fill.localPosition = new Vector3(0f, 0f, height * 0.6f);
        fillMaterial = fill.GetComponent<Renderer>().material;
    }

    private static Transform CreateSegment(string segmentName, Transform parent, float segmentWidth, float segmentHeight, Color color)
    {
        GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
        segment.name = segmentName;
        segment.transform.SetParent(parent, false);
        segment.transform.localScale = new Vector3(segmentWidth, segmentHeight, segmentHeight * 0.35f);

        Collider segmentCollider = segment.GetComponent<Collider>();
        if (segmentCollider != null) Destroy(segmentCollider);

        Renderer segmentRenderer = segment.GetComponent<Renderer>();
        Material material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        segmentRenderer.material = material;
        return segment.transform;
    }
}
