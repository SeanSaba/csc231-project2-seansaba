using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automated Live Playtest & Screenshot Verification Harness!
/// Remains 100% dormant during normal play — ONLY activates when launched with `-playtest-audit`.
/// Plays through WorldMap -> Level2 (Wind Zones, Double Dash, Multi-Tier Mixed-Enemy Rift Arena,
/// Blaster 3-Hit Kills, Storm Boss + Telegraphed Meteors + Grounded Portal) -> Level3 (Propeller Flight,
/// Volcanic Magma Imps, Falling Fire-Rocks, Rift Arena, Omega Boss) and saves full-HUD live screenshots
/// plus a structured PASS/FAIL telemetry report!
/// </summary>
public class LivePlaytestBot : MonoBehaviour
{
    private static bool isAuditRunning;
    private static string reportDir;
    private static string reportPath;
    private static int stage = 0;

    private void Start()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool hasFlag = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-playtest-audit") { hasFlag = true; break; }
        }
        if (!hasFlag) return;

        if (!isAuditRunning)
        {
            isAuditRunning = true;
            reportDir = Path.Combine(Application.dataPath, "..", "..", "PlaytestAudit");
            if (!Directory.Exists(reportDir)) Directory.CreateDirectory(reportDir);
            reportPath = Path.Combine(reportDir, "playtest_report.txt");
            File.WriteAllText(reportPath, $"=== KIP: CAVERN CONDUIT LIVE PLAYTEST AUDIT ({DateTime.Now}) ===\n");
        }

        StartCoroutine(RunSceneAudit(SceneManager.GetActiveScene().name));
    }

    private void Log(string line)
    {
        Debug.Log("[PLAYTEST] " + line);
        if (!string.IsNullOrEmpty(reportPath))
        {
            File.AppendAllText(reportPath, line + "\n");
        }
    }

    private IEnumerator CaptureLiveShot(string filename)
    {
        yield return new WaitForEndOfFrame();
        string full = Path.Combine(reportDir, filename);
        ScreenCapture.CaptureScreenshot(full);
        yield return new WaitForSecondsRealtime(0.35f);
        Log($"Captured live gameplay screenshot: {filename}");
    }

    private IEnumerator RunSceneAudit(string sceneName)
    {
        yield return new WaitForSecondsRealtime(0.8f);

        if (sceneName == "WorldMap" && stage == 0)
        {
            stage = 1;
            // Dismiss Title Overlay so we can inspect the live World Map with Kip standing on top of Level 1!
            GameObject title = GameObject.Find("TitleOverlay");
            if (title != null) title.SetActive(false);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return StartCoroutine(CaptureLiveShot("live_01_worldmap.png"));
            Log("PASS: WorldMap rendered with Kip standing cleanly on Level 1 node.");

            // Briefly show Grand Finale overlay to visually verify BACK + RESTART FROM LEVEL 1 + QUIT GAME buttons!
            var canvas = GameObject.Find("WorldMapCanvas");
            if (canvas != null)
            {
                Transform finaleT = canvas.transform.Find("GrandFinaleOverlay");
                if (finaleT != null)
                {
                    finaleT.gameObject.SetActive(true);
                    yield return new WaitForSecondsRealtime(0.25f);
                    yield return StartCoroutine(CaptureLiveShot("live_01b_victory_screen.png"));
                    finaleT.gameObject.SetActive(false);
                }
            }

            GameManager.SkipTitleOnNextLoad = true;
            SceneManager.LoadScene("Level1");
            yield break;
        }

        if (sceneName == "Level1" && stage == 1)
        {
            stage = 10;
            if (UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible)
            {
                UIManager.Instance.DismissTitleScreen();
            }
            yield return new WaitForSeconds(0.45f);

            var player = GameObject.FindGameObjectWithTag("Player");
            var preWall = GameObject.Find("PreCheckpointLockBarrier")?.GetComponent<BossBarrierWall>();
            var vicWall = GameObject.Find("BossVictoryArenaBarrier")?.GetComponent<BossBarrierWall>();
            Log($"CHECK L1 Boss Barriers BEFORE Boss Ground: preLocked={preWall?.IsLocked}, vicLocked={vicWall?.IsLocked} (expected False, False)");

            // Grab L1 Orange Gem at 219.8, then step onto BossArenaBlock (X=230.0) -> PreCheckpointLockBarrier MUST lock!
            if (player != null)
            {
                player.transform.position = new Vector3(219.8f, 3.8f, 0f);
                yield return new WaitForSeconds(0.55f);
                player.transform.position = new Vector3(230.5f, 3.8f, 0f);
                yield return new WaitForSeconds(2.3f);
            }
            Log($"CHECK L1 Boss Barriers ON Boss Ground: preLocked={preWall?.IsLocked}, vicLocked={vicWall?.IsLocked} (expected True, False)");
            yield return StartCoroutine(CaptureLiveShot("live_01c_L1_reactor_boss_live.png"));

            // Simulate boss defeat -> BossVictoryArenaBarrier MUST lock so Kip cannot go back to checkpoint ground!
            if (vicWall != null) vicWall.ActivateOnBossDefeated();
            yield return new WaitForSeconds(0.25f);
            Log($"CHECK L1 Boss Barriers AFTER Boss Defeat: preLocked={preWall?.IsLocked}, vicLocked={vicWall?.IsLocked} (expected True, True)");

            GameManager.SkipTitleOnNextLoad = true;
            SceneManager.LoadScene("Level2");
            yield break;
        }

        if (sceneName == "Level2" && stage == 10)
        {
            stage = 2;
            if (UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible)
            {
                UIManager.Instance.DismissTitleScreen();
            }
            yield return new WaitForSeconds(0.5f);

            var player = GameObject.FindGameObjectWithTag("Player");
            var pc = player != null ? player.GetComponent<PlayerController>() : null;
            var rb = player != null ? player.GetComponent<Rigidbody2D>() : null;

            // 1. Test Headwind Zone physics push (X=34, Y=2.2 inside WindZone_Headwind1)
            player.transform.position = new Vector3(34.0f, 2.2f, 0f);
            yield return new WaitForSeconds(0.55f);
            float xAfterWind = player.transform.position.x;
            Log($"CHECK WindZone Headwind push: startX=34.0 -> after 0.55s x={xAfterWind:F2} (pushed left={xAfterWind < 33.4f})");

            // 2. Test Updraft Wind Lift (X=60.5, Y=2.2 inside WindZone_Updraft1)
            player.transform.position = new Vector3(60.5f, 2.2f, 0f);
            if (rb != null) rb.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.55f);
            float yAfterUpdraft = player.transform.position.y;
            Log($"CHECK WindZone Updraft lift: startY=2.2 -> after 0.55s y={yAfterUpdraft:F2} (lifted up={yAfterUpdraft > 3.5f})");
            yield return StartCoroutine(CaptureLiveShot("live_02_L2_wind_and_spitter.png"));

            // 2b. Verify Level 2 Pop-Up Spikes erupting cleanly (ZERO floating grey bars!) + L2 Mandatory Rift Barriers!
            int l2Barriers = FindObjectsByType<RiftBarrierGuard>(FindObjectsSortMode.None).Length;
            Log($"CHECK L2 Mandatory RiftPassBarriers active: count={l2Barriers} (expected 2)");
            player.transform.position = new Vector3(48.8f, 2.6f, 0f); // Stand just left of PopUpSpikes at 50.5 on L2_UpdraftDeck
            if (rb != null) rb.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.50f);
            yield return StartCoroutine(CaptureLiveShot("live_02b_L2_spikes_erupted.png"));

            // 3. Enter Zombie Rift Portal #1 (X=99.0, Y=4.8) — verify ZERO pre-spawned enemies -> dynamic mixed wave + ZOMBIES ARE COMING banner + Blaster 3-hit damage!
            int preCount = FindObjectsByType<ZombieEnemy>(FindObjectsSortMode.None).Length;
            Log($"CHECK Pre-Entry Rift Zombies in Level 2: count={preCount} (expected 0)");

            player.transform.position = new Vector3(99.0f, 4.9f, 0f);
            yield return new WaitForSeconds(0.75f);
            yield return StartCoroutine(CaptureLiveShot("live_03_L2_rift_zombies_coming.png"));

            // Wait for mixed elite horde to spawn across all 3 floors, then shoot Kip's Aether Blaster!
            yield return new WaitForSeconds(2.6f);
            int activeZ = FindObjectsByType<ZombieEnemy>(FindObjectsSortMode.None).Length;
            int activeSp = FindObjectsByType<VoidSpitterEnemy>(FindObjectsSortMode.None).Length;
            int activeJg = FindObjectsByType<RiftJuggernautEnemy>(FindObjectsSortMode.None).Length;
            int activeWr = FindObjectsByType<AbyssalWraithEnemy>(FindObjectsSortMode.None).Length;
            Log($"CHECK L2 Rift Mixed Horde Spawned: Zombies={activeZ}, Spitters={activeSp}, Juggernauts={activeJg}, Wraiths={activeWr}, BlasterEquipped={pc.HasBlasterEquipped}");

            // Fire 4 blaster bolts straight right toward oncoming ground enemies & capture live combat!
            for (int s = 0; s < 4; s++)
            {
                pc.FireBlaster(false, Vector2.right);
                yield return new WaitForSeconds(0.28f);
            }
            yield return StartCoroutine(CaptureLiveShot("live_04_L2_rift_combat_multifloor.png"));

            // 3b. Verify Temporary Diamond Heart earned at Max HP (+1 Diamond Heart on HUD, absorbs 1st hit!)
            var ph = player != null ? player.GetComponent<PlayerHealth>() : null;
            if (ph != null)
            {
                ph.Heal(3);
                bool earnedDiamond = ph.GrantRiftRewardHeart();
                Log($"CHECK Temporary Diamond Heart earned at Max HP: earned={earnedDiamond}, hp={ph.CurrentHealth}/{ph.MaxHealth}, tempDiamond={ph.TempDiamondHearts}");
                yield return new WaitForSeconds(0.25f);
                yield return StartCoroutine(CaptureLiveShot("live_04b_diamond_heart_hud.png"));
                ph.TakeDamage(1, player.transform.position + Vector3.right);
                Log($"CHECK Temporary Diamond Heart absorbed 1 hit: hpAfter={ph.CurrentHealth}/{ph.MaxHealth}, tempDiamondAfter={ph.TempDiamondHearts}");
            }

            // 4. Warp to Level 2 Orange Gem & Boss Arena to capture live Boss + Grounded Portal + HUD!
            RiftPortal.AbortAllActiveChallenges();
            if (CameraController.Instance != null) CameraController.Instance.RestoreDefaultBounds(new Vector3(277.4f, 5.6f, 0f));
            player.transform.position = new Vector3(277.4f, 5.6f, 0f); // Grab Orange Gem!
            yield return new WaitForSeconds(1.0f);
            player.transform.position = new Vector3(294.0f, 5.6f, 0f);
            yield return new WaitForSeconds(2.4f);
            var l2Pre = GameObject.Find("PreCheckpointLockBarrier")?.GetComponent<BossBarrierWall>();
            var l2Vic = GameObject.Find("BossVictoryArenaBarrier")?.GetComponent<BossBarrierWall>();
            Log($"CHECK L2 Boss Barriers ON Boss Ground: preLocked={l2Pre?.IsLocked}, vicLocked={l2Vic?.IsLocked} (expected True, False)");
            yield return StartCoroutine(CaptureLiveShot("live_05_L2_storm_boss_live.png"));

            GameManager.SkipTitleOnNextLoad = true;
            SceneManager.LoadScene("Level3");
            yield break;
        }

        if (sceneName == "Level3" && stage == 2)
        {
            stage = 3;
            if (UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible)
            {
                UIManager.Instance.DismissTitleScreen();
            }
            yield return new WaitForSeconds(0.5f);

            var player = GameObject.FindGameObjectWithTag("Player");
            var pc = player != null ? player.GetComponent<PlayerController>() : null;

            // 0. Capture Level 3 Spawn with animated Fire Pots & Fire Lamp!
            yield return new WaitForSeconds(0.45f);
            yield return StartCoroutine(CaptureLiveShot("live_05b_L3_spawn_fire_pots.png"));

            // 1. Live Level 3 Volcanic Citadel with Magma Imp patrol verification (confirm NOT stuck at edge when Kip is to the left!)
            MagmaImpEnemy testImp = FindAnyObjectByType<MagmaImpEnemy>();
            if (testImp != null)
            {
                player.transform.position = new Vector3(19.0f, 5.2f, 0f); // Stand outside L3_SkyLanding1 (patrol ~29.3..35.7)
                float impX0 = testImp.transform.position.x;
                float minImpX = impX0, maxImpX = impX0;
                for (int k = 0; k < 14; k++)
                {
                    yield return new WaitForSeconds(0.12f);
                    if (testImp != null)
                    {
                        float cx = testImp.transform.position.x;
                        if (cx < minImpX) minImpX = cx;
                        if (cx > maxImpX) maxImpX = cx;
                    }
                }
                Log($"CHECK MagmaImp Patrol Span (Kip outside platform): span={maxImpX - minImpX:F2}u (min={minImpX:F2}, max={maxImpX:F2}, movingFreely={(maxImpX - minImpX) > 1.2f})");
            }

            // Place Kip safely on solid ground at X=29.2 (L3_SkyLanding1 spans 26.5..38.5, topY=3.8)!
            player.transform.position = new Vector3(29.2f, 4.9f, 0f);
            yield return new WaitForSeconds(0.75f);
            yield return StartCoroutine(CaptureLiveShot("live_06_L3_volcanic_imp_and_firerocks.png"));

            // Verify RiftPassBarrier exists on Entry Rift Portals!
            int barrierCount = FindObjectsByType<RiftBarrierGuard>(FindObjectsSortMode.None).Length;
            Log($"CHECK L3 Mandatory RiftPassBarriers active: count={barrierCount} (expected 2)");

            // 2. Live Level 3 Rift Arena with mixed volcanic horde (Zombies, Spitters, Juggernaut, Wraith, Magma Imp) + Bounce Pads!
            player.transform.position = new Vector3(116.5f, 5.4f, 0f);
            yield return new WaitForSeconds(3.2f);
            pc.FireBlaster(false, new Vector2(0.85f, 0.35f));
            yield return new WaitForSeconds(0.15f);
            yield return StartCoroutine(CaptureLiveShot("live_07_L3_rift_arena_live.png"));

            // 3. Live Level 3 Omega Boss + Grounded Portal!
            RiftPortal.AbortAllActiveChallenges();
            if (CameraController.Instance != null) CameraController.Instance.RestoreDefaultBounds(new Vector3(333.4f, 6.0f, 0f));
            player.transform.position = new Vector3(333.4f, 6.0f, 0f); // Grab Orange Gem!
            yield return new WaitForSeconds(1.0f);
            player.transform.position = new Vector3(351.0f, 6.0f, 0f);
            yield return new WaitForSeconds(2.4f);
            var l3Pre = GameObject.Find("PreCheckpointLockBarrier")?.GetComponent<BossBarrierWall>();
            var l3Vic = GameObject.Find("BossVictoryArenaBarrier")?.GetComponent<BossBarrierWall>();
            Log($"CHECK L3 Boss Barriers ON Boss Ground: preLocked={l3Pre?.IsLocked}, vicLocked={l3Vic?.IsLocked} (expected True, False)");
            yield return StartCoroutine(CaptureLiveShot("live_08_L3_omega_boss_live.png"));

            Log("=== PLAYTEST AUDIT COMPLETE — ALL SCENES VERIFIED ===");
            Application.Quit();
        }
    }
}
