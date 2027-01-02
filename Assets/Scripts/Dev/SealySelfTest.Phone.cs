using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Self-test, part "phone" (-sealyPart phone): the feedback from playing on a small, tall phone.
// The ball stuck between a penguin and the wall, sizes, the bars at the bottom, the speed dial, the joystick, the words, the camera.
public partial class SealySelfTest
{
    private const int TallWidth = 1080, TallHeight = 2412;      // the phone the feedback came from

    private static IEnumerator Open(int level)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(LevelProgress.SceneNameFor(level)); yield return 2.5;
        // A slow load: 2.5 s may not be enough.
        double patience = Now + 20;
        while (Now < patience && (SceneManager.GetActiveScene().name != LevelProgress.SceneNameFor(level) || Time.timeSinceLevelLoad < 0.5f || GameManagerScript.Instance == null)) yield return 0.0;
        if (Now > patience - 19.9) Note("level " + level + " loaded slowly, now in " + SceneManager.GetActiveScene().name);
        Calm();
        GameManagerScript.Instance.gameEndCondition = 999;
        seal = PlayerMovement.FindMain();
        theBall = FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).FirstOrDefault();      // levels 1 and 4 have none
        ballBody = theBall != null ? theBall.GetComponent<Rigidbody2D>() : null;
    }

    private static IEnumerator GameSeconds(float seconds)
    {
        float end = Time.time + seconds;
        double limit = Now + 10;
        while (Time.time < end && Now < limit) yield return 0.0;
    }

    private static Bounds Picture(Transform penguin)
    {
        // From the top of its head to its feet; not the spear, the shield or the crate.
        var body = penguin.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.enabled && (r.name == "Head_Front" || r.name == "Body"));
        if (body == null) return new Bounds(penguin.position, Vector3.zero);
        var b = body.bounds;
        b.Encapsulate(new Vector3(b.center.x, EnemySize.Feet(penguin), b.center.z));
        return b;
    }

    // Puts the ball somewhere at rest and counts the seconds until it is back down near the water.
    private static IEnumerator DropAndTime(Vector2 at, double limit)
    {
        float water; PlayArea.TryWaterTop(out water);
        theBall.transform.position = at; ballBody.position = at; ballBody.linearVelocity = Vector2.zero;
        double start = Now, scaled = Time.timeAsDouble;
        while (Now < start + limit && ballBody.position.y > water + 1f)
        {
            // Sealy stays out of it: the ball has to free itself.
            seal.transform.position = new Vector3(0f, water - 2.5f, seal.transform.position.z);
            yield return 0.0;
        }
        backAfter = ballBody.position.y <= water + 1f ? (float)(Time.timeAsDouble - scaled) : -1f;
    }
    private static float backAfter;

    IEnumerator PhoneFeedback()
    {
        // ---------------------------------------------------------------- the stuck ball
        int dropped = 0, stuck = 0, freed = 0; float longest = 0f; string where = "";
        foreach (int level in new[] { 38, 50 })
        {
            yield return Open(level);
            if (level == 50) { Shot("L50_start"); }
            Rect area; PlayArea.TryGet(out area);
            var beside = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None)
                .Where(e => !e.IsBoss && e.enemyHealth > 0f && Mathf.Abs(e.transform.position.x) > 1.3f && e.transform.position.y < Camera.main.transform.position.y + 5f).ToArray();
            foreach (var e in beside) e.enemyHealth = 500f;      // they must all still be there for every drop
            foreach (var e in beside.Take(4))
            {
                if (e == null) continue;
                var box = e.GetComponent<Collider2D>().bounds;
                float side = Mathf.Sign(e.transform.position.x);
                // On its head but on the wall's side; squeezed in beside it; right on top.
                foreach (var at in new[] { new Vector2(box.center.x + side * 0.12f, box.max.y + 0.4f), new Vector2(side * (area.xMax - 0.27f), box.center.y + 0.1f), new Vector2(box.center.x, box.max.y + 0.4f) })
                {
                    int before = theBall.FreedCount;
                    yield return DropAndTime(at, 9);
                    dropped++; freed += theBall.FreedCount - before;
                    if (backAfter < 0f) { stuck++; where += " L" + level + " " + at.ToString("F1"); if (stuck == 1) Shot("ball_stuck"); }
                    longest = Mathf.Max(longest, backAfter);
                }
            }
        }
        Check(dropped >= 9 && stuck == 0, "a ball on or beside a penguin at the wall always comes back down (" + dropped + " drops, stuck " + stuck + where + ", longest " + longest.ToString("0.0") + " s, safety net used " + freed + ")");

        // Any other trap: a ball that keeps jittering in one spot (so it never counts as resting) is freed by the safety net.
        {
            Rect area; PlayArea.TryGet(out area); float water; PlayArea.TryWaterTop(out water);
            var spot = new Vector2(area.xMin + 0.5f, water + 2.6f);
            int before = theBall.FreedCount, frame = 0;
            double began = Now, limit = Now + 6;
            while (Now < limit && theBall.FreedCount == before)
            {
                if (Vector2.Distance(ballBody.position, spot) > 0.4f) { theBall.transform.position = spot; ballBody.position = spot; }
                ballBody.linearVelocity = new Vector2(frame++ % 2 == 0 ? 1.5f : -1.5f, 0f);
                yield return 0.0;
            }
            double took = Now - began;
            yield return 0.4;
            Check(theBall.FreedCount > before && Vector2.Distance(ballBody.position, spot) > 0.8f, "a ball jittering in one spot is sent away after " + took.ToString("0.0") + " s");
        }

        // ---------------------------------------------------------------- sizes
        yield return Open(38);
        {
            // Sealy is a puppet of several pictures: from the top of the highest to the bottom of the lowest.
            var parts = FindFirstObjectByType<SealLook>().GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.name != Hats.Name).ToArray();
            float sealy = 0f; double tall = Now + 1.0;       // Sealy bobs and leans: the tallest pose counts
            while (Now < tall) { Park(); sealy = Mathf.Max(sealy, parts.Max(r => r.bounds.max.y) - parts.Min(r => r.bounds.min.y)); yield return 0.0; }
            var penguins = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Where(e => !e.IsBoss && !e.transform.root.name.Contains("(crowd)")).ToArray();
            var ledges = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Platform") && !r.name.Contains("Shadow")).ToArray();
            string sizes = ""; float smallest = 9f, biggest = 0f, worst = 0f; int onLedge = 0;
            foreach (var e in penguins)
            {
                var b = Picture(e.transform);
                smallest = Mathf.Min(smallest, b.size.y / sealy); biggest = Mathf.Max(biggest, b.size.y / sealy);
                sizes += " " + (b.size.y / sealy).ToString("0.00");
                float feet = EnemySize.Feet(e.transform);
                // The ledges are only pictures (the ball flies through them), so look at those.
                float x = e.transform.position.x;
                var under = ledges.Where(l => l.bounds.min.x < x && l.bounds.max.x > x && Mathf.Abs(l.bounds.max.y - feet) < 0.6f).ToArray();
                if (under.Length > 0) { onLedge++; worst = Mathf.Max(worst, under.Min(l => Mathf.Abs(l.bounds.max.y - feet))); }
            }
            Check(penguins.Length > 0 && smallest > 0.4f && biggest < 0.72f, "penguins are about half Sealy's height (" + sizes + " of Sealy's " + sealy.ToString("0.00") + ")");
            Check(onLedge > 0 && worst < 0.1f, "small penguins still stand on their platforms (" + onLedge + " on one, worst gap " + worst.ToString("0.00") + ")");
            var kind = Resources.FindObjectsOfTypeAll<FallingCrate>().FirstOrDefault(c => !c.gameObject.scene.IsValid() && c.name == "Crate");
            var crate = Instantiate(kind.gameObject, new Vector3(0.3f, seal.transform.position.y + 5.5f, 0f), Quaternion.identity);
            yield return 0.25;
            float wide = crate != null ? crate.GetComponentInChildren<SpriteRenderer>().bounds.size.y : 0f;
            float penguin = penguins.Length > 0 ? penguins.Min(e => Picture(e.transform).size.y) : 0f;
            Check(wide > 0.3f && wide < penguin && crate.transform.Find("Glow") != null, "crates are smaller than a penguin, with a glow (" + wide.ToString("0.00") + ", the smallest penguin " + penguin.ToString("0.00") + ")");
            Shot("crate_glow");
            if (crate != null) Destroy(crate);

            // What comes out of them.
            var items = Resources.FindObjectsOfTypeAll<ItemDataScript>().Where(i => !i.gameObject.scene.IsValid() && i.itemType != ItemDrop.OBJECT_BUTTON
                && i.transform.root.GetComponent<ProjectileScript>() == null).Select(i => i.transform.root.gameObject).Distinct().ToArray();
            string list = ""; bool small = items.Length >= 4;
            var shown = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < items.Length; i++) shown.Add(Instantiate(items[i], new Vector3(-1.5f + 0.75f * i, seal.transform.position.y + 3.2f, 0f), Quaternion.identity));
            yield return 0.3;
            foreach (var it in shown)
            {
                if (it == null) continue;
                var size = it.GetComponentInChildren<SpriteRenderer>().bounds.size;
                float across = Mathf.Max(size.x, size.y);
                small &= across > 0.2f && across < 0.37f;
                list += " " + it.name.Replace("(Clone)", "") + " " + across.ToString("0.00");
            }
            Check(small, "items are small too (" + list + ")");
            Shot("items_small");
            // Small to look at, easy to grab: the part Sealy touches grows once a good item floats.
            var good = shown.FirstOrDefault(i => i != null && i.GetComponentInChildren<ItemDataScript>().itemType == ItemDrop.ITEM_ENERGY);
            foreach (var it in shown) if (it != null && it != good) Destroy(it);
            var touch = good != null ? good.GetComponentInChildren<BoxCollider2D>() : null;
            float inAir = touch != null ? touch.size.x : 0f;
            double until = Now + 4;
            while (Now < until && good != null && !good.GetComponent<ItemFloat>().InWater) yield return 0.05;
            Check(touch != null && inAir > 0f && touch.size.x > inAir * 1.3f, "a floating item is easier to grab (" + inAir.ToString("0.0") + " to " + (touch != null ? touch.size.x : 0f).ToString("0.0") + ")");
            if (good != null) Destroy(good);
        }

        // ---------------------------------------------------------------- bars, dial, joystick
        {
            var hud = GameHud.Instance;
            var screen = (RectTransform)hud.GetComponentInChildren<SafeArea>(true).transform;
            System.Func<Transform, float> height = t => Mathf.InverseLerp(screen.rect.yMin, screen.rect.yMax, screen.InverseTransformPoint(t.position).y);
            float health = height(hud.healthFill.parent), energy = height(hud.energyFill.parent);
            Check(health < 0.1f && energy < 0.1f, "health and energy are at the bottom (" + health.ToString("0.00") + ", " + energy.ToString("0.00") + " of the screen)");
            var hero = PlayerManagerScript.Instance;
            hero.EditPlayerHealth(true, 500f); hero.EditPlayerEnergy(true, 500f); yield return 1.5;
            Check(hud.healthFill.anchorMax.x > 0.99f && hud.energyFill.anchorMax.x > 0.9f, "both bars look full after a heal at full health (" + hud.healthFill.anchorMax.x.ToString("0.00") + ", " + hud.energyFill.anchorMax.x.ToString("0.00") + ")");
            var dial = SpeedDial.Instance;
            Check(dial != null && dial.Shown < 0.1f, "the speed dial shows a resting Sealy");
            float most = 0f; double until = Now + 1.2; bool pictured = false;
            while (Now < until)
            {
                Park();      // a ball that bounces into Sealy stops the swim
                seal.SetMoveInput(new Vector2(Now < until - 0.6 ? 1f : -1f, 0f)); yield return 0.0;
                if (dial != null) most = Mathf.Max(most, dial.Shown);
                if (!pictured && most > 0.8f) { pictured = true; Shot("speed_dial"); }
            }
            seal.ReleaseMoveInput();
            Check(most > 0.8f, "and fills up while swimming (" + most.ToString("0.00") + ")");

            bool shown = DragStick.ShowStick;
            var stick = FindFirstObjectByType<DragStick>();
            DragStick.ShowStick = true; yield return GameSeconds(0.8f);
            Check(stick.visual.alpha > 0.1f && stick.visual.alpha <= DragStick.HeldAlpha, "the joystick is see-through (" + stick.visual.alpha.ToString("0.00") + ")");
            DragStick.ShowStick = false; yield return GameSeconds(0.8f);
            float hidden = stick.visual.alpha;
            // The ball may just have scored a floor change: steering is off on purpose while the water rises.
            double free = Now, patience = Now + 20;
            while (Now < patience && Now < free + 0.3) { if (TapReceiver.gameInputBlocked || seal.InAir || !seal.CanSteer) free = Now; Park(); yield return 0.0; }
            seal.transform.position = new Vector3(0f, seal.transform.position.y, seal.transform.position.z);
            var finger = new PointerEventData(EventSystem.current) { pointerId = 7, position = RectTransformUtility.WorldToScreenPoint(null, stick.stickBase.position) };
            stick.Press(finger);
            finger.position += Vector2.right * 400f; stick.Drag(finger);
            float push = stick.Value.x, x0 = seal.transform.position.x;
            // By the game's own clock: a busy PC gives the game less than 0.4 s of play in 0.4 s.
            double real = Now; int frame = Time.frameCount;
            float stop = Time.time + 0.4f;
            while (Time.time < stop) { Park(); yield return 0.0; }
            float swam = seal.transform.position.x - x0;
            Note("0.4 s of play took " + (Now - real).ToString("0.00") + " s, " + (Time.frameCount - frame) + " frames");
            stick.Release();
            if (swam <= 0.2f) Note("steering: blocked " + TapReceiver.gameInputBlocked + ", held " + stick.Held + ", in air " + seal.InAir + ", stunned " + seal.Stunned);
            Check(hidden < 0.01f && push > 0.95f && swam > 0.2f, "JOYSTICK OFF: invisible, but dragging still steers (alpha " + hidden.ToString("0.00") + ", swam " + swam.ToString("0.0") + ")");
            Shot("joystick_off");
            DragStick.ShowStick = shown;
        }

        // ---------------------------------------------------------------- words
        {
            int at_once = 0, combos = 0;
            for (int i = 0; i < 7; i++)
            {
                Juice.BallHitBySealy(theBall); yield return 0.12;
                combos = FindObjectsByType<FloatingText>(FindObjectsSortMode.None).Count(t => t.GetComponent<TMPro.TextMeshPro>().text.StartsWith("COMBO"));
                at_once = Mathf.Max(at_once, combos);
            }
            Shot("combo");
            Check(at_once == 1, "seven hits in a row show one COMBO text at a time (" + at_once + ")");
            Check(!FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Any(p => p.name.StartsWith("Text Random")), "no comic words on screen");
        }

        // ---------------------------------------------------------------- the tall phone
        CameraFit.TestAspect = TallWidth / (float)TallHeight;
        foreach (int level in new[] { 1, 8, 12, 45 })
        {
            yield return Open(level);
            float half = Camera.main.orthographicSize * CameraFit.TestAspect;
            if (level == 45) Check(half >= 2.55f, "tall phone: both walls are on screen (" + half.ToString("0.00") + " of 2.50, camera " + Camera.main.orthographicSize.ToString("0.00") + ")");
            Shot("tall_L" + level.ToString("00"), TallWidth, TallHeight);
            var scaler = GameHud.Instance.GetComponentInParent<UnityEngine.UI.CanvasScaler>();
            if (level == 1) Check(scaler.matchWidthOrHeight < 0.01f, "tall phone: the bars are scaled to the screen's width");
            if (level == 12)
            {
                var food = GameUIManagerScript.Instance.tuffoodleftui;
                Check(food != null && food.color == Color.white && Mathf.Abs(food.rectTransform.anchoredPosition.x) < 1f, "FOOD LEFT looks like the other goal lines");
            }
            if (level == 45)
            {
                GameManagerScript.Instance.PauseToggle(); yield return 0.6;
                Shot("tall_pause", TallWidth, TallHeight);
                GameManagerScript.Instance.PauseToggle(); yield return 0.2;
            }
        }
        yield return Open(14);
        for (int i = 0; i < 20 && !FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Any(e => e.IsBoss); i++)
        {
            GameManagerScript.Instance.AddGameEndPoints(1);
            yield return 0.4;
        }
        double intro = Now + 10;
        while (Now < intro && GameObject.Find("BossIntro") == null) yield return 0.0;
        while (Now < intro && (GameObject.Find("BossIntro") != null || Time.timeScale < 0.5f)) yield return 0.0;
        yield return 1.0;
        float arena = Camera.main.orthographicSize;
        Check(arena > 5.8f && arena < 6.6f, "tall phone: the boss floor zooms out a little more (" + arena.ToString("0.00") + ")");
        Shot("tall_boss", TallWidth, TallHeight);
        Time.timeScale = 1f; SceneManager.LoadScene(SurvivalMode.SceneName); yield return 3.0;
        Shot("tall_survival", TallWidth, TallHeight);
        CameraFit.TestAspect = 0f;
    }
}
