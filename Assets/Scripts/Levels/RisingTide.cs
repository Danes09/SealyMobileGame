using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Rising tide": the ledges with their penguins and the background sink, as if the water climbed, and new ledges with
/// penguins come in at the top, different every time. A penguin that reaches the water jumps in and bites.
/// After the last ledge the finish line comes down: touch it with the ball or with Sealy.
/// </summary>
public class RisingTide : MonoBehaviour
{
    public const int Rows = 9;
    private const float Gap = 2.1f, FirstRow = 1.9f, Bite = 10f, FinishStops = 2.6f;

    public int Passed { get; private set; }
    public bool FinishShown { get { return finish != null && finish.localPosition.y < 5f; } }
    public Transform Finish { get { return finish; } }
    /// <summary>Tests: the tide this many times as fast.</summary>
    public static float Hurry = 1f;

    private readonly List<Transform> rows = new List<Transform>();
    private Transform finish;
    private readonly List<Transform> scenery = new List<Transform>();
    private readonly List<float> sceneryHome = new List<float>(), sceneryTile = new List<float>();
    private int made;
    private float sunk;
    private bool won;
    private int last = -1;

    private void Start()
    {
        // The background and the side walls repeat: moving them down by up to one tile looks endless.
        foreach (var r in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (r.drawMode != SpriteDrawMode.Tiled || r.sprite == null || r.size.y < 15f) continue;
            float tile = r.sprite.bounds.size.y;
            r.size = new Vector2(r.size.x, r.size.y + Mathf.Ceil(24f / tile) * tile * 2f);
            scenery.Add(r.transform); sceneryHome.Add(r.transform.position.y); sceneryTile.Add(tile * r.transform.lossyScale.y);
        }
        while (made < 3) Next();
    }

    private void Next()
    {
        float y = FirstRow + made * Gap - sunk;
        made++;
        if (made > Rows)
        {
            finish = LevelPlans.Picture(transform, "finish", new Vector2(0f, y + 0.6f), 5f, 40).transform;
            Juice.Hint(new Vector3(LevelPlans.Middle, LevelPlans.Water - 1.9f, 0f), "FINISH LINE AHEAD!", new Color(1f, 0.86f, 0.3f), 0.9f, 3f);
            return;
        }
        var row = new GameObject("Row " + made).transform;
        row.SetParent(transform, false);
        row.localPosition = new Vector3(0f, y, 0f);
        int kind = Random.Range(0, 5);
        if (kind == last) kind = (kind + 1) % 5;
        last = kind;
        int armour = made > 5 && Random.value < 0.5f ? 1 : 0;
        switch (kind)
        {
            case 0: Put(row, LevelPlans.Kind.Ledge, -1.75f, 1.5f, armour, 0f); break;
            case 1: Put(row, LevelPlans.Kind.Ledge, 1.75f, 1.5f, armour, 0f); break;
            case 2: Put(row, LevelPlans.Kind.Ledge, 0f, 1.7f, armour, -0.42f, 0.42f); break;
            case 3: Put(row, LevelPlans.Kind.ThinIce, -1.75f, 1.4f, 0, 0f); Put(row, LevelPlans.Kind.Ledge, 1.75f, 1.5f, armour, 0f); break;
            default: Put(row, LevelPlans.Kind.Ledge, 1.75f, 1.5f, armour, 0f); Put(row, LevelPlans.Kind.Round, -0.9f, 0.8f, 0); break;
        }
        foreach (var e in row.GetComponentsInChildren<EnemyManagerScript>(true)) e.enemyValue = 0;     // only the finish line counts
        rows.Add(row);
    }

    private static void Put(Transform row, LevelPlans.Kind kind, float x, float width, int armour, params float[] penguins)
    {
        LevelPlans.Make(row, new LevelPlans.Part { kind = kind, x = x, width = width, armour = armour, penguins = penguins });
    }

    private void Update()
    {
        if (won || Time.timeScale <= 0f) return;
        bool arrived = finish != null && finish.localPosition.y <= FinishStops;
        if (!arrived)
        {
            float step = Mathf.Lerp(0.2f, 0.3f, made / (float)Rows) * Hurry * Time.deltaTime;
            sunk += step;
            foreach (var r in rows) r.localPosition += Vector3.down * step;
            if (finish != null) finish.localPosition += Vector3.down * step;
            for (int i = 0; i < scenery.Count; i++)
                if (scenery[i] != null) scenery[i].position = new Vector3(scenery[i].position.x, sceneryHome[i] - Mathf.Repeat(sunk, sceneryTile[i]), scenery[i].position.z);
            if (finish == null && FirstRow + made * Gap - sunk < 6.6f) Next();
        }
        for (int i = rows.Count - 1; i >= 0; i--)
            if (rows[i].localPosition.y < 0.05f) { Sink(rows[i]); rows.RemoveAt(i); Passed++; }
        if (arrived) Touch();
    }

    // This row is under water now.
    private void Sink(Transform row)
    {
        foreach (var e in row.GetComponentsInChildren<EnemyManagerScript>())
        {
            if (e.enemyHealth <= 0f) continue;
            var hero = PlayerManagerScript.Instance;
            Juice.WaterEnter(e.transform.position);
            if (hero == null || hero.isInvulnerable) continue;
            Juice.Text(e.transform.position + Vector3.up * 0.8f, "BITE! -" + Bite, new Color(1f, 0.5f, 0.4f), 1.1f);
            hero.EditPlayerHealth(false, Bite);
        }
        foreach (var r in row.GetComponentsInChildren<SpriteRenderer>()) Juice.Ring(r.bounds.center, 0.5f, 0.3f, new Color(1f, 1f, 1f, 0.4f));
        Destroy(row.gameObject);
    }

    private void Touch()
    {
        float line = finish.position.y - 0.3f;
        var hero = PlayerManagerScript.Instance;
        bool there = hero != null && hero.transform.position.y > line;
        foreach (var b in BouncingBall.All) there |= b.IsLoose && b.transform.position.y > line;
        if (!there) return;
        won = true;
        Juice.Text(finish.position + Vector3.up * 0.7f, "FINISH!", new Color(1f, 0.86f, 0.3f), 1.8f);
        GameAudio.Play("unlock", 1f, 0f);
        GameManagerScript.Instance.AddGameEndPoints(1);
    }
}
