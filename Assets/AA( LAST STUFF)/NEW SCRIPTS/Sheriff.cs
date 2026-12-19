// Sheriff.cs  (put on the sheriff NPC)
using UnityEngine;

public class Sheriff : Interactable
{
    void Reset() => prompt = "Press E to talk to the Sheriff";

    public override void Interact() => ShopUI.Open();
}