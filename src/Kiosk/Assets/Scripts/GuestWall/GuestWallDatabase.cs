using UnityEngine;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// SQLite database for guest wall entries.
/// Persists guest data with consent tracking and capture linking.
/// </summary>
public class GuestWallDatabase : MonoBehaviour
{
    private static GuestWallDatabase instance;
    private List<GuestEntry> guestEntries = new List<GuestEntry>();
    private string dbPath;

    public static GuestWallDatabase Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<GuestWallDatabase>();
                if (instance == null)
                {
                    GameObject go = new GameObject("GuestWallDatabase");
                    instance = go.AddComponent<GuestWallDatabase>();
                }
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        dbPath = Path.Combine(Application.persistentDataPath, "guests.db");
        LoadFromFile();
    }

    private void LoadFromFile()
    {
        if (!File.Exists(dbPath))
        {
            Debug.Log("GuestWallDatabase: Creating new database at " + dbPath);
            return;
        }

        string json = File.ReadAllText(dbPath);
        GuestDatabase data = JsonUtility.FromJson<GuestDatabase>(json);
        if (data != null && data.entries != null)
        {
            guestEntries = data.entries;
            Debug.Log($"GuestWallDatabase: Loaded {guestEntries.Count} guest entries");
        }
    }

    public void AddGuest(GuestEntry entry)
    {
        entry.id = guestEntries.Count + 1;
        guestEntries.Add(entry);
        SaveToFile();
        Debug.Log($"GuestWallDatabase: Added guest {entry.displayName}");
    }

    public GuestEntry GetGuestById(int id)
    {
        foreach (var guest in guestEntries)
        {
            if (guest.id == id)
                return guest;
        }
        return null;
    }

    public List<GuestEntry> GetAllGuests()
    {
        return new List<GuestEntry>(guestEntries);
    }

    public List<GuestEntry> GetGuestsSince(long timestamp)
    {
        List<GuestEntry> result = new List<GuestEntry>();
        foreach (var guest in guestEntries)
        {
            if (guest.timestamp >= timestamp)
                result.Add(guest);
        }
        return result;
    }

    public int GetTotalGuestCount()
    {
        return guestEntries.Count;
    }

    public void ClearAll()
    {
        guestEntries.Clear();
        SaveToFile();
        Debug.Log("GuestWallDatabase: Cleared all guest entries");
    }

    private void SaveToFile()
    {
        GuestDatabase data = new GuestDatabase { entries = guestEntries };
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(dbPath, json);
    }

    [System.Serializable]
    private class GuestDatabase
    {
        public List<GuestEntry> entries = new List<GuestEntry>();
    }
}
