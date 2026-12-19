// PlayerControlLock.cs
using UnityEngine;
using UnityEngine.SceneManagement;

// Freezes the player (movement + shooting) and frees the mouse while a menu is open.
public static class PlayerControlLock
{
    static bool menuLocked;

    // Set by the PauseMenu. Counts as locked for everything that checks IsLocked.
    public static bool Paused;

    public static bool IsLocked => menuLocked || Paused;
    public static int LastUnlockFrame { get; private set; } = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init() => SceneManager.sceneLoaded += (_, __) => { menuLocked = false; Paused = false; };

    public static void Lock()
    {
        menuLocked = true;

        var walk = Object.FindFirstObjectByType<CharacterAnimationInput>();
        if (walk != null)
        {
            walk.enabled = false;

            // Stop the walking animation and the looping footsteps.
            var anim = walk.GetComponent<Animator>();
            if (anim != null)
            {
                anim.SetFloat("MoveX", 0f);
                anim.SetFloat("MoveY", 0f);
            }
            foreach (var src in walk.GetComponents<AudioSource>()) src.Stop();
        }

        var rev = Object.FindFirstObjectByType<Revolver>();
        if (rev != null) rev.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void Unlock()
    {
        menuLocked = false;
        LastUnlockFrame = Time.frameCount;

        var walk = Object.FindFirstObjectByType<CharacterAnimationInput>(FindObjectsInactive.Include);
        if (walk != null) walk.enabled = true;

        var rev = Object.FindFirstObjectByType<Revolver>(FindObjectsInactive.Include);
        if (rev != null) rev.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}