using System.Collections;
using UnityEngine;

public class PawnView : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float stepDuration = 0.25f;
    [SerializeField, Min(0f)] private float hopHeight = 0.4f;

    private Vector3? fullSize;

    // Asked for before Awake as well, when a match is set up.
    private Vector3 FullSize => fullSize ??= transform.localScale;

    public void Place(Vector3 position, float size)
    {
        transform.localScale = FullSize * size;
        transform.position = position;
    }

    public IEnumerator AnimateTo(Vector3 targetPosition, float targetSize, bool hops)
    {
        Vector3 startingPosition = transform.position;
        Vector3 startingScale = transform.localScale;
        Vector3 targetScale = FullSize * targetSize;
        float elapsedTime = 0f;

        while (elapsedTime < stepDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsedTime / stepDuration);

            float smoothProgress =
                progress * progress * (3f - 2f * progress);

            Vector3 position = Vector3.Lerp(
                startingPosition,
                targetPosition,
                smoothProgress);

            if (hops)
            {
                position.y +=
                    Mathf.Sin(progress * Mathf.PI) * hopHeight;
            }

            transform.position = position;
            transform.localScale = Vector3.Lerp(startingScale, targetScale, smoothProgress);

            yield return null;
        }

        Place(targetPosition, targetSize);
    }
}
