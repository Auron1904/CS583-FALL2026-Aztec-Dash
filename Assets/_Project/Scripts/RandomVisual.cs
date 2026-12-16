using UnityEngine;

/// <summary>Shows one random model from the list each time the obstacle spawns.</summary>
public class RandomVisual : MonoBehaviour
{
    public GameObject[] variants;

    void Awake()
    {
        if (variants == null || variants.Length == 0)
            return;

        int pick = Random.Range(0, variants.Length);

        for (int i = 0; i < variants.Length; i++)
        {
            if (variants[i] != null)
                variants[i].SetActive(i == pick);
        }
    }
}