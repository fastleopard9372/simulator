using System.IO;
using UnityEditor;
using UnityEngine;
using UAVSimulator.AnimationSystem;

// Creates the first version of the dust and smoke as Assets/Resources/Effects/FlightEffects.prefab.
// An existing prefab is never changed: edit it by hand, or delete it to get this version again.
internal static class EffectsBuilder
{
    public const string PrefabPath = "Assets/Resources/Effects/FlightEffects.prefab";
    private const string Textures = "Assets/Textures/Effects/", Materials = "Assets/Materials/Effects/";

    public static void CreateIfMissing()
    {
        Folder("Assets/Resources", "Effects");
        WeatherMaterials();
        if (File.Exists(PrefabPath)) return;
        GameObject root = new GameObject("FlightEffects");
        AircraftEffects effects = root.AddComponent<AircraftEffects>();
        Material puff = SmokeMaterial();

        // Blown outwards along the ground by the propellers.
        effects.dust = Particles(root, "Dust", puff, new Color(0.76f, 0.72f, 0.64f, 0.40f), new Color(0.82f, 0.79f, 0.72f, 0.70f), 220);
        Motion(effects.dust, 0.9f, 1.7f, 2.0f, 4.2f, 0.6f, 1.2f, 2.6f);
        Shape(effects.dust, ParticleSystemShapeType.CircleEdge, 1.1f, 0f);
        ParticleSystem.LimitVelocityOverLifetimeModule slow = effects.dust.limitVelocityOverLifetime;
        slow.enabled = true; slow.limit = 0.5f; slow.dampen = 0.09f;

        // From the wheels or feet when they touch the ground.
        effects.touchdown = Particles(root, "Touchdown", puff, new Color(0.82f, 0.82f, 0.82f, 0.40f), new Color(0.90f, 0.90f, 0.90f, 0.70f), 80);
        Motion(effects.touchdown, 0.8f, 1.6f, 0.7f, 2.2f, 0.35f, 0.75f, 2.8f);
        Shape(effects.touchdown, ParticleSystemShapeType.CircleEdge, 0.5f, 0f);

        // After a crash, until the restart.
        effects.smoke = Particles(root, "Smoke", puff, new Color(0.16f, 0.16f, 0.17f, 0.45f), new Color(0.32f, 0.32f, 0.33f, 0.6f), 70);
        Motion(effects.smoke, 2.4f, 4f, 0.8f, 1.7f, 0.5f, 1f, 3.2f);
        Shape(effects.smoke, ParticleSystemShapeType.Cone, 0.3f, 9f);

        PrefabUtility.CreatePrefab(PrefabPath, root);
        Object.DestroyImmediate(root);
        Debug.Log("Created " + PrefabPath);
    }

    // Rain, snow, drops on the lens, and the shadow of the aircraft. The program loads them by their names.
    private static void WeatherMaterials()
    {
        Material rain = Look("Rain", "Falling"), snow = Look("Snow", "Falling");
        if (rain != null) { rain.SetFloat("_Width", 0.0035f); rain.SetFloat("_Strength", 0.42f); rain.SetFloat("_Exposure", 0.022f); }
        if (snow != null) { snow.SetFloat("_Width", 0.011f); snow.SetFloat("_Strength", 0.9f); snow.SetFloat("_Exposure", 0.010f); snow.SetFloat("_Swirl", 0.35f); snow.SetColor("_Color", new Color(1.1f, 1.1f, 1.12f)); }
        Look("LensDrops", "Lens Drops");
        Look("AircraftShadow", "Aircraft Shadow");
        // Pictures of the two cameras on the aircraft. The normal values of the shader are those of a good digital camera.
        Look("OnboardPicture", "../Camera Picture");
        Material fpv = Look("FpvPicture", "../Camera Picture");
        if (fpv == null) return;
        fpv.SetFloat("_Bend", 0.32f); fpv.SetFloat("_Edge", 0.5f); fpv.SetFloat("_Fringe", 0.003f); fpv.SetFloat("_Glare", 1.3f);
        fpv.SetFloat("_Contrast", 0.35f); fpv.SetFloat("_Colour", 0.92f); fpv.SetFloat("_Grain", 0.035f); fpv.SetFloat("_Exposure", 0.7f);
        fpv.SetFloat("_Shutter", 1.5f); fpv.SetFloat("_Rolling", 1.4f); fpv.SetFloat("_Jello", 1f); fpv.SetFloat("_Range", 4000f); fpv.SetFloat("_Analog", 1f);
    }

    // Returns the material only when it is new.
    private static Material Look(string name, string shader)
    {
        string path = "Assets/Resources/Effects/" + name + ".mat";
        if (File.Exists(path)) return null;
        Material look = new Material(Shader.Find(shader.StartsWith("../") ? "UAV Simulator/" + shader.Substring(3) : "UAV Simulator/World/" + shader));
        AssetDatabase.CreateAsset(look, path);
        return look;
    }

    private static ParticleSystem Particles(GameObject root, string name, Material material, Color from, Color to, int most)
    {
        GameObject holder = new GameObject(name);
        holder.transform.SetParent(root.transform, false);
        holder.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);          // the shapes point upwards
        ParticleSystem particles = holder.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = most;
        main.startColor = new ParticleSystem.MinMaxGradient(from, to);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;                                                // set by AircraftEffects during the flight
        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient visible = new Gradient();
        visible.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.5f, 0.55f), new GradientAlphaKey(0f, 1f) });
        fade.color = visible;
        ParticleSystem.RotationOverLifetimeModule turn = particles.rotationOverLifetime;
        turn.enabled = true;
        turn.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        ParticleSystem.TextureSheetAnimationModule pictures = particles.textureSheetAnimation;      // one of four puffs
        pictures.enabled = true;
        pictures.numTilesX = 2; pictures.numTilesY = 2;
        pictures.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 0.999f);
        pictures.cycleCount = 1;
        ParticleSystemRenderer renderer = holder.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return particles;
    }

    // growth: size at the end compared with the start.
    private static void Motion(ParticleSystem particles, float shortest, float longest, float slowest, float fastest, float smallest, float largest, float growth)
    {
        ParticleSystem.MainModule main = particles.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(shortest, longest);
        main.startSpeed = new ParticleSystem.MinMaxCurve(slowest, fastest);
        main.startSize = new ParticleSystem.MinMaxCurve(smallest, largest);
        main.gravityModifier = -0.015f;                                            // rises a little
        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(growth, new AnimationCurve(new Keyframe(0f, 1f / growth), new Keyframe(1f, 1f)));
    }

    private static void Shape(ParticleSystem particles, ParticleSystemShapeType type, float radius, float angle)
    {
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = type;
        shape.radius = radius;
        shape.angle = angle;
    }

    // ---- materials ----

    private static Material SmokeMaterial()
    {
        const string path = Materials + "Smoke.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Folder("Assets/Materials", "Effects");
        material = new Material(Shader.Find("UAV Simulator/World/Puff"));
        material.mainTexture = Texture("Smoke.png");
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // Light that seems to shine out of a lamp.
    public static Material Glow(string name, Color colour)
    {
        string path = Materials + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Folder("Assets/Materials", "Effects");
        material = new Material(Shader.Find("Particles/Additive"));
        material.mainTexture = Texture("Glow.png");
        material.SetColor("_TintColor", colour * 0.5f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Texture2D Texture(string file)
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + file);
        if (texture == null) throw new IOException("Missing effect texture: " + Textures + file);
        return texture;
    }

    private static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
