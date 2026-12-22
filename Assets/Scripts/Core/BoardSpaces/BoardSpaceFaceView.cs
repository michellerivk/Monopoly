using System;
using UnityEngine;

// Shows the one look that fits a space, such as a street or a corner. The looks are authored below this object.
public sealed class BoardSpaceFaceView : MonoBehaviour
{
    private BoardTileFace[] faces;
    private BoardTileFace shownFace;

    public void Initialize(BoardSpaceSO definition)
    {
        if (definition == null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        faces ??= GetComponentsInChildren<BoardTileFace>(true);
        shownFace = Array.Find(faces, face => face.Shows(definition.SpaceType));
        if (shownFace == null)
        {
            throw new InvalidOperationException($"{name} has no tile face for {definition.SpaceType}.");
        }

        foreach (BoardTileFace face in faces)
        {
            face.gameObject.SetActive(face == shownFace);
        }

        shownFace.Show(definition);
    }

    public void SetMortgaged(bool mortgaged)
    {
        if (shownFace != null)
        {
            shownFace.SetMortgaged(mortgaged);
        }
    }
}
