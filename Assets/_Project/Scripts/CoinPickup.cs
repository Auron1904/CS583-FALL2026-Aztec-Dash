using UnityEngine;

public class CoinPickup : MonoBehaviour
{
    //for assigning sound FX
    [SerializeField] private AudioClip[] coinPickupSoundClips;
    
    public int coinValue = 1;

    private bool collected = false;

    void Update()
    {
        if (collected)
            return;

        BlessingManager blessings = BlessingManager.Instance;

        if (blessings == null)
            return;

        if (!blessings.IsGoldenMagnetActive)
            return;

        PlayerController player = blessings.Player;

        if (player == null || player.IsDead)
            return;

        Vector3 targetPosition = player.transform.position;

        float distance = Vector3.Distance(
            transform.position,
            targetPosition
        );

        if (distance <= blessings.magnetRadius)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                blessings.magnetSpeed * Time.deltaTime
            );

            if (Vector3.Distance(
                transform.position,
                targetPosition
            ) <= 0.5f)
            {
                CollectCoin();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        if (other.CompareTag("Player"))
        {
            PlayerController player =
                other.GetComponentInParent<PlayerController>();

            if (player != null && player.IsDead)
                return;

            CollectCoin();
        }
    }

    private void CollectCoin()
    {
        if (collected)
            return;

        collected = true;

        //play sound FX
        SoundFXManager.instance.PlayRandomSoundFXClip(coinPickupSoundClips, transform, .25f);

        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.AddCoins(coinValue);
        }

        Debug.Log("Coin collected! +" + coinValue);

        Destroy(gameObject);
    }
}