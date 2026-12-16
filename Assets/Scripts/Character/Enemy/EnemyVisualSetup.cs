using UnityEngine;

public class EnemyVisualSetup : MonoBehaviour
{
    [SerializeField] private Color redTint = new Color(1f, 0.2f, 0.2f, 1f);

    private void Awake()
    {
        foreach (Renderer targetRenderer in GetComponentsInChildren<Renderer>())
        {
            Material[] materials = targetRenderer.materials;
            foreach (Material material in materials)
            {
                if (material == null) continue;
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", material.GetColor("_BaseColor") * redTint);
                if (material.HasProperty("_Color"))
                    material.SetColor("_Color", material.GetColor("_Color") * redTint);
            }
            targetRenderer.materials = materials;
        }
    }
}
