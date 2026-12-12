using UnityEngine;
public partial class Game
{
    public void OpenInventory() { back = State.Playing; SetState(State.Inventory); }
    public void ToggleVoiceFromPlayer() { ToggleVoice(); }
}
