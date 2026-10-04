using System.Collections;
using UnityEngine;

public class PawnView : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float stepDuration = 0.25f;
    [SerializeField, Min(0f)] private float hopHeight = 0.4f;

    public IEnumerator AnimateTo(Vector3 targetPosition)
    {
        Vector3 startingPosition = transform.position;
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

            position.y +=
                Mathf.Sin(progress * Mathf.PI) * hopHeight;

            transform.position = position;

            yield return null;
        }

        transform.position = targetPosition;
    }
}