using UnityEngine;
using TMPro;

// Fills the champion cards, handles unlocking/buying champions, and saves the player's pick
public class CharacterSelectPanel : MonoBehaviour
{
    public CharacterData[] characters;
    public CharacterCard[] cards;       // Char1, Char2, Char3 in order
    public TMP_Text coinsText;
    public bool closeOnPick = false;

    const string PickKey = "Champion";   // saves which champion was picked

    // Restores the last saved pick. Stays empty until the player picks a champion.
    public void LoadPick()
    {
        PlayerSelection.character = null;
        string saved = PlayerPrefs.GetString(PickKey, "");
        foreach (var c in characters)
            if (c.name == saved && c.IsUnlocked) PlayerSelection.character = c;
    }

    void Awake()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i; // local copy so each button remembers its own card
            cards[i].pickButton.onClick.AddListener(() => Pick(index));
        }
    }

    void OnEnable()
    {
        Wallet.Changed += RefreshCoins;

        for (int i = 0; i < cards.Length; i++)
        {
            bool hasCharacter = i < characters.Length;
            cards[i].gameObject.SetActive(hasCharacter);
            if (hasCharacter) cards[i].Show(characters[i]);
        }

        Refresh();
    }

    void OnDisable() => Wallet.Changed -= RefreshCoins;

    // Card button: first click unlocks (free or paid), the next click picks
    public void Pick(int index)
    {
        CharacterData c = characters[index];

        if (!c.IsUnlocked)
        {
            if (!Wallet.TrySpend(c.unlockCost))
            {
                cards[index].Flash("NEED " + c.unlockCost);
                return;
            }
            c.Unlock();
            Refresh();       // button now says PICK
            return;
        }

        PlayerSelection.character = c;
        PlayerPrefs.SetString(PickKey, c.name);
        PlayerPrefs.Save();
        Refresh();
        if (closeOnPick) PersistentUI.Instance.CloseAll();
    }

    void Refresh()
    {
        for (int i = 0; i < cards.Length && i < characters.Length; i++)
            cards[i].Refresh(characters[i] == PlayerSelection.character);
        RefreshCoins();
    }

    void RefreshCoins()
    {
        if (coinsText != null) coinsText.text = Wallet.Coins.ToString();
    }

    // Testing helpers: in Play mode, click the ⋮ on this component in the Inspector
    [ContextMenu("Debug: Add 100 Coins")]
    void AddTestCoins() => Wallet.Add(100);

    [ContextMenu("Debug: Reset Coins and Unlocks")]
    public void ResetProgress()   // changed (Jal): PersistentUI calls this on every launch
    {
        PlayerPrefs.DeleteKey(PickKey);
        Wallet.Reset();
        foreach (var c in characters) c.ResetUnlock();
        PlayerSelection.character = null;
        if (isActiveAndEnabled) Refresh();
    }
}