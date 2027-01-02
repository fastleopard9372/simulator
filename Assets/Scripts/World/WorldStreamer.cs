using UnityEngine;
using UAVSimulator.Core;
using UAVSimulator.EnvironmentSystem;

namespace UAVSimulator.WorldSystem
{
    // Shows the world around the camera while the aircraft flies. Everything comes from Assets/World/World.asset;
    // this object only has to stand in the scene. The scene (0, 0) is at "Origin" in the world.
    public sealed class WorldStreamer : MonoBehaviour
    {
        public WorldData data;
        [Tooltip("Place of this scene in the world, in metres east and north of the drone port.")]
        public Vector2 origin;
        public EnvironmentWeather weather;
        [Tooltip("The camera. Empty = the main camera.")]
        public Transform viewer;
        [Tooltip("The aircraft. Only things around it are solid.")]
        public Transform aircraft;

        public WorldMap Map { get; private set; }
        public WorldRoads Roads { get { return roads; } }
        // Everything that this program has made.
        public Transform Made { get { return root; } }
        private Transform root;
        private WorldLand land;
        private WorldCity city;
        private WorldRoads roads;
        private WorldWoods woods;
        private WorldSolids solids;
        private int level = -1;

        // The finished world stays in the memory when a scene is closed. The menu and all flights use the same one, so it is built only once.
        private sealed class Kept
        {
            public WorldData data;
            public WorldStreamer owner;
            public Transform root;
            public WorldMap map;
            public WorldLand land;
            public WorldCity city;
            public WorldRoads roads;
            public WorldWoods woods;
            public WorldSolids solids;
        }
        private static Kept kept;

        // Distances for the graphics levels Low, Medium and High.
        private static readonly float[] Near = { 90f, 160f, 240f }, Trees = { 40f, 70f, 110f }, Cards = { 320f, 600f, 1000f }, Shadows = { 90f, 250f, 500f }, LeafShadows = { 0f, 160f, 320f },
            LowHouses = { 1200f, 2200f, 3500f }, Crowns = { 1300f, 2500f, 4000f }, Lamps = { 200f, 400f, 700f }, WoodTrees = { 14f, 24f, 40f }, FineLand = { 200f, 500f, 900f }, MiddleLand = { 1400f, 2600f, 4500f };

        private void Awake() { Build(); }

        // TREES and BUILDINGS in the settings file, 0 to 100. The editor preview always shows everything.
        private static float Share(string key) { return Application.isPlaying ? Mathf.Clamp01(SimulatorConfig.Number(key, 100f) * 0.01f) : 1f; }
        private static bool IsWanted(WorldMap map) { return map.trees == Share("TREES") && map.buildings == Share("BUILDINGS"); }

        // After a change of the settings file: builds the world again when it has to look different.
        public void Refresh()
        {
            if (root == null || !Application.isPlaying || IsWanted(Map)) return;
            root.gameObject.SetActive(false);
            Forget();
            root = null;
            Build();
            Vector3 camera = viewer == null ? Camera.main == null ? transform.position : Camera.main.transform.position : viewer.position;
            Show(camera - root.position, (aircraft == null ? camera : aircraft.position) - root.position, true);
            Resources.UnloadUnusedAssets();
        }

        public void Build()
        {
            if (root != null || data == null) return;
            Shader.SetGlobalTexture("_UavDetail", data.detail);
            Shader.SetGlobalVector("_UavWorldOrigin", new Vector4(origin.x, 0f, origin.y, 0f));
            if (Application.isPlaying && kept != null && kept.root != null && kept.data == data && IsWanted(kept.map)) { TakeKept(); return; }
            if (Application.isPlaying && kept != null) Forget();                // made from other files or settings
            root = new GameObject("World").transform;
            if (Application.isPlaying) DontDestroyOnLoad(root.gameObject); else root.SetParent(transform, false);
            root.position = new Vector3(-origin.x, 0f, -origin.y);
            Map = new WorldMap(data, Share("TREES"), Share("BUILDINGS"));
            land = new WorldLand(Map, root);
            roads = new WorldRoads(Map, root);
            city = new WorldCity(Map, root);
            woods = new WorldWoods(Map, roads, root);
            solids = new WorldSolids(Map, woods, root);
            if (data.landmarks != null) Instantiate(data.landmarks, root, false);
            SetLevel(weather == null ? 1 : (int)weather.graphicsPreset);
            if (!Application.isPlaying) return;
            kept = new Kept();
            kept.data = data; kept.owner = this; kept.root = root; kept.map = Map;
            kept.land = land; kept.city = city; kept.roads = roads; kept.woods = woods; kept.solids = solids;
        }

