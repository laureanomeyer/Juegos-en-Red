public interface ISaveService
{
    SaveData Load();
    void Save(SaveData data);
    void SaveNickname(string nickname);
    void SaveLastRoom(string roomName);
    string GetOrCreateUserId();
}
