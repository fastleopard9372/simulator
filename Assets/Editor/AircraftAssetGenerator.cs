using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UAVSimulator.Aircraft;
using UAVSimulator.AnimationSystem;
using UAVSimulator.FlightPhysics;

public static class AircraftAssetGenerator
{
    private static readonly string[] Ids = { "D01", "D02", "D03", "D04", "A01", "A02", "A03", "A04" };
    private static readonly string[] Names = {
        "CameraDrone", "FpvRacer", "InspectionDrone", "TrainingDrone",
        "SurveyAircraft", "ResearchAircraft", "FlyingWing", "VtolAircraft"
    };
    private static readonly int[] SelectedIndices = { 0, 4, 7 };
    private const string MeshFolder = "Assets/Models/GeneratedGeometry";
    private static readonly string[] ShapeNames = { "Box", "Sphere", "Cylinder", "Torus", "Led" };

    [MenuItem("UAV Simulator/Generate Aircraft Models")]
    public static void GenerateModels() { GenerateAll(); }

    [MenuItem("UAV Simulator/Generate Aircraft Prefabs")]
    public static void GeneratePrefabs() { GenerateAll(); }

    [MenuItem("UAV Simulator/Generate Textures")]
    public static void GenerateTextures()
    {
        EnsureFolders();
        foreach (int i in SelectedIndices) Palette(i);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("UAV Simulator/Validate Aircraft Assets")]
    public static void ValidateAircraftAssets()
    {
        bool valid = true;
        foreach (int i in SelectedIndices) {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(i));
            if (prefab == null) { Debug.LogError("Missing aircraft prefab: " + Ids[i]); valid = false; continue; }
            LODGroup group = prefab.GetComponent<LODGroup>();
            if (group == null || group.GetLODs().Length != 3 || prefab.GetComponent<Collider>() == null ||
                prefab.GetComponent<AircraftVisualRig>() == null ||
                prefab.GetComponentsInChildren<AircraftMovingPart>().Length == 0) {
                Debug.LogError("Incomplete aircraft hierarchy: " + Ids[i]); valid = false; continue;
            }
            string[] textureKinds = { "Albedo", "Normal", "Specular", "Emission" };
            foreach (string kind in textureKinds)
                if (AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/" + Ids[i] + "_" + kind + ".png") == null) {
                    Debug.LogError("Missing " + kind + " texture for " + Ids[i]);
                    valid = false;
                }
            LOD[] lods = group.GetLODs();
            int[] count = new int[3];
            for (int level = 0; level < 3; level++)
                foreach (Renderer renderer in lods[level].renderers) {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null || filter.sharedMesh.uv.Length == 0 ||
                        filter.sharedMesh.normals.Length == 0 || renderer.sharedMaterial == null)
                        valid = false;
                    else count[level] += filter.sharedMesh.triangles.Length / 3;
                }
            if (count[0] < 3000 || count[0] > 10000 || count[1] < count[0] * 0.4f ||
                count[1] > count[0] * 0.6f || count[2] < count[0] * 0.1f ||
                count[2] > count[0] * 0.25f) {
                Debug.LogError(Ids[i] + " triangle targets failed: " + count[0] + "/" + count[1] + "/" + count[2]);
                valid = false;
            }
            Debug.Log(Ids[i] + " triangles LOD0/1/2: " + count[0] + "/" + count[1] + "/" + count[2]);
        }
        if (valid) Debug.Log("Three physics aircraft prefabs have meshes, UVs, textures, colliders, animation rig and three LODs. Visual inspection still required.");
    }

    private static void GenerateAll()
    {
        EnsureFolders();
        Mesh[,] meshes = Meshes();
        foreach (int i in SelectedIndices) {
            Material[] materials = Palette(i);
            FlightProfile profile = Profile(i);
            if (File.Exists(PrefabPath(i))) { Debug.Log("Preserved existing prefab " + Ids[i]); continue; }
            GameObject root = new GameObject(Ids[i] + " " + Names[i]);
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = profile.mass;
            body.drag = 0f;                                      // the flight scripts work out the air resistance
            body.angularDrag = 0.05f;
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = i < 4 ? new Vector3(2.8f, 0.6f, 2.8f) :
                new Vector3(i == 6 ? 3.5f : 2.2f, 0.65f, 3f);
            SimulationAircraft simulation = i < 4 ? root.AddComponent<MultirotorSimulation>() :
                i == 7 ? (SimulationAircraft)root.AddComponent<VtolSimulation>() : root.AddComponent<FixedWingSimulation>();
            simulation.profile = profile;
            AircraftVisualRig rig = root.AddComponent<AircraftVisualRig>();
            rig.aircraft = simulation;
            LOD[] levels = new LOD[3];
            for (int level = 0; level < 3; level++) {
                GameObject visual = new GameObject("LOD" + level);
                visual.transform.SetParent(root.transform, false);
                BuildAircraft(i, visual.transform, level, meshes, materials, rig);
                Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
                levels[level] = new LOD(level == 0 ? 0.55f : level == 1 ? 0.22f : 0.03f, renderers);
            }
            LODGroup group = root.AddComponent<LODGroup>();
            group.SetLODs(levels);
            group.RecalculateBounds();
            PrefabUtility.CreatePrefab(PrefabPath(i), root);
            Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static string PrefabPath(int i) { return "Assets/Prefabs/" + Ids[i] + "_" + Names[i] + ".prefab"; }

    private static void EnsureFolders()
    {
        Folder("Assets", "Models"); Folder("Assets/Models", "GeneratedGeometry");
        Folder("Assets", "Textures"); Folder("Assets", "Materials"); Folder("Assets", "Prefabs");
        Folder("Assets", "Resources"); Folder("Assets/Resources", "Profiles");
    }
    private static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    private static Mesh[,] Meshes()
    {
        Mesh[,] meshes = new Mesh[3, 5];
        for (int level = 0; level < 3; level++)
            for (int shape = 0; shape < 5; shape++) {
                string path = MeshFolder + "/" + ShapeNames[shape] + "_LOD" + level + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) {
                    if (shape == 0) mesh = ProceduralAircraftMeshes.Box(level == 0 ? 6 : level == 1 ? 4 : 2);
                    else if (shape == 1) mesh = ProceduralAircraftMeshes.Sphere(level == 0 ? 32 : level == 1 ? 24 : 12,
                        level == 0 ? 16 : level == 1 ? 10 : 6);
                    else if (shape == 2) mesh = ProceduralAircraftMeshes.Cylinder(level == 0 ? 24 : level == 1 ? 16 : 8,
                        level == 0 ? 4 : level == 1 ? 3 : 1);
                    else if (shape == 3) mesh = ProceduralAircraftMeshes.Torus(level == 0 ? 24 : level == 1 ? 16 : 8,
                        level == 0 ? 6 : level == 1 ? 4 : 3);
                    else mesh = ProceduralAircraftMeshes.Box(1);
                    mesh.name = ShapeNames[shape] + "_LOD" + level;
                    AssetDatabase.CreateAsset(mesh, path);
                }
                meshes[level, shape] = mesh;
            }
        return meshes;
    }

    private static Material[] Palette(int i)
    {
        Color[] main = {
            new Color(0.55f,0.59f,0.64f), new Color(0.10f,0.12f,0.15f),
            new Color(0.74f,0.79f,0.81f), new Color(0.95f,0.72f,0.10f),
            new Color(0.88f,0.91f,0.89f), new Color(0.74f,0.84f,0.88f),
            new Color(0.35f,0.52f,0.58f), new Color(0.83f,0.85f,0.82f)
        };
        Color[] accent = {
            new Color(0.13f,0.20f,0.25f), new Color(0.94f,0.25f,0.09f),
            new Color(0.10f,0.62f,0.75f), new Color(0.08f,0.52f,0.84f),
            new Color(0.14f,0.46f,0.67f), new Color(0.23f,0.61f,0.59f),
            new Color(0.90f,0.58f,0.18f), new Color(0.15f,0.48f,0.72f)
        };
        return ProceduralAircraftTextures.Generate(Ids[i], main[i], accent[i], new Color(0.07f,0.08f,0.10f));
    }

    private static FlightProfile Profile(int i)
    {
        string path = "Assets/Resources/Profiles/" + Ids[i] + ".asset";
        FlightProfile profile = AssetDatabase.LoadAssetAtPath<FlightProfile>(path);
        if (profile != null) return profile;
        profile = ScriptableObject.CreateInstance<FlightProfile>();
        profile.aircraftName = Ids[i] + " " + Names[i];
        profile.mass = i < 4 ? 1.2f + i * 0.25f : 2f + (i - 4) * 0.3f;
        profile.maxThrust = i < 4 ? profile.mass * 19f : 22f + (i - 4) * 3f;
        profile.motorResponse = i == 1 ? 4f : i < 4 ? 2.4f : 1.4f;
        profile.pitchTorque = i == 1 ? 5f : 3f;
        profile.rollTorque = i == 1 ? 5f : 3f;
        profile.yawTorque = i < 4 ? 2f : 1.3f;
        profile.stabilityTorque = i == 1 ? 2f : i < 4 ? 4f : 1.5f;
        profile.dragCoefficient = i < 4 ? 0.4f : 0.042f;
        profile.liftCoefficient = i < 4 ? 0f : i == 7 ? 0.12f : 0.09f;
        profile.stallSpeed = i < 4 ? 0f : 8f;
        profile.maxLift = i < 4 ? 0f : 40f;
        profile.crashSpeed = i < 4 ? 7f : 10f;
        if (i == 7) { profile.maxSpeed = 8f; profile.turnRate = 60f; profile.climbSpeed = 3f; profile.sinkSpeed = 2.5f; }
        AssetDatabase.CreateAsset(profile, path);
        return profile;
    }

    private static void BuildAircraft(int index, Transform parent, int level, Mesh[,] meshes,
        Material[] materials, AircraftVisualRig rig)
    {
        if (index == 0) CameraDrone(parent, level, meshes, materials, rig);
        else if (index == 1) Racer(parent, level, meshes, materials, rig);
        else if (index == 2) Inspection(parent, level, meshes, materials, rig);
        else if (index == 3) Trainer(parent, level, meshes, materials, rig);
        else if (index == 4) Survey(parent, level, meshes, materials, rig);
        else if (index == 5) Research(parent, level, meshes, materials, rig);
        else if (index == 6) FlyingWing(parent, level, meshes, materials, rig);
        else Vtol(parent, level, meshes, materials, rig);
    }

    private static GameObject Part(Transform parent, string name, int shape, Vector3 position,
        Vector3 size, int material, int level, Mesh[,] meshes, Material[] materials,
        AircraftVisualRig rig, AircraftMotion? motion)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        MeshFilter filter = obj.AddComponent<MeshFilter>();
        filter.sharedMesh = meshes[level, shape];
        obj.AddComponent<MeshRenderer>().sharedMaterial = materials[material];
        if (motion.HasValue) {
            AircraftMovingPart moving = obj.AddComponent<AircraftMovingPart>();
            moving.rig = rig;
            moving.motion = motion.Value;
            if (motion.Value == AircraftMotion.Rotor) {
                moving.axis = Vector3.up;
                moving.speed = 1500f;
            }
        }
        return obj;
    }

    private static Transform Pivot(Transform parent, string name, Vector3 position,
        AircraftVisualRig rig, AircraftMotion motion, Vector3 axis, float angle, float direction)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        AircraftMovingPart moving = obj.AddComponent<AircraftMovingPart>();
        moving.rig = rig;
        moving.motion = motion;
        moving.axis = axis;
        moving.maxAngle = angle;
        moving.direction = direction;
        return obj.transform;
    }

    private static void Led(Transform parent, string name, Vector3 position, int level,
        Mesh[,] meshes, Material[] materials, AircraftVisualRig rig, float phase)
    {
        GameObject led = Part(parent, name, 4, position, new Vector3(0.1f,0.07f,0.1f), 3,
            level, meshes, materials, rig, AircraftMotion.NavigationLight);
        led.GetComponent<AircraftMovingPart>().blinkPhase = phase;
    }

    private static void DroneRotors(Transform parent, int level, Mesh[,] meshes, Material[] mats,
        AircraftVisualRig rig, bool folding, bool guards, int accent)
    {
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2) {
                Transform mount = parent;
                Vector3 outer = new Vector3(x * 1.05f, 0f, z * 1.05f);
                if (folding) {
                    mount = Pivot(parent, "Folding arm pivot", new Vector3(x * 0.25f, 0f, z * 0.25f),
                        rig, AircraftMotion.FoldArm, Vector3.up, 35f, x * z);
                    outer -= mount.localPosition;
                }
                GameObject arm = Part(mount, "Arm", 0, outer * 0.5f,
                    new Vector3(0.13f, 0.11f, outer.magnitude), 2, level, meshes, mats, rig, null);
                arm.transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(outer.x, outer.z) * Mathf.Rad2Deg, 0f);
                Part(mount, "Independent motor", 2, outer + new Vector3(0f,0.08f,0f),
                    new Vector3(0.25f,0.2f,0.25f), 2, level, meshes, mats, rig, null);
                GameObject rotor = Part(mount, "Independent propeller", 0,
                    outer + new Vector3(0f,0.22f,0f), new Vector3(0.9f,0.025f,0.1f), accent,
                    level, meshes, mats, rig, AircraftMotion.Rotor);
                rotor.GetComponent<AircraftMovingPart>().direction = x * z;
                Part(mount, "High speed propeller blur", 3,
                    outer + new Vector3(0f,0.23f,0f), new Vector3(1.8f,0.01f,1.8f), 4,
                    level, meshes, mats, rig, AircraftMotion.RotorBlur);
                if (guards) Part(mount, "Protective guard", 3, outer + new Vector3(0f,0.2f,0f),
                    new Vector3(1.3f,1f,1.3f), accent, level, meshes, mats, rig, null);
                Led(mount, "Navigation LED", outer + new Vector3(0f,0.14f,z * 0.18f),
                    level, meshes, mats, rig, z > 0 ? 0f : 0.5f);
            }
    }

    private static void CameraDrone(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r)
    {
        Part(p,"Compact body",1,Vector3.zero,new Vector3(1.2f,0.32f,1.45f),0,l,m,a,r,null);
        Part(p,"Battery shell",0,new Vector3(0f,0.21f,-0.16f),new Vector3(0.65f,0.22f,0.7f),2,l,m,a,r,null);
        DroneRotors(p,l,m,a,r,true,false,0);
        Transform gimbal = Pivot(p,"Camera gimbal pivot",new Vector3(0f,-0.22f,0.58f),
            r,AircraftMotion.Gimbal,Vector3.right,35f,1f);
        Part(gimbal,"Gimbal housing",1,new Vector3(0f,-0.12f,0f),new Vector3(0.4f,0.3f,0.4f),2,l,m,a,r,null);
        Part(gimbal,"Camera lens",1,new Vector3(0f,-0.13f,0.23f),new Vector3(0.22f,0.22f,0.1f),2,l,m,a,r,null);
        for(int x=-1;x<=1;x+=2) Part(p,"Landing foot",0,new Vector3(x*0.52f,-0.38f,0f),
            new Vector3(0.08f,0.52f,0.9f),2,l,m,a,r,null);
        Part(p,"Battery indicator",4,new Vector3(0f,0.34f,-0.15f),
            new Vector3(0.3f,0.04f,0.1f),3,l,m,a,r,AircraftMotion.BatteryLight);
    }

    private static void Racer(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r)
    {
        Part(p,"Carbon style central frame",0,Vector3.zero,new Vector3(0.95f,0.18f,1.12f),2,l,m,a,r,null);
        Part(p,"Cross beam A",0,Vector3.zero,new Vector3(2.5f,0.11f,0.16f),2,l,m,a,r,null)
            .transform.localRotation=Quaternion.Euler(0f,45f,0f);
        Part(p,"Cross beam B",0,Vector3.zero,new Vector3(2.5f,0.11f,0.16f),2,l,m,a,r,null)
            .transform.localRotation=Quaternion.Euler(0f,-45f,0f);
        DroneRotors(p,l,m,a,r,false,false,1);
        Part(p,"Top battery",0,new Vector3(0f,0.26f,-0.1f),new Vector3(0.65f,0.3f,0.85f),0,l,m,a,r,null);
        Part(p,"Forward FPV camera",1,new Vector3(0f,0.1f,0.64f),
            new Vector3(0.35f,0.25f,0.3f),2,l,m,a,r,null);
    }

    private static void Inspection(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r)
    {
        Part(p,"Industrial hull",1,Vector3.zero,new Vector3(1.25f,0.5f,1.7f),0,l,m,a,r,null);
        DroneRotors(p,l,m,a,r,false,true,1);
        Transform camera = Pivot(p,"Inspection camera pivot",new Vector3(0f,-0.27f,0.5f),
            r,AircraftMotion.Gimbal,Vector3.right,55f,1f);
        Part(camera,"Inspection camera",1,new Vector3(0f,-0.12f,0.12f),
            new Vector3(0.5f,0.4f,0.7f),2,l,m,a,r,null);
        Part(p,"Sensor bar",0,new Vector3(0f,0.32f,0.3f),new Vector3(0.8f,0.1f,0.15f),1,l,m,a,r,null);
    }

    private static void Trainer(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r)
    {
        Part(p,"Low poly body",0,Vector3.zero,new Vector3(1f,0.28f,1.2f),0,l,m,a,r,null);
        DroneRotors(p,l,m,a,r,false,true,1);
        Part(p,"Training stripe",0,new Vector3(0f,0.16f,0.12f),new Vector3(0.65f,0.025f,0.3f),1,l,m,a,r,null);
        Part(p,"Battery indicator",4,new Vector3(0f,0.18f,-0.3f),
            new Vector3(0.25f,0.04f,0.1f),3,l,m,a,r,AircraftMotion.BatteryLight);
    }

    private static void FixedWingBase(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r,
        bool twinBoom)
    {
        Part(p,"Streamlined fuselage",1,Vector3.zero,new Vector3(0.7f,0.6f,3.5f),0,l,m,a,r,null);
        for(int x=-1;x<=1;x+=2) {
            Part(p,"Main wing",0,new Vector3(x*1.35f,0.08f,0.2f),
                new Vector3(2.7f,0.12f,0.85f),0,l,m,a,r,null);
            Transform aileron=Pivot(p,"Aileron hinge",new Vector3(x*1.35f,0.08f,-0.25f),
                r, x<0?AircraftMotion.AileronLeft:AircraftMotion.AileronRight,Vector3.right,24f,1f);
            Part(aileron,"Aileron",0,new Vector3(0f,0f,-0.12f),
                new Vector3(2.3f,0.07f,0.25f),1,l,m,a,r,null);
            Led(p,"Wingtip navigation light",new Vector3(x*2.7f,0.1f,0.2f),l,m,a,r,x<0?0f:0.5f);
            if(twinBoom) {
                Part(p,"Tail boom",0,new Vector3(x*1.3f,0f,-1.05f),
                    new Vector3(0.15f,0.18f,2.5f),2,l,m,a,r,null);
                Part(p,"Twin fin",0,new Vector3(x*1.3f,0.42f,-2.1f),
                    new Vector3(0.12f,0.8f,0.45f),1,l,m,a,r,null);
                Transform twinRudder=Pivot(p,"Twin rudder hinge",new Vector3(x*1.3f,0.42f,-2.35f),
                    r,AircraftMotion.Rudder,Vector3.up,22f,x);
                Part(twinRudder,"Movable rudder",0,new Vector3(0f,0f,-0.1f),
                    new Vector3(0.1f,0.65f,0.2f),1,l,m,a,r,null);
            }
        }
        Part(p,"Horizontal stabilizer",0,new Vector3(0f,0.13f,-1.68f),
            new Vector3(twinBoom?2.9f:2.2f,0.1f,0.4f),0,l,m,a,r,null);
        Transform elevator=Pivot(p,"Elevator hinge",new Vector3(0f,0.13f,-1.92f),
            r,AircraftMotion.Elevator,Vector3.right,22f,1f);
        Part(elevator,"Elevator",0,new Vector3(0f,0f,-0.12f),
            new Vector3(twinBoom?2.7f:2f,0.07f,0.25f),1,l,m,a,r,null);
        if(!twinBoom) {
            Part(p,"Vertical tail",0,new Vector3(0f,0.55f,-1.6f),
                new Vector3(0.12f,0.85f,0.55f),0,l,m,a,r,null);
            Transform rudder=Pivot(p,"Rudder hinge",new Vector3(0f,0.55f,-1.88f),
                r,AircraftMotion.Rudder,Vector3.up,25f,1f);
            Part(rudder,"Rudder",0,new Vector3(0f,0f,-0.1f),
                new Vector3(0.1f,0.65f,0.22f),1,l,m,a,r,null);
        }
        for(int x=-1;x<=1;x++) {
            Transform gear=Pivot(p,"Landing gear hinge",new Vector3(x*0.65f,-0.25f,-0.15f),
                r,AircraftMotion.LandingGear,Vector3.forward,70f,x==0?1f:x);
            Part(gear,"Landing gear",2,new Vector3(0f,-0.25f,0f),
                new Vector3(0.12f,0.55f,0.12f),2,l,m,a,r,null);
        }
        GameObject prop=Part(p,twinBoom?"Rear propeller":"Forward propeller",0,
            new Vector3(0f,0f,twinBoom?-1.8f:1.85f),new Vector3(0.12f,1.15f,0.06f),
            2,l,m,a,r,AircraftMotion.Rotor);
        prop.GetComponent<AircraftMovingPart>().axis=Vector3.forward;
        GameObject blur=Part(p,"Forward propeller blur",3,
            new Vector3(0f,0f,twinBoom?-1.8f:1.85f),new Vector3(1.25f,0.01f,1.25f),
            4,l,m,a,r,AircraftMotion.RotorBlur);
        blur.transform.localRotation=Quaternion.Euler(90f,0f,0f);
    }

    private static void Survey(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r)
    {
        FixedWingBase(p,l,m,a,r,false);
        Part(p,"Survey sensor pod",1,new Vector3(0f,-0.37f,0.5f),
            new Vector3(0.35f,0.3f,0.45f),2,l,m,a,r,null);
    }

    private static void Research(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r)
    {
        FixedWingBase(p,l,m,a,r,true);
        Part(p,"Research antenna",0,new Vector3(0f,0.42f,0.4f),
            new Vector3(0.08f,0.55f,0.08f),2,l,m,a,r,null);
    }

    private static void FlyingWing(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r)
    {
        Part(p,"Mapping center body",1,Vector3.zero,new Vector3(0.85f,0.32f,1.7f),0,l,m,a,r,null);
        for(int x=-1;x<=1;x+=2) {
            GameObject wing=Part(p,"Swept flying wing",0,new Vector3(x*1.3f,0f,-0.22f),
                new Vector3(2.7f,0.11f,1.2f),0,l,m,a,r,null);
            wing.transform.localRotation=Quaternion.Euler(0f,x*12f,0f);
            Transform elevon=Pivot(p,"Elevon hinge",new Vector3(x*1.35f,0f,-0.82f),
                r,x<0?AircraftMotion.ElevonLeft:AircraftMotion.ElevonRight,Vector3.right,26f,1f);
            Part(elevon,"Elevon",0,new Vector3(0f,0f,-0.13f),
                new Vector3(2.2f,0.07f,0.3f),1,l,m,a,r,null);
            Led(p,"Wingtip navigation light",new Vector3(x*2.7f,0f,-0.4f),l,m,a,r,x<0?0f:0.5f);
        }
        GameObject prop=Part(p,"Rear pusher propeller",0,new Vector3(0f,0f,-0.95f),
            new Vector3(0.1f,0.9f,0.05f),2,l,m,a,r,AircraftMotion.Rotor);
        prop.GetComponent<AircraftMovingPart>().axis=Vector3.forward;
        GameObject blur=Part(p,"Pusher propeller blur",3,new Vector3(0f,0f,-0.95f),
            new Vector3(1f,0.01f,1f),4,l,m,a,r,AircraftMotion.RotorBlur);
        blur.transform.localRotation=Quaternion.Euler(90f,0f,0f);
    }

    private static void Vtol(Transform p, int l, Mesh[,] m, Material[] a, AircraftVisualRig r)
    {
        FixedWingBase(p,l,m,a,r,false);
        for(int x=-1;x<=1;x+=2)
            for(int z=-1;z<=1;z+=2) {
                Transform nacelle=Pivot(p,"VTOL nacelle tilt pivot",new Vector3(x*1.85f,0.18f,z*0.28f),
                    r,AircraftMotion.VtolTilt,Vector3.right,90f,1f);
                Part(nacelle,"Lift motor",2,Vector3.zero,new Vector3(0.3f,0.25f,0.3f),2,l,m,a,r,null);
                GameObject rotor=Part(nacelle,"Vertical lift propeller",0,new Vector3(0f,0.16f,0f),
                    new Vector3(0.85f,0.025f,0.1f),1,l,m,a,r,AircraftMotion.Rotor);
                rotor.GetComponent<AircraftMovingPart>().direction=x*z;
                Part(nacelle,"Lift propeller blur",3,new Vector3(0f,0.17f,0f),
                    new Vector3(1.7f,0.01f,1.7f),4,l,m,a,r,AircraftMotion.RotorBlur);
            }
    }
}
