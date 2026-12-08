using UnityEngine;

namespace FormulaRacer
{
    /// <summary>
    /// Builds a car: the imported high-detail OBJ meshes are used when available,
    /// with the original procedural primitive car kept as a fallback.
    /// </summary>
    public static class CarFactory
    {
        private static Mesh _proceduralTyreMesh;

        public static Car Create(WorldBuilder world, int slot, bool isPlayer,
                                 TeamInfo team, float maxSpeed)
        {
            Vector3 pos;
            Quaternion rot;
            world.GetGridPose(slot, out pos, out rot);

            var root = new GameObject("Car_" + team.Number);
            root.layer = Car.CarLayer;
            root.transform.SetPositionAndRotation(pos, rot);

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 780f;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 8f;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var box = root.AddComponent<BoxCollider>();
            // Slightly fuller collision envelope to match the upgraded visual scale.
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(2.32f, 0.81f, 4.95f);
            box.material = new PhysicsMaterial("CarBody")
            {
                dynamicFriction = 0.15f,
                staticFriction = 0.15f,
                bounciness = 0.05f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };

            var car = root.AddComponent<Car>();

            var body = new GameObject("BodyVisual").transform;
            body.SetParent(root.transform, false);
            // Give the concept car a stronger on-track presence without changing handling.
            const float visualScale = 1.08f;
            body.localScale = Vector3.one * visualScale;

            CarLivery livery = team.Livery;
            Material bodyMat = AssetLibrary.CarPaint(livery.Body, 0.85f, 0.55f);
            Material noseMat = AssetLibrary.CarPaint(livery.Nose, 0.85f, 0.55f);
            Material sidepodMat = AssetLibrary.CarPaint(livery.Sidepod, 0.85f, 0.55f);
            Material engineMat = AssetLibrary.CarPaint(livery.EngineCover, 0.85f, 0.55f);
            Material accentMat = NewMat("CarAccent", livery.Accent, 0.28f, 0.72f);
            Material carbonMat = NewMat("Carbon", livery.Carbon, 0.18f, 0.44f);
            carbonMat.mainTexture = TextureFactory.Carbon();
            carbonMat.mainTextureScale = new Vector2(5f, 5f);
            Material tireMat = NewMat("Tyre", new Color(0.085f, 0.09f, 0.10f), 0f, 0.14f);
            tireMat.mainTexture = TextureFactory.Rubber();
            tireMat.mainTextureScale = new Vector2(8f, 8f);
            Material rimMat = NewMat("Rim", livery.Rim, 0.85f, 0.60f);
            Material discMat = NewMat("BrakeDisc", new Color(0.14f, 0.15f, 0.17f), 0.75f, 0.32f);
            Material helmetMat = NewMat("Helmet", new Color(0.94f, 0.95f, 0.97f), 0.12f, 0.82f);
            Material glassMat = NewMat("Visor", new Color(0.035f, 0.045f, 0.06f), 0.5f, 0.9f);
            Material brakeMat = NewMat("BrakeLight", new Color(0.5f, 0.03f, 0.02f), 0.1f, 0.5f);
            brakeMat.EnableKeyword("_EMISSION");
            brakeMat.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.05f) * 0.35f);
            brakeMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            bool brakeFound = false;
            GameObject bodyPrefab = AssetLibrary.Model("FormulaCarBody");
            if (bodyPrefab != null)
            {
                GameObject model = Object.Instantiate(bodyPrefab, body, false);
                model.name = "ImportedBody";
                Prepare(model);
                foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material[] mats = mr.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string src = mats[i] != null ? mats[i].name : mr.gameObject.name;
                        string key = src.ToLowerInvariant();
                        if (key.Contains("brake")) brakeFound = true;
                        mats[i] = MapBodyMaterial(key, bodyMat, noseMat, sidepodMat, engineMat,
                                                  accentMat, carbonMat, brakeMat, helmetMat, glassMat,
                                                  tireMat, rimMat);
                    }
                    mr.sharedMaterials = mats;
                }
            }
            else
            {
                BuildProceduralBody(body, bodyMat, accentMat, carbonMat, helmetMat, glassMat, brakeMat);
                brakeFound = true;
            }

            if (!brakeFound)
            {
                Part(body, PrimitiveType.Cube, "BrakeLight", new Vector3(0f, 0.70f, -2.31f),
                     Vector3.zero, new Vector3(0.18f, 0.05f, 0.03f), brakeMat);
            }
            if (bodyPrefab != null)
                BuildImportedAeroDetails(body, accentMat, carbonMat, noseMat);

            // Wheels: four steer/spin pivots drive either the imported wheel meshes
            // (one per corner, baked from the concept-car model) or the primitives.
            var frontPivots = new Transform[2];
            var spinPivots = new Transform[4];
            int index = 0;
            for (int zSide = -1; zSide <= 1; zSide += 2)
            {
                for (int xSide = -1; xSide <= 1; xSide += 2)
                {
                    bool front = zSide > 0;
                    string corner = (front ? "F" : "R") + (xSide < 0 ? "L" : "R");
                    var pivot = new GameObject(front ? (xSide < 0 ? "FL" : "FR") : (xSide < 0 ? "RL" : "RR"));
                    pivot.layer = Car.CarLayer;
                    pivot.transform.SetParent(root.transform, false);
                    pivot.transform.localPosition = WheelPivot(front, xSide, bodyPrefab != null) * visualScale;

                    var spin = new GameObject("Spin");
                    spin.layer = Car.CarLayer;
                    spin.transform.SetParent(pivot.transform, false);
                    spin.transform.localScale = Vector3.one * visualScale;

                    GameObject wheelPrefab = AssetLibrary.Model("FormulaWheel" + corner);
                    if (wheelPrefab == null) wheelPrefab = AssetLibrary.Model("FormulaWheel");

                    if (wheelPrefab != null)
                    {
                        GameObject wheel = Object.Instantiate(wheelPrefab, spin.transform, false);
                        wheel.name = "ImportedWheel";
                        Prepare(wheel);
                        foreach (var mr in wheel.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            Material[] mats = mr.sharedMaterials;
                            for (int i = 0; i < mats.Length; i++)
                            {
                                string key = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                                if (key.Contains("tire") || key.Contains("tyre")) mats[i] = tireMat;
                                else if (key.Contains("rim")) mats[i] = rimMat;
                                else if (key.Contains("brake")) mats[i] = discMat;
                                else mats[i] = carbonMat;
                            }
                            mr.sharedMaterials = mats;
                        }
                    }
                    else
                    {
                        BuildProceduralWheel(spin.transform, xSide, tireMat, rimMat, carbonMat);
                    }

                    spinPivots[index] = spin.transform;
                    if (front) frontPivots[xSide < 0 ? 0 : 1] = pivot.transform;
                    index++;
                }
            }

            try
            {
                var effects = root.AddComponent<CarEffects>();
                effects.Initialize(car);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("CarEffects initialisation failed, continuing without particles: " + e.Message);
            }

            car.Rb = rb;
            car.BodyVisual = body;
            car.FrontSteerPivots = frontPivots;
            car.SpinPivots = spinPivots;
            car.BrakeLightMaterial = brakeMat;
            car.TrackRef = world.Track;
            car.TeamName = team.TeamName;
            car.Setup(world.Track, isPlayer, team.DriverName, team.Number, livery.Body, maxSpeed);

            if (!isPlayer)
            {
                car.Ai = new AIDriver
                {
                    Skill = 0.982f - slot * 0.008f,
                    LaneOffset = (slot % 2 == 0 ? -1.25f : 1.25f),
                    Phase = slot * 1.37f
                };
            }

            return car;
        }

        /// <summary>
        /// Hub position for one corner.  The imported concept car ships wheels at the
        /// positions baked into its mesh; the primitive fallback keeps the classic layout.
        /// </summary>
        private static Vector3 WheelPivot(bool front, int xSide, bool imported)
        {
            if (!imported)
                return new Vector3(xSide * 0.98f, 0.42f, front ? 1.52f : -1.52f);
            return front
                ? new Vector3(xSide * 0.734f, 0.392f, 1.401f)
                : new Vector3(xSide * 0.728f, 0.381f, -1.617f);
        }

        private static Material MapBodyMaterial(string key, Material body, Material nose,
                                                Material sidepod, Material engine, Material accent,
                                                Material carbon, Material brake, Material helmet,
                                                Material glass, Material tire, Material rim)
        {
            if (key.Contains("nose")) return nose;
            if (key.Contains("sidepod")) return sidepod;
            if (key.Contains("enginecover") || key.Contains("engine")) return engine;
            if (key.Contains("bodypaint") || key.Contains("body")) return body;
            if (key.Contains("accent")) return accent;
            if (key.Contains("brake")) return brake;
            if (key.Contains("helmet")) return helmet;
            if (key.Contains("glass")) return glass;
            if (key.Contains("tire") || key.Contains("tyre")) return tire;
            if (key.Contains("rim")) return rim;
            return carbon;
        }

        private static Material NewMat(string name, Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
            var m = new Material(shader);
            m.name = name;
            m.color = color;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        /// <summary>Put imported meshes on the car layer and remove any colliders they carried.</summary>
        private static void Prepare(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Car.CarLayer;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos,
                                       Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = Car.CarLayer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;
            StripCollider(go);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MeshPart(Transform parent, Mesh mesh, string name, Vector3 localPos,
                                           Quaternion localRot, Material mat)
        {
            var go = new GameObject(name);
            go.layer = Car.CarLayer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        private static void StripCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Object.Destroy(col);
            }
        }

        private static void BuildImportedAeroDetails(Transform body, Material accent, Material carbon, Material paint)
        {
            // Add visible layered aero surfaces to the imported model without touching its physics.
            Part(body, PrimitiveType.Cube, "FrontWingMainPlane", new Vector3(0f, 0.27f, 2.42f),
                 new Vector3(-2f, 0f, 0f), new Vector3(2.18f, 0.055f, 0.46f), carbon);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(body, PrimitiveType.Cube, "FrontWingEndplate",
                     new Vector3(side * 1.04f, 0.42f, 2.45f),
                     new Vector3(0f, 0f, side * -5f), new Vector3(0.07f, 0.34f, 0.58f), accent);
                Part(body, PrimitiveType.Cube, "FrontWingFlap",
                     new Vector3(side * 0.55f, 0.34f, 2.76f),
                     new Vector3(-5f, 0f, side * 3f), new Vector3(0.92f, 0.045f, 0.22f), paint);
                Part(body, PrimitiveType.Cube, "FloorEdge",
                     new Vector3(side * 0.83f, 0.22f, -0.25f),
                     new Vector3(0f, 0f, side * 2f), new Vector3(0.10f, 0.13f, 2.55f), carbon);
                Part(body, PrimitiveType.Cube, "Bargeboard",
                     new Vector3(side * 0.72f, 0.40f, 0.15f),
                     new Vector3(0f, 0f, side * 16f), new Vector3(0.12f, 0.48f, 0.78f), accent);
                Part(body, PrimitiveType.Cube, "RearWingEndplate",
                     new Vector3(side * 0.96f, 1.34f, -2.14f),
                     new Vector3(0f, 0f, side * -3f), new Vector3(0.075f, 0.72f, 0.52f), accent);
                Part(body, PrimitiveType.Cube, "SuspensionWishbone",
                     new Vector3(side * 0.78f, 0.43f, 1.28f),
                     new Vector3(0f, 0f, side * 16f), new Vector3(0.055f, 0.055f, 0.88f), carbon);
                Part(body, PrimitiveType.Cube, "RearWishbone",
                     new Vector3(side * 0.77f, 0.40f, -1.35f),
                     new Vector3(0f, 0f, side * -12f), new Vector3(0.055f, 0.055f, 0.82f), carbon);
                Part(body, PrimitiveType.Cube, "BrakeDuct",
                     new Vector3(side * 0.98f, 0.55f, 1.38f),
                     Vector3.zero, new Vector3(0.16f, 0.20f, 0.24f), carbon);
            }
            Part(body, PrimitiveType.Cube, "RearWingUpperFlap",
                 new Vector3(0f, 1.64f, -2.15f), new Vector3(-3f, 0f, 0f),
                 new Vector3(1.92f, 0.065f, 0.30f), paint);
            Part(body, PrimitiveType.Cube, "RearWingLowerElement",
                 new Vector3(0f, 1.12f, -2.18f), Vector3.zero,
                 new Vector3(1.98f, 0.055f, 0.18f), carbon);
            Part(body, PrimitiveType.Cube, "Diffuser",
                 new Vector3(0f, 0.24f, -2.08f), Vector3.zero,
                 new Vector3(1.42f, 0.16f, 0.52f), carbon);
            for (int channel = -2; channel <= 2; channel++)
                Part(body, PrimitiveType.Cube, "DiffuserStrake",
                     new Vector3(channel * 0.25f, 0.34f, -2.18f), Vector3.zero,
                     new Vector3(0.035f, 0.22f, 0.55f), carbon);
        }

        private static void BuildProceduralBody(Transform body, Material bodyMat, Material accentMat,
                                                Material carbonMat, Material helmetMat, Material glassMat,
                                                Material brakeMat)
        {
            Part(body, PrimitiveType.Cube, "Chassis", new Vector3(0f, 0.42f, 0.08f), Vector3.zero,
                 new Vector3(1.05f, 0.36f, 3.20f), bodyMat);
            MeshPart(body, MeshFactory.Wedge(0.85f, 0.36f, 0.34f, 0.14f, 1.65f), "Nose",
                     new Vector3(0f, 0.40f, 1.65f), Quaternion.identity, bodyMat);
            Part(body, PrimitiveType.Cube, "NoseStripe", new Vector3(0f, 0.765f, 1.35f), Vector3.zero,
                 new Vector3(0.16f, 0.015f, 1.25f), accentMat);
            Part(body, PrimitiveType.Cube, "FrontWing", new Vector3(0f, 0.245f, 2.5f), Vector3.zero,
                 new Vector3(2.05f, 0.06f, 0.55f), bodyMat);
            Part(body, PrimitiveType.Cube, "FWEpL", new Vector3(-1.0f, 0.42f, 2.5f), Vector3.zero,
                 new Vector3(0.08f, 0.16f, 0.55f), accentMat);
            Part(body, PrimitiveType.Cube, "FWEpR", new Vector3(1.0f, 0.42f, 2.5f), Vector3.zero,
                 new Vector3(0.08f, 0.16f, 0.55f), accentMat);
            // Front wing main element
            Part(body, PrimitiveType.Cube, "FWMain", new Vector3(0f, 0.36f, 2.95f), Vector3.zero,
                 new Vector3(2.05f, 0.05f, 0.35f), bodyMat);
            // Front wing flaps
            Part(body, PrimitiveType.Cube, "FWFlapL", new Vector3(-0.85f, 0.36f, 2.65f), Vector3.zero,
                 new Vector3(0.5f, 0.04f, 0.25f), accentMat);
            Part(body, PrimitiveType.Cube, "FWFlapR", new Vector3(0.85f, 0.36f, 2.65f), Vector3.zero,
                 new Vector3(0.5f, 0.04f, 0.25f), accentMat);
            Part(body, PrimitiveType.Cube, "RearWing", new Vector3(0f, 1.20f, -2.15f), Vector3.zero,
                 new Vector3(1.95f, 0.07f, 0.55f), bodyMat);
            // Rear wing endplates
            Part(body, PrimitiveType.Cube, "RWEndL", new Vector3(-0.94f, 1.27f, -2.15f), Vector3.zero,
                 new Vector3(0.08f, 0.58f, 0.15f), accentMat);
            Part(body, PrimitiveType.Cube, "RWEndR", new Vector3(0.94f, 1.27f, -2.15f), Vector3.zero,
                 new Vector3(0.08f, 0.58f, 0.15f), accentMat);
            // Rear wing upper flap (main)
            Part(body, PrimitiveType.Cube, "RWFmain", new Vector3(0f, 1.58f, -2.15f), Vector3.zero,
                 new Vector3(1.75f, 0.06f, 0.25f), bodyMat);
            // Rear wing lower flap (supports)
            Part(body, PrimitiveType.Cube, "RWFlow", new Vector3(0f, 1.05f, -2.2f), Vector3.zero,
                 new Vector3(1.95f, 0.05f, 0.08f), bodyMat);
            Part(body, PrimitiveType.Cube, "RWPost", new Vector3(0f, 0.92f, -2.1f), Vector3.zero,
                 new Vector3(0.10f, 0.55f, 0.30f), carbonMat);
            Part(body, PrimitiveType.Cube, "SidepodL", new Vector3(-0.62f, 0.42f, -0.38f), Vector3.zero,
                 new Vector3(0.48f, 0.36f, 1.65f), bodyMat);
            Part(body, PrimitiveType.Cube, "SidepodR", new Vector3(0.62f, 0.42f, -0.38f), Vector3.zero,
                 new Vector3(0.48f, 0.36f, 1.65f), bodyMat);
            MeshPart(body, MeshFactory.Wedge(0.62f, 0.42f, 0.30f, 0.14f, 1.7f), "EngineCover",
                     new Vector3(0f, 0.42f, -0.65f), Quaternion.Euler(0f, 180f, 0f), bodyMat);
            Part(body, PrimitiveType.Cube, "Airbox", new Vector3(0f, 0.86f, -0.62f), Vector3.zero,
                 new Vector3(0.34f, 0.42f, 0.55f), carbonMat);
            Part(body, PrimitiveType.Cube, "Cockpit", new Vector3(0f, 0.71f, 0.32f), Vector3.zero,
                 new Vector3(0.52f, 0.28f, 0.9f), carbonMat);
            Part(body, PrimitiveType.Sphere, "Helmet", new Vector3(0f, 0.92f, 0.2f), Vector3.zero,
                 new Vector3(0.36f, 0.36f, 0.36f), helmetMat);
            Part(body, PrimitiveType.Cube, "Visor", new Vector3(0f, 0.95f, 0.39f), Vector3.zero,
                 new Vector3(0.28f, 0.10f, 0.06f), glassMat);
            Part(body, PrimitiveType.Cube, "HaloPost", new Vector3(0f, 1.02f, 0.56f), Vector3.zero,
                 new Vector3(0.06f, 0.30f, 0.06f), carbonMat);
            Part(body, PrimitiveType.Cube, "HaloBar", new Vector3(0f, 1.16f, 0.28f), Vector3.zero,
                 new Vector3(0.78f, 0.055f, 0.06f), carbonMat);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(body, PrimitiveType.Cube, "Halo" + side, new Vector3(side * 0.38f, 1.04f, 0.28f),
                     Vector3.zero, new Vector3(0.05f, 0.24f, 0.05f), carbonMat);
                Part(body, PrimitiveType.Cube, "SuspF", new Vector3(side * 0.62f, 0.40f, 1.35f),
                     Vector3.zero, new Vector3(0.78f, 0.05f, 0.08f), carbonMat);
                Part(body, PrimitiveType.Cube, "SuspR", new Vector3(side * 0.62f, 0.40f, -1.35f),
                     Vector3.zero, new Vector3(0.78f, 0.05f, 0.08f), carbonMat);
                Part(body, PrimitiveType.Cube, "BrakeLight", new Vector3(side * 0.33f, 0.62f, -2.28f),
                     Vector3.zero, new Vector3(0.12f, 0.09f, 0.06f), brakeMat);
            }
        }

        private static Mesh BuildTyreMesh(float majorRadius, float tubeRadius, int radialSegments, int tubeSegments)
        {
            var vertices = new Vector3[(radialSegments + 1) * (tubeSegments + 1)];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[radialSegments * tubeSegments * 6];
            for (int ring = 0; ring <= radialSegments; ring++)
            {
                float u = ring / (float)radialSegments * Mathf.PI * 2f;
                for (int tube = 0; tube <= tubeSegments; tube++)
                {
                    float v = tube / (float)tubeSegments * Mathf.PI * 2f;
                    float radius = majorRadius + Mathf.Cos(v) * tubeRadius;
                    int index = ring * (tubeSegments + 1) + tube;
                    vertices[index] = new Vector3(Mathf.Sin(v) * tubeRadius,
                        Mathf.Sin(u) * radius, Mathf.Cos(u) * radius);
                    uvs[index] = new Vector2(ring / (float)radialSegments, tube / (float)tubeSegments);
                }
            }
            int tri = 0;
            for (int ring = 0; ring < radialSegments; ring++)
                for (int tube = 0; tube < tubeSegments; tube++)
                {
                    int a = ring * (tubeSegments + 1) + tube;
                    int b = a + tubeSegments + 1;
                    triangles[tri++] = a; triangles[tri++] = a + 1; triangles[tri++] = b;
                    triangles[tri++] = a + 1; triangles[tri++] = b + 1; triangles[tri++] = b;
                }
            var mesh = new Mesh { name = "RoundedSlickTyreMesh" };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildProceduralWheel(Transform spin, int xSide, Material tireMat,
                                                  Material rimMat, Material carbonMat)
        {
            float sign = xSide < 0 ? -1f : 1f;
            // Main tire
            var tire = new GameObject("RoundedSlickTyre");
            tire.layer = Car.CarLayer;
            tire.transform.SetParent(spin, false);
            if (_proceduralTyreMesh == null)
                _proceduralTyreMesh = BuildTyreMesh(0.43f, 0.145f, 32, 12);
            tire.AddComponent<MeshFilter>().sharedMesh = _proceduralTyreMesh;
            tire.AddComponent<MeshRenderer>().sharedMaterial = tireMat;

            // Metallic inner barrel and a ventilated brake disc sit inside the rounded tyre.
            var outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outer.name = "RimBarrel";
            outer.layer = Car.CarLayer;
            outer.transform.SetParent(spin, false);
            outer.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            outer.transform.localScale = new Vector3(0.68f, 0.105f, 0.68f);
            StripCollider(outer);
            outer.GetComponent<MeshRenderer>().sharedMaterial = rimMat;

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "VentilatedBrakeDisc";
            disc.layer = Car.CarLayer;
            disc.transform.SetParent(spin, false);
            disc.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            disc.transform.localScale = new Vector3(0.52f, 0.055f, 0.52f);
            StripCollider(disc);
            disc.GetComponent<MeshRenderer>().sharedMaterial = carbonMat;

            // Rim: twelve raised spokes with real depth and a centre lock.
            float rimRadius = 0.44f;
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                var spoke = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spoke.name = "ForgedSpoke";
                spoke.layer = Car.CarLayer;
                spoke.transform.SetParent(spin, false);
                spoke.transform.localPosition = new Vector3(0f, Mathf.Sin(angle) * 0.19f,
                                                             Mathf.Cos(angle) * 0.19f);
                spoke.transform.localRotation = Quaternion.Euler(angle * Mathf.Rad2Deg, 0f, 0f);
                spoke.transform.localScale = new Vector3(0.09f, 0.065f, 0.34f);
                StripCollider(spoke);
                spoke.GetComponent<MeshRenderer>().sharedMaterial = rimMat;
            }

            // Outer rim cap
            var hubCap = new GameObject("HubCap");
            hubCap.layer = Car.CarLayer;
            hubCap.transform.SetParent(spin, false);
            hubCap.transform.localScale = Vector3.one * (rimRadius * 0.6f);
            hubCap.transform.localPosition = new Vector3(0.20f, 0f, 0f);
            hubCap.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hubCap.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Cone(rimRadius * 0.5f, 0.08f, spokes);
            hubCap.AddComponent<MeshRenderer>().sharedMaterial = carbonMat;
        }
    }
}
