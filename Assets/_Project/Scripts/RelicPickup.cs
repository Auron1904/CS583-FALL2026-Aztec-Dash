
using UnityEngine;

public class RelicPickup : MonoBehaviour
{
    public float rotationSpeed = 90f;

    private bool collected = false;

    void Update()
    {
        transform.Rotate(
            0f,
            rotationSpeed * Time.deltaTime,
            0f
        );
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        PlayerEffects effects =
            other.GetComponentInParent<PlayerEffects>();

        if (effects != null)
        {
            collected = true;

            effects.ApplyRandomEffect();

            Destroy(gameObject);
        }
    }
}
