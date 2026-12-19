// WinZone.cs
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WinZone : MonoBehaviour
{
    public VoidEventChannel gameWon;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("WinZone touched by: " + other.name);

        if (other.GetComponentInParent<Revolver>() != null)
        {
            Debug.Log("WinZone: player detected, raising GameWon");
            if (gameWon != null) gameWon.Raise();
        }
    }
}