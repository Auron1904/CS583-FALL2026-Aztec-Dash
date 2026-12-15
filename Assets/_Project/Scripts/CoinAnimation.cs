using UnityEngine;

public class CoinAnimation : MonoBehaviour
{
    public float rotationSpeed = 120f;
    public float floatSpeed = 2f;
    public float floatHeight = 0.15f;

    private Vector3 startPosition;
    private bool beingAttracted = false;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        // Rotate the coin normally
        transform.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.World
        );

        BlessingManager blessings = BlessingManager.Instance;

        if (blessings != null &&
            blessings.IsGoldenMagnetActive &&
            blessings.Player != null &&
            !blessings.Player.IsDead)
        {
            float distance = Vector3.Distance(
                transform.position,
                blessings.Player.transform.position
            );

            if (distance <= blessings.magnetRadius)
            {
                beingAttracted = true;

                // Allow CoinPickup to control movement
                return;
            }
        }

        // Resume floating from the current position
        // when the magnet stops attracting the coin
        if (beingAttracted)
        {
            startPosition = transform.position;
            beingAttracted = false;
        }

        // Normal floating animation
        float newY = startPosition.y +
            Mathf.Sin(Time.time * floatSpeed) * floatHeight;

        transform.position = new Vector3(
            startPosition.x,
            newY,
            startPosition.z
        );
    }
}