using System.Collections.Generic;
using UnityEngine.Localization.Settings;

public static class Loc
{
    public const string Table = "Ui";

    public static string Get(string key, params object[] args)
    {
        var db = LocalizationSettings.StringDatabase;

        if (args == null || args.Length == 0)
            return db.GetLocalizedString(Table, key);

        return db.GetLocalizedString(Table, key, (IList<object>)args);
    }

    public static string GetOrRaw(string keyOrText)
    {
        if (string.IsNullOrEmpty(keyOrText)) return keyOrText;

        var table = LocalizationSettings.StringDatabase.GetTable(Table);
        if (table != null && table.GetEntry(keyOrText) != null)
            return Get(keyOrText);

        return keyOrText;
    }
}

public static class LocKeys
{
    public const string NicknameRequired = "nicknameRequired";
    public const string RoomNameRequired = "roomNameRequired";
    public const string RoomCreating = "roomCreating";
    public const string RoomSearching = "roomSearching";
    public const string RoomRejoining = "roomRejoining";
    public const string ConnectionLost = "connectionLost";
    public const string LastRoom = "menuLastRoom";          
    public const string RoomStateInProgress = "roomStateInProgress";
    public const string RoomStateFull = "roomStateFull";
}