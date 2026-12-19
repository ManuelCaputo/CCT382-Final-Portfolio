// RevolverEffects.cs  (on the PLAYER)
using System.Collections;
using UnityEngine;

public class RevolverEffects : MonoBehaviour
{
    public VoidEventChannel shotFired;
    public HitEventChannel bulletHit;

    [Tooltip("The muzzle flash particle system. Its Glow and Sparks children play with it.")]
    public ParticleSystem muzzleFlash;
    [Tooltip("Optional point light that flashes for a moment on each shot.")]
    public Light muzzleLight;
    public float lightTime = 0.05f;
    [Tooltip("Particle prefab spawned where the bullet hits.")]
    public GameObject hitEffectPrefab;

    Coroutine lightRoutine;

    void OnEnable()
    {
        if (shotFired != null) shotFired.OnRaised += Flash;
        if (bulletHit != null) bulletHit.OnRaised += Spark;
    }

    void OnDisable()
    {
        if (shotFired != null) shotFired.OnRaised -= Flash;
        if (bulletHit != null) bulletHit.OnRaised -= Spark;
    }

    void Start()
    {
        if (muzzleLight != null) muzzleLight.enabled = false;
    }

    void Flash()
    {
        if (muzzleFlash != null)
        {
            muzzleFlash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            muzzleFlash.Play(true);   // true = also plays the Glow and Sparks children
        }

        if (muzzleLight != null)
        {
            if (lightRoutine != null) StopCoroutine(lightRoutine);
            lightRoutine = StartCoroutine(LightRoutine());
        }
    }

    IEnumerator LightRoutine()
    {
        muzzleLight.enabled = true;
        yield return new WaitForSeconds(lightTime);
        muzzleLight.enabled = false;
    }

    void Spark(Vector3 point, Vector3 normal)
    {
        if (hitEffectPrefab == null) return;
        var fx = Instantiate(hitEffectPrefab, point, Quaternion.LookRotation(normal));
        Destroy(fx, 3f);
    }
}