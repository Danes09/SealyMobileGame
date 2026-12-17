using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TufCharacterScript : MonoBehaviour
{
    public float hungerBarValue;
    public float currHungerValue;


    public static TufCharacterScript Instance;

    /// <summary>True while a Tuf in this level still needs food. Food then sinks to Tuf and drops more often.</summary>
    public static bool AnyHungry()
    {
        // Asked by every penguin every frame: look Tuf up once per frame.
        if (hungryFrame != Time.frameCount)
        {
            hungryFrame = Time.frameCount;
            var tuf = FindFirstObjectByType<TufCharacterScript>();
            hungry = tuf != null && tuf.currHungerValue > 0;
        }
        return hungry;
    }
    private static int hungryFrame = -1;
    private static bool hungry;

    void Start()
    {
        if (hungerBarValue <= 0)
            Debug.Log("ERROR: NEED TO SET TUF HUNGER VALUE.");

        currHungerValue = hungerBarValue;
        InvokeRepeating("TufSpeak", 0.0f, 6.0f);
        InvokeRepeating("TufShutUp", 2.0f, 6.0f);
    }
    
    void Update()
    {

        GameUIManagerScript.Instance.tuffoodleftui.text = "Food Left : " + currHungerValue;
    }

   public void DecreaseHunger()
    {
        // Decrease Tuf Hunger when consumed food.
        currHungerValue--;
        

        // Check if Hunger has reached 0.
        if (currHungerValue <= 0)
        {
            GameUIManagerScript.Instance.tuffoodleftui.enabled = false;
            GameManagerScript.Instance.tufRevived = true;
            this.gameObject.SetActive(false);
        }
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform.CompareTag("Item"))
        {
            if (collision.gameObject.GetComponent<ItemDataScript>().itemType == ItemDrop.ITEM_FOOD)
            {
                Debug.Log("UPDATE: TUF INTERACTED WITH FOOD.");
                Destroy(collision.gameObject);
                DecreaseHunger();
            }
        }
    }

    void TufSpeak()
    {
        this.transform.GetChild(0).gameObject.SetActive(true);
    }

    void TufShutUp()
    {
        this.transform.GetChild(0).gameObject.SetActive(false);
    }

    /*
    public void InteractWithFood(Collision2D collision)
    {
        if (collision.transform.CompareTag("Item"))
        {
            if (collision.gameObject.GetComponent<ItemDataScript>().itemType == ItemDrop.ITEM_FOOD)
            {
                Debug.Log("UPDATE: TUF INTERACTED WITH FOOD.");
                DecreaseHunger();
            }

            Destroy(collision.gameObject);
        }
    }
    */
}