        // The world of the scene before this one, moved to the origin of this scene.
        private void TakeKept()
        {
            root = kept.root; Map = kept.map; land = kept.land; city = kept.city; roads = kept.roads; woods = kept.woods; solids = kept.solids;
            kept.owner = this;
            root.position = new Vector3(-origin.x, 0f, -origin.y);
            root.gameObject.SetActive(true);
            SetLevel(weather == null ? 1 : (int)weather.graphicsPreset);
        }

        private static void Forget()
        {
            if (kept.root != null) Remove(kept.root.gameObject);
            kept.woods.Release();
            kept.city.Release();
            kept = null;
        }

        private void SetLevel(int wanted)
        {
            level = wanted;
            Shader.SetGlobalFloat("_UavTreesLess", 1f - Map.trees);
            city.near = Near[level]; city.trees = Trees[level]; city.cards = Cards[level]; city.shadows = Shadows[level]; city.leafShadows = LeafShadows[level]; city.lamps = Lamps[level];
            city.lowHouses = LowHouses[level]; city.crowns = Crowns[level];
            land.near = FineLand[level]; land.middle = MiddleLand[level];
            woods.SetRange(Cards[level], WoodTrees[level]);
            Shader.SetGlobalFloat("_UavTreeNear", Trees[level]);
            Shader.SetGlobalFloat("_UavTreeRange", Cards[level]);
            Shader.SetGlobalFloat("_UavCrownRange", Crowns[level]);
        }

        // Makes everything around this place ready at once: at the start of a flight and after a restart.
        public void Prepare(Vector3 place)
        {
            Build();
            Show(place - root.position, place - root.position, true);
        }

        private void LateUpdate()
        {
            if (root == null) return;
            if (weather != null && (int)weather.graphicsPreset != level) SetLevel((int)weather.graphicsPreset);
            if (viewer == null && Camera.main != null) viewer = Camera.main.transform;
            if (viewer == null) return;
            Vector3 camera = viewer.position - root.position;
            Show(camera, aircraft == null ? camera : aircraft.position - root.position, false);
        }

        private void Show(Vector3 camera, Vector3 flying, bool all)
        {
            city.night = weather != null && weather.NightLights > 0f;
            land.Follow(camera, all);
            city.Follow(camera, all);
            woods.Follow(camera, all);
            solids.Follow(flying, all);
        }

        // ---- questions about the world, with places in this scene ----

        public Vector2 Place(Vector3 scene) { return new Vector2(scene.x + origin.x, scene.z + origin.y); }
        public float LandHeight(Vector3 scene) { return Map == null ? 0f : Map.Height(scene.x + origin.x, scene.z + origin.y); }
        // Metres to the edge of the world. Negative = outside.
        public float EdgeDistance(Vector3 scene)
        {
            Vector2 p = Place(scene);
            return Mathf.Min(Mathf.Min(p.x - WorldData.West, WorldData.West + WorldData.Size - p.x), Mathf.Min(p.y - WorldData.South, WorldData.South + WorldData.Size - p.y));
        }

        private void OnDestroy()
        {
            if (kept == null || kept.root != root) { if (woods != null) woods.Release(); return; }
            if (kept.owner == this && root != null) root.gameObject.SetActive(false);        // waits for the next scene
        }

        // Works while playing and in the editor.
        public static void Remove(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Destroy(thing); else DestroyImmediate(thing);
        }
    }
}
