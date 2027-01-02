using System.Collections;
using UnityEngine;

public class EnemyManagerScript : MonoBehaviour
{
    public GameObject mainObject;
    public float enemyHealth;
    public float enemyArmorHP;
    public int enemyValue;
    public float enemyPoints;
    public bool isMiniBoss = false;
    public bool isPolarBear = false;
    public bool respawnThisEnemy = false;
    public bool stopResOnTufFull = false;

    private bool invulnerable = false;
    private Vector2 originalPos;
    private Vector2 respawnedPos;
    private float oriEnemyHealth;
    private float oriEnemyArmorHP;

    /// <summary>The Spear Captain and the Polar Bear. They get the big bar at the top of the screen (BossBar).</summary>
    public bool IsBoss { get { return isMiniBoss || isPolarBear; } }
    /// <summary>Health and armour at the start, read before Start runs too.</summary>
    public float MaxHealth { get { return oriEnemyHealth > 0f ? oriEnemyHealth : enemyHealth; } }
    public float MaxArmor { get { return oriEnemyHealth > 0f ? oriEnemyArmorHP : enemyArmorHP; } }


    public SpriteRenderer armorBar;
    public SpriteRenderer healthBar;

    //private float enemy

    [Header("Scene Tuf only")]
    public bool Scenetuf;
    public CapsuleCollider2D EnemyCollider;
    public TufCharacterScript TCS;
    /// <summary>
    /// Penguins in Tuf levels cannot be beaten until Tuf is fed: hitting them makes them drop items (mostly food).
    /// Their health bar is hidden until then, so a bar always means "this one can be beaten".
    /// </summary>
    public bool Protected
    {
        get
        {
            // Only while a hungry Tuf is in the level. Some levels without Tuf had this switched on,
            // which made their penguins come back forever and the level impossible to finish.
            return respawnThisEnemy && stopResOnTufFull && TufCharacterScript.AnyHungry();
        }
    }

    private void Update()
    {
        Transform bars = armorBar != null ? armorBar.transform.parent : (healthBar != null ? healthBar.transform.parent : null);
        if (bars != null && bars.gameObject.activeSelf == Protected) bars.gameObject.SetActive(!Protected);

        if (Scenetuf == true)
        {
            if (TCS.currHungerValue <= 0)
            {
                EnemyCollider.enabled = true;
                Scenetuf = false;
            }
        }
        SetFill(enemyArmorHP / oriEnemyArmorHP);
        SetFills(enemyHealth / oriEnemyHealth);
        // armorBar.SetFill(1) = enemyArmorHP / oriEnemyArmorHP;
        // healthBar.fillAmount = enemyHealth / oriEnemyHealth;
    }
    public void SetFill(float amount)
    {
        // Bosses have no bars over their heads.
        if (armorBar != null) armorBar.material.SetFloat("_Cutoff", amount);
    }

    public void SetFills(float amount)
    {
        if (healthBar != null) healthBar.material.SetFloat("_Cutoff", amount);

    }

    void Start()
    {
        oriEnemyHealth = enemyHealth;
        oriEnemyArmorHP = enemyArmorHP;
        originalPos = this.gameObject.transform.position;
        respawnedPos = new Vector2(originalPos.x, originalPos.y + 10.0f);
    }

    void CheckDeathStatus()
    {
        if (enemyHealth > 0)
            return;

        if (invulnerable)
            return;

        if (enemyHealth <= 0)
        {
            if (!respawnThisEnemy)
            {
                GameManagerScript.Instance.AddGameEndPoints(enemyValue);
                PlayerManagerScript.Instance.GainPoints(enemyPoints);
                Juice.EnemyDefeated(transform.position, enemyPoints);

                // Enemy Death Here
                EnemyFall.Play(mainObject);
            }
            else
            {
                if (stopResOnTufFull)
                {
                    if (!TufCharacterScript.AnyHungry())
                    {
                        GameManagerScript.Instance.AddGameEndPoints(enemyValue);
                        PlayerManagerScript.Instance.GainPoints(enemyPoints);
                        Juice.EnemyDefeated(transform.position, enemyPoints);

                        // Enemy Death Here
                        EnemyFall.Play(mainObject);
                    }
                    else
                    {
                        // Respawn & slide the character down.
                        Respawn();
                    }
                }
                else
                {
                    // Respawn & slide the character down.
                    Respawn();
                }
            }
        }
    }

    void Respawn()
    {
        invulnerable = true;
        enemyHealth = oriEnemyHealth;
        enemyArmorHP = oriEnemyArmorHP;
        this.gameObject.transform.position = respawnedPos;
        StartCoroutine(LerpPosition(originalPos, 2));
    }

    IEnumerator LerpPosition(Vector2 targetPosition, float duration)
    {
        float time = 0;
        Vector2 startPosition = transform.position;

        while (time < duration)
        {
            transform.position = Vector2.Lerp(startPosition, targetPosition, time / duration);
            time += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPosition;
        yield return new WaitForSeconds(0.5f);
        invulnerable = false;
    }

    public void EnemyIsHit(float damage)
    {
        if (invulnerable)
            return;

        var puppet = GetComponentInChildren<PenguinPuppet>();
        if (puppet != null) puppet.Hit();

        if (Protected)
        {
            Juice.EnemyHit(this, true);
            return;
        }

        bool hitArmour = enemyArmorHP > 0;

        if (enemyArmorHP > 0)
        {
            // If enemy has armor, damage the armor instead.
            enemyArmorHP = enemyArmorHP - damage;

            if (enemyArmorHP <= 0)
                enemyArmorHP = 0;
        }
        else if (enemyArmorHP <= 0)
        {
            // Enemy take damage because no armor left to protect.
            enemyHealth = enemyHealth - damage;
        }

        var mini = isMiniBoss ? GetComponent<MiniBossScript>() : null;
        if (mini != null) mini.StartleMiniBoss();
        var bear = isPolarBear ? GetComponent<PolarBearScript>() : null;
        if (bear != null) bear.StartlePolarBear();

        Debug.Log("UPDATE: Enemy took damage.");
        if (enemyHealth > 0) Juice.EnemyHit(this, hitArmour, damage);
        // Bosses drop a heart when hit, so a long fight can be survived.
        if ((isMiniBoss || isPolarBear) && enemyHealth > 0) { HealPickup.Drop(transform.position); BossLife.Hit(transform); }
        CheckDeathStatus();
    }
}
