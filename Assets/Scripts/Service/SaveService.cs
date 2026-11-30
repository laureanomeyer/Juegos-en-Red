using System;
using System.IO;
using System.Text;
using UnityEngine;

[Serializable]
public class SaveData
{
    public string nickname = "";
    public string lastRoom = "";
    public string userId = "";
}

// Guardado local: JSON cifrado con XOR, en Application.persistentDataPath.
public static class SaveService
{
    private const string FileName = "save.dat";
    private const string XorKey = "Geronimo-Redes";

    private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static SaveData Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new SaveData();

            byte[] encrypted = File.ReadAllBytes(FilePath);
            string json = Encoding.UTF8.GetString(Xor(encrypted));
            return JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveService] No se pudo leer el guardado: {e.Message}");
            return new SaveData();
        }
    }

    public static void Save(SaveData data)
    {
        try
        {
            string json = JsonUtility.ToJson(data);
            File.WriteAllBytes(FilePath, Xor(Encoding.UTF8.GetBytes(json)));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveService] No se pudo guardar: {e.Message}");
        }
    }

    public static void SaveNickname(string nickname)
    {
        SaveData data = Load();
        data.nickname = nickname;
        Save(data);
    }

    public static void SaveLastRoom(string roomName)
    {
        SaveData data = Load();
        data.lastRoom = roomName;
        Save(data);
    }

    public static string GetOrCreateUserId()
    {
        SaveData data = Load();
        if (string.IsNullOrEmpty(data.userId))
        {
            data.userId = Guid.NewGuid().ToString();
            Save(data);
        }
        return data.userId;
    }

    // XOR simétrico
    private static byte[] Xor(byte[] input)
    {
        byte[] key = Encoding.UTF8.GetBytes(XorKey);
        byte[] output = new byte[input.Length];
        for (int i = 0; i < input.Length; i++)
            output[i] = (byte)(input[i] ^ key[i % key.Length]);
        return output;
    }
}
