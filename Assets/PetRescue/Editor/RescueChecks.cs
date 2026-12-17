using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PetRescue;

public static class RescueChecks
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/PetRescue.unity");
        SessionState.SetBool("RescueChecks", true);
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (!SessionState.GetBool("RescueChecks", false)) return;
        SessionState.EraseBool("RescueChecks");
        SaveData.Key = "PetRescue.Check." + System.Guid.NewGuid().ToString("N");
        EditorApplication.update += WaitForMenu;
    }

    static void WaitForMenu()
    {
        var g = GameManager.Instance;
        if (!EditorApplication.isPlaying || g == null || !g.Surfaces.IsFallback) return;
        EditorApplication.update -= WaitForMenu;

        // Use the surface as host: starting a chapter cancels game manager coroutines.
        g.Surfaces.StartCoroutine(Check(g));
    }

    static void Require(bool ok, string name)
    {
        if (!ok) { Debug.LogError("[CHECK] FAIL " + name); EditorApplication.Exit(1); }
        else Debug.Log("[CHECK] PASS " + name);
    }

    static IEnumerator Check(GameManager g)
    {
        yield return null;
        typeof(GameManager).GetProperty("Save").SetValue(g, SaveData.Load());
        Require(g.Save.unlocked == 1, "isolated save");
        Time.timeScale = 4;
        Random.InitState(531);
        g.Cam.GetComponent<FallbackCameraController>().enabled = false;
        var walls = (System.Collections.Generic.List<SurfaceProvider.Area>)g.Surfaces.Walls;
        var marker = new GameObject("Test wall").transform;
        marker.rotation = Quaternion.Euler(90,0,0);
        walls.Add(new SurfaceProvider.Area { Transform = marker, Polygon = new[] {
            new Vector2(-1,-1), new Vector2(-1,1), new Vector2(1,1), new Vector2(1,-1) } });
        Require(!g.Surfaces.CanReach(Vector3.back, Vector3.forward), "wall blocks crossing");
        Require(g.Surfaces.CanReach(new Vector3(2,0,-1),new Vector3(2,0,1)), "open passage");
        walls.Clear();
        Object.Destroy(marker.gameObject);
        for (int angle = 0; angle <= 90; angle += 30)
        {
            var box = ModelBuilder.BuildProp(PropKind.Box, g.transform, Vector3.zero, Quaternion.Euler(0,angle,0));
            Require(Mathf.Abs(box.GetComponent<BoxCollider>().size.x - 0.35f)<0.001f, "box width " + angle);
            Object.Destroy(box.gameObject);
        }
        var advance = typeof(GameUI).GetMethod("AdvanceStory", Hidden);
        var stock = typeof(GameManager).GetField("treats", Hidden);
        var screen = new Vector2(Screen.width, Screen.height) * 0.5f;
        for (int i = 0; i < 5; i++)
        {
            g.StartChapter(i);
            foreach (var line in LevelDatabase.Chapters[i].Intro) advance.Invoke(g.UI, null);
            yield return null;
            Require(g.IsPlaying && g.Pets.Count > 0, "chapter " + (i+1));
            bool visible = true;
            for (int j = 0; j < 80; j++)
            {
                foreach (var p in g.Pets)
                {
                    var v = g.Cam.WorldToViewportPoint(p.Center);
                    if (v.z <= 0 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1)
                    {
                        if (visible) Debug.Log("[CHECK] outside " + p.name + " " + v);
                        visible = false;
                    }
                    if (p is BirdPet && p.AcceptsApple) Require(false, "bird rejects apples");
                }
                yield return new WaitForSeconds(0.08f);
            }
            Require(visible, "pets on screen " + (i+1));
            if (i == 0)
            {
                g.Cam.transform.rotation = Quaternion.Euler(35,0,0);
                Require(g.Surfaces.RaycastScreen(screen, out var hit), "floor");
                foreach (var prop in Object.FindObjectsByType<HidingProp>(FindObjectsSortMode.None))
                    prop.transform.position = hit + Vector3.left * 1.5f;
                var dog = g.Pets.Find(p => p is PuppyPet);
                foreach (var pet in g.Pets)
                    pet.transform.position = hit + Vector3.left * 1.45f;
                dog.transform.position = hit + Vector3.right * 0.65f;
                typeof(Pet).GetProperty("State").SetValue(dog, PetState.Hidden);
                dog.SetReveal(0);
                var track = typeof(GameManager).GetMethod("SetTrackingLost", Hidden);
                track.Invoke(g, new object[]{true});
                g.ThrowTreat();
                g.UseHint();
                Require(g.IsPaused && Time.timeScale == 0 && Object.FindFirstObjectByType<Treat>() == null
                    && (int)typeof(GameManager).GetField("hints", Hidden).GetValue(g) == 3, "tracking loss");
                g.SetPaused(true);
                track.Invoke(g, new object[]{false});
                Require(g.IsPaused, "manual pause survives tracking recovery");
                g.SetPaused(false);
                g.ThrowTreat();
                g.ThrowTreat();
                yield return null;
                Require(Object.FindObjectsByType<Treat>(FindObjectsSortMode.None).Length == 1, "double throw");
                var t = Object.FindFirstObjectByType<Treat>();
                Require(t != null && (int)stock.GetValue(g) == 3, "no early debit");
                g.SetPaused(true);
                yield return new WaitForSecondsRealtime(0.2f);
                g.SetPaused(false);
                Time.timeScale = 2;
                yield return new WaitForSeconds(0.4f);
                Require(t != null && t.Landed && Vector3.Distance(t.transform.position,hit)<0.01f, "landing");
                yield return new WaitForSeconds(2);
                Require(t == null && (int)stock.GetValue(g) == 2, "one debit");
                g.Cam.transform.rotation = Quaternion.Euler(-30,0,0);
                g.ThrowTreat();
                Require((int)stock.GetValue(g) == 2, "miss");
                g.Cam.transform.rotation = Quaternion.Euler(20,0,0);
            }
            Time.timeScale = 4;
            if (i == 2 || i == 3)
            {
                var shy = g.Pets.Find(p => p is HedgehogPet) as HedgehogPet;
                Require(shy != null && shy.IsInside, "hidden in bush");
                g.Cam.transform.rotation = Quaternion.Euler(35,0,0);
                Require(g.Surfaces.RaycastScreen(screen, out var food), "food target");
                foreach (var prop in Object.FindObjectsByType<HidingProp>(FindObjectsSortMode.None))
                    prop.transform.position = food + Vector3.left * 1.3f;
                shy.transform.position = food + Vector3.left * 1.3f;
                g.ThrowTreat();
                Require(!shy.IsInside, "apple unlocks bush");
                var discarded = Object.FindFirstObjectByType<Treat>();
                Object.Destroy(discarded.gameObject);
                yield return new WaitForSeconds(0.5f);
                Require((int)stock.GetValue(g) == LevelDatabase.Chapters[i].Treats, "discard is free");
                g.Cam.transform.rotation = Quaternion.Euler(20,0,0);
            }
            if (i == 4)
            {
                var boss = g.Pets.Find(p => p is InkBlotBoss);
                for (int strike = 0; strike < 3; strike++)
                {
                    float deadline = Time.time + 3;
                    while (!boss.CanBeRevealedNow && Time.time < deadline) yield return null;
                    boss.UpdateReveal(true, 5);
                    boss.OnTapped();
                    yield return new WaitForSeconds(1.3f);
                }
                Require(g.Save.bossDefeated && g.Pets.Count == 4, "three hits and all captives");
            }
            foreach (var pet in g.Pets.ToArray())
            {
                for (int attempt = 0; attempt < 3 && pet.State == PetState.Hidden; attempt++)
                    pet.UpdateReveal(true, 6);
                pet.OnTapped();
                pet.OnTapped();
            }
            yield return new WaitForSeconds(5);
            var saved = SaveData.Load();
            Require(!g.IsPlaying && saved.unlocked == i + 2 && saved.stars[i] > 0, "progress " + (i+1));
            g.ShowMenu();
            Time.timeScale = 4;
            yield return null;
        }
        var a = ModelBuilder.BuildTreat(g.transform);
        a.Drop(Vector3.zero);
        yield return new WaitForSeconds(26);
        Require(a != null && a.Landed && a.transform.position == Vector3.zero, "no timeout");
        Require(SaveData.Load().FreePlayUnlocked, "free play unlocked");
        g.ContinueGame();
        for (int i = 0; i < 3; i++) advance.Invoke(g.UI, null);
        yield return null;
        Require(g.IsPlaying && g.Pets.Count == 4, "free play start");
        g.SetPaused(true);
        g.ShowMenu();
        Require(!g.IsPlaying && !g.IsPaused && Time.timeScale == 1, "exit pause");
        PlayerPrefs.DeleteKey(SaveData.Key);
        PlayerPrefs.Save();
        Debug.Log("[CHECK] COMPLETE");
        EditorApplication.Exit(0);
    }
}
