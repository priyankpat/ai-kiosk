using UnityEngine;

/// <summary>
/// Guest entry data model for SQLite persistence.
/// Stores guest name, contact, consent, and capture reference.
/// </summary>
[System.Serializable]
public class GuestEntry
{
    public int id;
    public string displayName;
    public string email;
    public string phoneNumber;
    public bool consentGiven;
    public string captureId;
    public long timestamp;

    public GuestEntry()
    {
        timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        consentGiven = false;
    }

    public string GetDisplayName()
    {
        return consentGiven ? displayName : $"Guest-{id:D4}";
    }

    public override string ToString()
    {
        return $"GuestEntry({GetDisplayName()}, {captureId}, {consentGiven})";
    }
}
