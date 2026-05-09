using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ViewModel for guest wall display.
/// Binds guest database to UI, handles polling for new entries.
/// </summary>
public class GuestWallViewModel : MonoBehaviour
{
    [SerializeField] private float pollIntervalSeconds = 2f;

    private GuestWallDatabase database;
    private List<GuestEntry> displayedGuests = new List<GuestEntry>();
    private float pollTimer;

    public event System.Action<GuestEntry> OnGuestAdded;
    public event System.Action OnGuestsUpdated;

    private void OnEnable()
    {
        database = GuestWallDatabase.Instance;
        pollTimer = 0f;
        RefreshGuests();
    }

    private void Update()
    {
        pollTimer += Time.deltaTime;

        if (pollTimer >= pollIntervalSeconds)
        {
            pollTimer = 0f;
            RefreshGuests();
        }
    }

    private void RefreshGuests()
    {
        if (database == null)
            return;

        var allGuests = database.GetAllGuests();

        for (int i = displayedGuests.Count; i < allGuests.Count; i++)
        {
            GuestEntry newGuest = allGuests[i];
            displayedGuests.Add(newGuest);
            OnGuestAdded?.Invoke(newGuest);
        }

        OnGuestsUpdated?.Invoke();
    }

    public void AddGuest(GuestEntry entry)
    {
        if (database != null)
        {
            database.AddGuest(entry);
            RefreshGuests();
        }
    }

    public List<GuestEntry> GetDisplayedGuests()
    {
        return new List<GuestEntry>(displayedGuests);
    }

    public int GetGuestCount()
    {
        return displayedGuests.Count;
    }

    public void ClearDisplay()
    {
        displayedGuests.Clear();
        OnGuestsUpdated?.Invoke();
    }
}
