using UnityEngine;

// Entry point. Attach this to one empty GameObject in a new 2D scene and press Play.
// It creates the camera, world, station, vehicle and HUD at runtime, so no other setup is needed.
public class GameBootstrap : MonoBehaviour
{
    public int Seed = 42;

    Camera cam;
    WorldGrid world;
    PlayerVehicle player;
    GameHUD hud;

    void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;

        cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.78f, 1f);
        cam.transform.position = new Vector3(0f, 2f, -10f);

        var worldGo = new GameObject("World");
        world = worldGo.AddComponent<WorldGrid>();
        world.Generate(Seed);

        // Surface station: drawn sprite, 5 x 5.5 world units
        var stationGo = new GameObject("Surface Station");
        stationGo.transform.position = new Vector3(0f, 3.25f, 0f);
        var ssr = stationGo.AddComponent<SpriteRenderer>();
        ssr.sprite = TileArt.Station();
        ssr.sortingOrder = -1;

        // Vehicle
        var pGo = new GameObject("Vehicle");
        pGo.transform.position = new Vector3(0f, SurfaceStation.SpawnY, 0f);
        var psr = pGo.AddComponent<SpriteRenderer>();
        psr.sprite = TileArt.Vehicle();
        psr.sortingOrder = 5;
        player = pGo.AddComponent<PlayerVehicle>();
        player.World = world;

        // HUD
        var hudGo = new GameObject("HUD");
        hud = hudGo.AddComponent<GameHUD>();
        hud.Player = player;
        player.Notify = hud.Notify;
        player.LoadProgress();
        Transmissions.Once("intro", hud.Notify);
    }

    void Update()
    {
        Vector2 keys = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        player.MoveInput = Vector2.ClampMagnitude(keys + hud.TouchMove, 1f);
    }

    void LateUpdate()
    {
        Vector3 p = player.transform.position;
        float halfW = cam.orthographicSize * cam.aspect;
        float x = Mathf.Clamp(p.x, -WorldGrid.Width / 2f + halfW, WorldGrid.Width / 2f - halfW);
        float y = Mathf.Clamp(p.y, -WorldGrid.Depth + cam.orthographicSize, 8f);
        cam.transform.position = new Vector3(x, y, -10f);
    }
}
