using System;
using System.Collections;
using GameFeedback;
using UnityEngine;

public class PawnView : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float stepDuration = 0.25f;
    [SerializeField, Min(0f)] private float hopHeight = 0.4f;
    [Tooltip("The landing sound starts this much before the pawn touches the space, because it needs that long to reach the speakers.")]
    [SerializeField, Range(0f, 0.2f)] private float soundLead = 0.045f;

    private Vector3? fullSize;

    // Asked for before Awake as well, when a match is set up.
    private Vector3 FullSize => fullSize ??= transform.localScale;

    // The moment to start the sound of a landing, so that it is heard when the pawn touches the space.
    public event Action LandingSoundDue;

    // A hop has reached its space.
    public event Action TouchedDown;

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
        float touchDownTime = stepDuration * HopMotion.TouchDown;
        float elapsedTime = 0f;

        while (elapsedTime < stepDuration)
        {
            float previousTime = elapsedTime;
            elapsedTime += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsedTime / stepDuration);

            float smoothProgress = hops
                ? HopMotion.DistanceAt(progress)
                : progress * progress * (3f - 2f * progress);

            Vector3 position = Vector3.Lerp(
                startingPosition,
                targetPosition,
                smoothProgress);
            Vector3 scale = Vector3.Lerp(startingScale, targetScale, smoothProgress);

            if (hops)
            {
                position.y += HopMotion.HeightAt(progress) * hopHeight;
                scale = Shape(scale, HopMotion.TallnessAt(progress));
            }

            transform.position = position;
            transform.localScale = scale;

            if (hops && Passes(touchDownTime - soundLead, previousTime, elapsedTime)) LandingSoundDue?.Invoke();
            if (hops && Passes(touchDownTime, previousTime, elapsedTime)) TouchedDown?.Invoke();

            yield return null;
        }

        Place(targetPosition, targetSize);
    }

    private static bool Passes(float moment, float previousTime, float time) => previousTime < moment && time >= moment;

    // A pawn that gets flatter also gets wider.
    private static Vector3 Shape(Vector3 scale, float tallness)
    {
        float width = 1f / Mathf.Sqrt(tallness);
        return new Vector3(scale.x * width, scale.y * tallness, scale.z * width);
    }
}
