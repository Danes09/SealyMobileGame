using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PolarBearScript : MonoBehaviour
{
    public GameObject projectileSpear;
    public GameObject projectileCannonball;
    public GameObject projectileBomb;
    public GameObject projectileCrate;
    
    public float spearDamage = 5.0f;
    public float spearSpeed = 1.0f;
    public float cannonballDamage = 5.0f;
    public float cannonballSpeed = 1.0f;
    public float bombDamage = 5.0f;
    public float bombSpeed = 1.0f;
    public float crateDamage = 5.0f;
    public float crateSpeed = 1.0f;

    public float shootRate = 5.0f;
    public float destroyProjectileTimer = 5.0f;

    private float shootCooldown = 0.0f;
    
    void Awake()
    {
        shootCooldown = shootRate;
    }

    void Update()
    {
        LoopAttack();
    }

    void LoopAttack()
    {
        if (shootCooldown > 0.0f)
        {
            shootCooldown -= Time.deltaTime;
            return;
        }
        // Pick an attack, show a red warning line where it will go, then throw along that line.
        int kind = Random.Range(0, 4);
        shootCooldown = shootRate + BossThrow.WarnTime;
        StartCoroutine(BossThrow.WarnThenThrow(transform, dir => Throw(kind, dir)));
    }

    void Throw(int kind, Vector2 dir)
    {
        switch (kind)
        {
            case 0: BossThrow.Launch(projectileCrate, transform.position, dir, destroyProjectileTimer, crateSpeed, crateDamage); break;
            case 1: BossThrow.Launch(projectileBomb, transform.position, dir, destroyProjectileTimer, bombSpeed, bombDamage); break;
            case 2: BossThrow.Launch(projectileCannonball, transform.position, dir, destroyProjectileTimer, cannonballSpeed, cannonballDamage); break;
            default: BossThrow.Launch(projectileSpear, transform.position, dir, destroyProjectileTimer, spearSpeed, spearDamage); break;
        }
    }

    public void StartlePolarBear()
    {
        Debug.Log("ATK CD BEFORE" + shootCooldown);
        // Polar Bear will reset the attack cooldown.
        shootCooldown = shootRate;
        Debug.Log("ATK CD AFTER" + shootCooldown);
    }
}
