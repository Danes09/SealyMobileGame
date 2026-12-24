using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MiniBossScript : MonoBehaviour
{
    public GameObject projectileSpear;
    public float damageToPlayer = 5.0f;
    public float shootRate = 5.0f;
    public float spearSpeed = 1.0f;
    public float destroySpearTimer = 5.0f;

    private float spearCooldown = 0.0f;
    
    void Awake()
    {
        spearCooldown = shootRate;
    }

    void Update()
    {
        ThrowSpear();
    }

    void ThrowSpear()
    {
        if (spearCooldown > 0.0f)
        {
            spearCooldown -= Time.deltaTime;
            return;
        }
        // Red warning line first, then the spear flies along it.
        spearCooldown = shootRate + BossThrow.WarnTime;
        StartCoroutine(BossThrow.WarnThenThrow(transform, dir => BossThrow.Launch(projectileSpear, transform.position, dir, destroySpearTimer, spearSpeed, damageToPlayer)));
    }

    public void StartleMiniBoss()
    {
        Debug.Log("SPEAR CD BEFORE" + spearCooldown);
        // Mini boss will reset the spear.
        spearCooldown = shootRate;
        Debug.Log("SPEAR CD AFTER" + spearCooldown);
    }
}
