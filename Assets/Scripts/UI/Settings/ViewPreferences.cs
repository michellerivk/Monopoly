using UnityEngine;

// What this player chose for the view, saved on this computer.
public static class ViewPreferences
{
    private const string CameraFollowsPawnsKey = "View.CameraFollowsPawns";

    public static bool CameraFollowsPawns
    {
        get => PlayerPrefs.GetInt(CameraFollowsPawnsKey, 1) != 0;
        set
        {
            PlayerPrefs.SetInt(CameraFollowsPawnsKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
