using System.Threading.Tasks;
using UnityEngine;

public static class OnlineRoomLoader
{
    private const string SceneName = "OnlineRoom";

    public static async Task<NetworkGameSession> GetOrLoadAsync()
    {
        NetworkGameSession current = Object.FindAnyObjectByType<NetworkGameSession>();
        return current != null ? current : await PersistentSceneObject.LoadAsync<NetworkGameSession>(SceneName);
    }
}
