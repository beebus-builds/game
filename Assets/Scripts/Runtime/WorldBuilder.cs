using UnityEngine;
using UnityEngine.Rendering;

namespace FormulaRacer
{
    /// <summary>Builds the complete circuit, scenery, lighting and shared materials at runtime.</summary>
    public class WorldBuilder
    {
        public Track Track;
        public Texture2D Minimap;
        public Transform Root;
        public Transform PropsRoot;
        public Material RoadMat, CurbMat, GravelMat, GrassMat, LineMat;
        public Material BarrierRedMat, BarrierWhiteMat, DarkMat, MetalMat;
        public Material CrowdMat, ConcreteMat, TreeMat, TreeMat2, MountainMat, CloudMat, BoardMat, TrunkMat;
        public Material FenceMat;
        public Font Font;
        public PhysicsMaterial BarrierPhysics;

        private Material _baseMat;
        private Material[] CrowdShirtMats;
        private Material CrowdSkinMat;
        public Transform MenuStage;
        private static readonly Color[] BoardColors =
        {
            new Color(0.85f, 0.12f, 0.16f), new Color(0.10f, 0.36f, 0.85f),
            new Color(0.95f, 0.62f, 0.08f), new Color(0.10f, 0.70f, 0.45f),
            new Color(0.55f, 0.20f, 0.80f), new Color(0.90f, 0.90f, 0.92f),
            new Color(0.95f, 0.30f, 0.10f), new Color(0.10f, 0.70f, 0.85f)
        };

        public void Build()
        {
            Root = new GameObject("FORMULA RACER WORLD").transform;
            PropsRoot = new GameObject("Scenery").transform;
            PropsRoot.SetParent(Root, false);

            Font = LoadFont();
            _baseMat = Resources.Load<Material>("BaseMaterial");
            if (_baseMat == null)
            {
                Shader std = Shader.Find("Standard");
                if (std == null) std = Shader.Find("Legacy Shaders/Diffuse");
                _baseMat = new Material(std);
            }

            ConfigureQuality();
            CreateMaterials();
            CreateTrack();
            CreateGround();
            CreateCircuitEnvironment();
            CreateStartArea();
            CreateMenuStage();
            CreateBarriers();
            CreateBarrierDetails();
            CreateFence();
            CreateTracksideDetails();
            // Distribute spectator venues around the full circuit, alternating sides.
            // Keep clear of the start/finish complex and avoid clustering stands together.
            int standCount = Mathf.Clamp(Mathf.RoundToInt(Track.Length / 520f), 10, 24);
            for (int i = 0; i < standCount; i++)
            {
                float progress = Track.Length * (i + 0.5f) / standCount;
                float side = i % 2 == 0 ? -1f : 1f;
                CreateGrandstand(progress, side, 52f);
            }
            CreatePitComplex();
            CreateGantry();
            CreateTracksideGantries();
            CreateDistanceBoards();
            CreateTrees();
            CreateMountains();
            CreateBoards();
            CreateCircuitSponsorStructures();
            CreateLighting();
            CreateTracksideLighting();
            CreateReflectionProbes();
            CreateCrowdAudio();

            StaticBatchingUtility.Combine(PropsRoot.gameObject);

            Minimap = Track.CreateMinimap(256);
        }

        private static Font LoadFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (f == null) f = Font.CreateDynamicFontFromOSFont(
                new[] { "Arial", "Segoe UI", "Roboto", "Helvetica", "DejaVu Sans" }, 64);
            return f;
        }

        private void ConfigureQuality()
        {
            bool mobile = Application.isMobilePlatform;
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.shadowResolution = mobile ? ShadowResolution.Low : ShadowResolution.Medium;
            QualitySettings.shadowDistance = mobile ? 55f : 110f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.antiAliasing = mobile ? 0 : 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.pixelLightCount = mobile ? 1 : 2;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }

        private Material Mat(Color color, float metallic, float smoothness, Texture2D tex = null, float uScale = 1f, float vScale = 1f)
        {
            var m = new Material(_baseMat);
            m.name = "Generated";
            m.color = color;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (tex != null)
            {
                m.mainTexture = tex;
                m.mainTextureScale = new Vector2(uScale, vScale);
            }
            return m;
        }

        private void CreateMaterials()
        {
            RoadMat = AssetLibrary.TrackSurface(1f, 6f, 0.35f, 1.15f);
            CurbMat = Mat(Color.white, 0f, 0.30f, TextureFactory.Curb());
            GravelMat = AssetLibrary.PBR("Gravel", Color.white, 0f, 0.10f, 1f, 1f, 1.25f);
            GrassMat = AssetLibrary.PBR("Grass", Color.white, 0f, 0.07f, 1f, 1f, 0.85f);
            LineMat = Mat(new Color(0.95f, 0.95f, 0.9f), 0f, 0.2f);
            BarrierRedMat = Mat(new Color(0.80f, 0.08f, 0.12f), 0.15f, 0.35f);
            BarrierWhiteMat = Mat(new Color(0.92f, 0.92f, 0.88f), 0.1f, 0.35f);
            DarkMat = Mat(new Color(0.055f, 0.06f, 0.075f), 0.55f, 0.45f);
            MetalMat = Mat(new Color(0.62f, 0.64f, 0.68f), 0.85f, 0.65f);
            CrowdMat = Mat(Color.white, 0f, 0.2f, TextureFactory.Crowd());
            CrowdShirtMats = new[]
            {
                Mat(new Color(0.82f, 0.12f, 0.12f), 0.05f, 0.25f),
                Mat(new Color(0.10f, 0.30f, 0.78f), 0.05f, 0.25f),
                Mat(new Color(0.95f, 0.68f, 0.08f), 0.05f, 0.25f),
                Mat(new Color(0.10f, 0.58f, 0.34f), 0.05f, 0.25f),
                Mat(new Color(0.88f, 0.88f, 0.86f), 0.05f, 0.25f)
            };
            CrowdSkinMat = Mat(new Color(0.72f, 0.49f, 0.34f), 0f, 0.22f);
            ConcreteMat = AssetLibrary.PBR("Concrete", new Color(0.68f, 0.69f, 0.71f), 0.05f, 0.24f, 2f, 2f, 0.7f);
            TreeMat = Mat(new Color(0.12f, 0.36f, 0.16f), 0f, 0.1f);
            TreeMat2 = Mat(new Color(0.18f, 0.46f, 0.20f), 0f, 0.1f);
            TrunkMat = Mat(new Color(0.26f, 0.16f, 0.08f), 0f, 0.1f);
            MountainMat = Mat(new Color(0.52f, 0.60f, 0.72f), 0f, 0.08f);
            CloudMat = Mat(new Color(0.96f, 0.97f, 0.99f), 0f, 0.05f);
            CloudMat.EnableKeyword("_EMISSION");
            CloudMat.SetColor("_EmissionColor", new Color(0.62f, 0.68f, 0.78f));
            BoardMat = Mat(Color.white, 0.1f, 0.3f);

            FenceMat = Mat(Color.white, 0.1f, 0.4f, TextureFactory.Fence(), 1f, 1f);
            FenceMat.SetFloat("_Mode", 1);
            FenceMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            FenceMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            FenceMat.SetInt("_ZWrite", 1);
            FenceMat.DisableKeyword("_ALPHABLEND_ON");
            FenceMat.EnableKeyword("_ALPHATEST_ON");
            FenceMat.SetFloat("_Cutoff", 0.35f);
            FenceMat.renderQueue = 2450;
            FenceMat.SetOverrideTag("RenderType", "TransparentCutout");
            if (FenceMat.HasProperty("_Cull")) FenceMat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);

            BarrierPhysics = new PhysicsMaterial("Barrier")
            {
                dynamicFriction = 0.05f,
                staticFriction = 0.05f,
                bounciness = 0.12f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
        }

        private void CreateTrack()
        {
            TrackCatalog.Entry layout = TrackCatalog.Selected;
            Vector3[] control = layout.Points;

            // Real layouts are kilometres long: scale the sample count with the lap
            // so the road mesh stays smooth without exploding the point count.
            int samples = Mathf.Clamp(Mathf.RoundToInt(layout.Length * 0.35f), 900, 2000);
            Track = new Track(control, samples);
            Debug.Log("Track: " + layout.Name + " (" + layout.GrandPrix + "), " +
                      Track.Length.ToString("0") + " m, " + samples + " samples");

            var road = MeshFactory.Ribbon(Track, -FormulaRacer.Track.HalfWidth, FormulaRacer.Track.HalfWidth, 0f, 1f / 18f, false, 0f, 1f);
            var roadGo = MeshFactory.MeshObject("Road", road, RoadMat, 0, false);
            roadGo.transform.SetParent(Root, false);

            var curbL = MeshFactory.Ribbon(Track, -FormulaRacer.Track.CurbOuter, -FormulaRacer.Track.HalfWidth, 0.025f, 1f / 4f, false, 0f, 1f);
            var curbR = MeshFactory.Ribbon(Track, FormulaRacer.Track.HalfWidth, FormulaRacer.Track.CurbOuter, 0.025f, 1f / 4f, false, 0f, 1f);
            MeshFactory.MeshObject("CurbL", curbL, CurbMat, 0, false).transform.SetParent(Root, false);
            MeshFactory.MeshObject("CurbR", curbR, CurbMat, 0, false).transform.SetParent(Root, false);

            var runoffL = MeshFactory.Ribbon(Track, -FormulaRacer.Track.RunoffOuter, -FormulaRacer.Track.CurbOuter, 0.008f, 1f / 8f, false, 0f, 1f);
            var runoffR = MeshFactory.Ribbon(Track, FormulaRacer.Track.CurbOuter, FormulaRacer.Track.RunoffOuter, 0.008f, 1f / 8f, false, 0f, 1f);
            MeshFactory.MeshObject("RunoffL", runoffL, GravelMat, 0, false).transform.SetParent(Root, false);
            MeshFactory.MeshObject("RunoffR", runoffR, GravelMat, 0, false).transform.SetParent(Root, false);

            var grassL = MeshFactory.Ribbon(Track, -FormulaRacer.Track.RunoffOuter, -120f, -0.005f, 1f / 22f, true, -0.4f, 6f);
            var grassR = MeshFactory.Ribbon(Track, FormulaRacer.Track.RunoffOuter, 120f, -0.005f, 1f / 22f, true, -0.4f, 6f);
            MeshFactory.MeshObject("GrassL", grassL, GrassMat, 0, false).transform.SetParent(Root, false);
            MeshFactory.MeshObject("GrassR", grassR, GrassMat, 0, false).transform.SetParent(Root, false);

            // Painted white edge lines just inside the kerbs.
            for (int side = -1; side <= 1; side += 2)
            {
                float outer = side * (FormulaRacer.Track.HalfWidth - 0.18f);
                float inner = side * (FormulaRacer.Track.HalfWidth - 0.34f);
                var edge = MeshFactory.Ribbon(Track, inner, outer, 0.032f, 1f / 6f, false, 0f, 1f);
                MeshFactory.MeshObject("EdgeLine" + side, edge, LineMat, 0, false).transform.SetParent(Root, false);
            }

            // Invisible collision surface spanning road + runoff.
            var collisionMesh = MeshFactory.Ribbon(Track, -11f, 11f, -0.055f, 0.1f, false, 0f, 1f);
            var colGo = new GameObject("TrackCollision");
            colGo.layer = Car.GroundLayer;
            colGo.AddComponent<MeshFilter>().sharedMesh = collisionMesh;
            colGo.AddComponent<MeshCollider>().sharedMesh = collisionMesh;
            colGo.transform.SetParent(Root, false);
        }

        private void CreateGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.layer = Car.GroundLayer;
            ground.transform.SetParent(Root, false);
            ground.transform.position = new Vector3(0f, -0.45f, 0f);
            float groundExtent = Mathf.Max(2600f, Mathf.Max(Track.Bounds.size.x, Track.Bounds.size.z) + 700f);
            ground.transform.localScale = new Vector3(groundExtent / 10f, 1f, groundExtent / 10f);
            var mr = ground.GetComponent<MeshRenderer>();
            Material groundGrass = AssetLibrary.PBR("Grass", Color.white, 0f, 0.05f, 180f, 180f, 0.6f);
            if (groundGrass.mainTexture == null) groundGrass.mainTexture = TextureFactory.Grass();
            mr.sharedMaterial = groundGrass;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var mc = ground.GetComponent<MeshCollider>();
            if (mc != null) mc.sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
        }

        /// <summary>Corner-specific runoff and safety dressing, adapted to the selected venue.</summary>
        private void CreateCircuitEnvironment()
        {
            TrackCatalog.Entry circuit = TrackCatalog.Selected;
            bool street = circuit.Name == "Monaco" || circuit.Name == "Singapore" ||
                circuit.Name == "Las Vegas" || circuit.Name == "Baku" || circuit.Name == "Jeddah" ||
                circuit.Name == "Miami" || circuit.Name == "Abu Dhabi";
            Material apronMat = Mat(street ? new Color(0.28f, 0.30f, 0.33f) :
                new Color(0.62f, 0.64f, 0.66f), 0.02f, 0.28f);
            Material paintedMat = Mat(street ? new Color(0.88f, 0.82f, 0.67f) :
                new Color(0.80f, 0.82f, 0.84f), 0f, 0.22f);
            Material tireMat = Mat(new Color(0.025f, 0.03f, 0.035f), 0.05f, 0.12f);
            var root = new GameObject(circuit.Name.Replace(" ", "") + "_CornerEnvironment").transform;
            root.SetParent(PropsRoot, false);

            // Six broad, low-profile paved escape aprons make the circuit feel less like a
            // uniform ribbon. Their positions follow the actual centreline and alternate sides.
            int apronCount = 6;
            for (int i = 0; i < apronCount; i++)
            {
                float d = Track.Length * (i + 0.12f) / apronCount;
                int side = (i % 2 == 0) ? 1 : -1;
                Vector3 centre = Track.PointAt(d);
                Vector3 right = Track.RightAt(d);
                Vector3 tangent = Track.TangentAt(d);
                Vector3 apronCentre = centre + right * (side * 19.5f);
                apronCentre.y = centre.y + 0.018f;
                Mesh apronMesh = MeshFactory.FlatQuad(apronCentre, right, tangent, 10.5f, 17f, 0.012f);
                var apron = MeshFactory.MeshObject("CornerRunoffApron_" + (i + 1), apronMesh, apronMat, 11, false);
                apron.transform.SetParent(root, false);

                // A painted inner boundary visually separates the paved escape area from grass.
                Vector3 stripeCentre = centre + right * (side * 12.4f);
                stripeCentre.y = centre.y + 0.035f;
                Mesh stripeMesh = MeshFactory.FlatQuad(stripeCentre, right, tangent, 0.16f, 16.5f, 0.014f);
                var stripe = MeshFactory.MeshObject("RunoffBoundary_" + (i + 1), stripeMesh, paintedMat, 11, false);
                stripe.transform.SetParent(root, false);

                if (!street && i % 2 == 0)
                {
                    // Short tyre stacks behind the paved trap, outside the collision barrier.
                    Vector3 stackCentre = centre + right * (side * 25.5f);
                    stackCentre.y = centre.y + 0.48f;
                    Quaternion rotation = Quaternion.LookRotation(tangent, Vector3.up);
                    for (int tyre = 0; tyre < 5; tyre++)
                    {
                        var stack = Part(root, PrimitiveType.Cylinder, "CornerTyreStack",
                            stackCentre + tangent * ((tyre - 2) * 0.72f), rotation.eulerAngles,
                            new Vector3(0.72f, 0.46f, 0.72f), tireMat);
                        stack.transform.position = stackCentre + tangent * ((tyre - 2) * 0.72f);
                        stack.transform.rotation = rotation;
                    }
                }
            }
        }

        /// <summary>Venue-branded freestanding structures placed outside the safety fence.</summary>
        private void CreateCircuitSponsorStructures()
        {
            TrackCatalog.Entry circuit = TrackCatalog.Selected;
            string venue = circuit.Name.ToUpperInvariant();
            Material frameMat = Mat(new Color(0.035f, 0.045f, 0.06f), 0.45f, 0.5f);
            Material faceMat = Mat(new Color(0.82f, 0.12f, 0.10f), 0.08f, 0.32f);
            Material lightMat = Mat(new Color(0.92f, 0.92f, 0.88f), 0.05f, 0.25f);
            var root = new GameObject(circuit.Name.Replace(" ", "") + "_TracksideBranding").transform;
            root.SetParent(PropsRoot, false);
            for (int i = 0; i < 4; i++)
            {
                float d = Track.Length * (i + 0.18f) / 4f;
                int side = i % 2 == 0 ? -1 : 1;
                Vector3 p = Track.PointAt(d);
                Vector3 right = Track.RightAt(d);
                Vector3 outward = right * side;
                Vector3 position = p + outward * (FormulaRacer.Track.BarrierOffset + 5.2f);
                position.y = Mathf.Max(0f, p.y);
                var structure = new GameObject("VenueSponsor_" + (i + 1)).transform;
                structure.SetParent(root, false);
                structure.SetPositionAndRotation(position, Quaternion.LookRotation(-outward, Vector3.up));
                Part(structure, PrimitiveType.Cube, "SponsorFrame",
                    new Vector3(0f, 2.3f, 0f), Vector3.zero, new Vector3(8.8f, 4.6f, 0.32f), frameMat);
                Part(structure, PrimitiveType.Cube, "SponsorFace",
                    new Vector3(0f, 2.3f, -0.19f), Vector3.zero, new Vector3(8.25f, 3.9f, 0.08f),
                    i % 2 == 0 ? faceMat : lightMat);
                CreateText(structure, venue, new Vector3(0f, 2.3f, -0.25f),
                    Quaternion.identity, 0.048f, i % 2 == 0 ? Color.white : Color.black,
                    TextAnchor.MiddleCenter);
                Part(structure, PrimitiveType.Cube, "SupportLeft",
                    new Vector3(-3.8f, -0.65f, 0f), Vector3.zero, new Vector3(0.22f, 1.3f, 0.22f), MetalMat);
                Part(structure, PrimitiveType.Cube, "SupportRight",
                    new Vector3(3.8f, -0.65f, 0f), Vector3.zero, new Vector3(0.22f, 1.3f, 0.22f), MetalMat);
            }
        }

        public void GetGridPose(int slot, out Vector3 position, out Quaternion rotation)
        {
            int row = slot / 2;
            int col = slot % 2;
            float d = -9f - row * 9f;
            float lateral = col == 0 ? -3.2f : 3.2f;
            position = Track.PointAt(d) + Track.RightAt(d) * lateral;
            position.y += 0.62f;
            rotation = Quaternion.LookRotation(Track.TangentAt(d), Vector3.up);
        }

        private void CreateStartArea()
        {
            Vector3 centre = Track.PointAt(0.9f);
            Vector3 right = Track.RightAt(0.9f);
            Vector3 fwd = Track.TangentAt(0.9f);
            var line = MeshFactory.FlatQuad(centre, right, fwd, FormulaRacer.Track.HalfWidth, 1.6f, 0.04f);
            MeshFactory.MeshObject("StartLine", line, Mat(Color.white, 0f, 0.3f, TextureFactory.Checker()), 0, false)
                .transform.SetParent(Root, false);

            for (int slot = 0; slot < 10; slot++)
            {
                Vector3 pos;
                Quaternion rot;
                GetGridPose(slot, out pos, out rot);
                pos.y -= 0.58f;
                Vector3 gridRight = rot * Vector3.right;
                Vector3 gridForward = rot * Vector3.forward;
                var quad = MeshFactory.FlatQuad(pos, gridRight, gridForward, 1.05f, 0.13f, 0.045f);
                MeshFactory.MeshObject("Grid" + slot, quad, LineMat, 0, false).transform.SetParent(Root, false);
            }
        }

        /// <summary>Circular display mat the hero car sits on in the main menu.</summary>
        private void CreateMenuStage()
        {
            var root = new GameObject("MenuStage").transform;
            MenuStage = root;
            const float d = -20f;
            Vector3 centre = Track.PointAt(d);
            Quaternion rot = Quaternion.LookRotation(Track.TangentAt(d), Vector3.up);
            root.SetPositionAndRotation(centre, rot);

            Material rim = Mat(new Color(0.04f, 0.05f, 0.07f), 0.55f, 0.72f);
            Material ring = Mat(new Color(0.02f, 0.02f, 0.025f), 0.10f, 0.40f);
            ring.EnableKeyword("_EMISSION");
            ring.SetColor("_EmissionColor", new Color(0.95f, 0.66f, 0.07f) * 1.9f);
            ring.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            Material floor = Mat(new Color(0.012f, 0.016f, 0.024f), 0.42f, 0.78f);

            StageDisc(root, centre + Vector3.up * 0.020f, rot, 5.20f, 0.020f, rim);
            StageDisc(root, centre + Vector3.up * 0.032f, rot, 4.94f, 0.020f, ring);
            StageDisc(root, centre + Vector3.up * 0.044f, rot, 4.62f, 0.020f, floor);

            root.gameObject.SetActive(false);
        }

        private void StageDisc(Transform parent, Vector3 pos, Quaternion rot,
                               float radius, float thickness, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "StageDisc";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = new Vector3(radius * 2f, thickness * 0.5f, radius * 2f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        private void CreateBarriers()
        {
            var root = new GameObject("Barriers").transform;
            root.SetParent(Root, false);
            root.gameObject.layer = Car.WallLayer;
            int steps = Mathf.CeilToInt(Track.Length / 8f);
            for (int i = 0; i < steps; i++)
            {
                float d = i * 8f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pos = Track.PointAt(d) + Track.RightAt(d) * (side * FormulaRacer.Track.BarrierOffset);
                    pos.y += 0.56f;
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "Barrier";
                    cube.layer = Car.WallLayer;
                    cube.transform.SetParent(root, false);
                    cube.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Track.TangentAt(d), Vector3.up));
                    cube.transform.localScale = new Vector3(0.30f, 1.12f, 8.35f);
                    var mr = cube.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = i % 2 == 0 ? BarrierRedMat : BarrierWhiteMat;
                    var bc = cube.GetComponent<BoxCollider>();
                    if (bc != null) bc.material = BarrierPhysics;
                    if (side < 0) cube.name = "BarrierL";
                }
            }
            StaticBatchingUtility.Combine(root.gameObject);
        }

        /// <summary>Repeating barrier joints, support feet and reflective safety markers.</summary>
        private void CreateBarrierDetails()
        {
            Material supportMat = Mat(new Color(0.20f, 0.22f, 0.25f), 0.65f, 0.48f);
            Material reflectorMat = Mat(new Color(1f, 0.78f, 0.20f), 0.05f, 0.25f);
            reflectorMat.EnableKeyword("_EMISSION");
            reflectorMat.SetColor("_EmissionColor", new Color(0.75f, 0.42f, 0.08f));
            var root = new GameObject("BarrierDetails").transform;
            root.SetParent(PropsRoot, false);
            int count = Mathf.Clamp(Mathf.RoundToInt(Track.Length / 28f), 80, 260);
            for (int i = 0; i < count; i++)
            {
                float d = Track.Length * i / count;
                Vector3 p = Track.PointAt(d);
                Vector3 right = Track.RightAt(d);
                Quaternion rot = Quaternion.LookRotation(Track.TangentAt(d), Vector3.up);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 basePos = p + right * (side * (FormulaRacer.Track.BarrierOffset + 0.12f));
                    basePos.y = p.y + 0.08f;
                    var joint = Part(root, PrimitiveType.Cube, "BarrierJoint",
                        basePos, rot.eulerAngles, new Vector3(0.42f, 0.16f, 0.42f), supportMat);
                    joint.transform.position = basePos;
                    var reflector = Part(root, PrimitiveType.Cube, "BarrierReflector",
                        basePos + Vector3.up * 0.78f + right * (side * 0.20f),
                        rot.eulerAngles, new Vector3(0.07f, 0.24f, 0.12f), reflectorMat);
                    reflector.transform.position = basePos + Vector3.up * 0.78f + right * (side * 0.20f);
                }
            }
        }

        /// <summary>Continuous chain-link catch fence above the barriers, both sides of the track.</summary>
        private void CreateFence()
        {
            float step = 4f;
            int segments = Mathf.CeilToInt(Track.Length / step);
            for (int side = -1; side <= 1; side += 2)
            {
                var verts = new System.Collections.Generic.List<Vector3>();
                var uvs = new System.Collections.Generic.List<Vector2>();
                var tris = new System.Collections.Generic.List<int>();
                for (int i = 0; i <= segments; i++)
                {
                    float d = i * step;
                    Vector3 c = Track.PointAt(d);
                    Vector3 r = Track.RightAt(d);
                    Vector3 basePos = c + r * (side * (FormulaRacer.Track.BarrierOffset + 0.35f));
                    float bottom = c.y + 1.12f;
                    float top = bottom + 1.6f;
                    verts.Add(new Vector3(basePos.x, bottom, basePos.z));
                    verts.Add(new Vector3(basePos.x, top, basePos.z));
                    float u = d / 3.2f;
                    uvs.Add(new Vector2(u, 0f));
                    uvs.Add(new Vector2(u, 1f));
                    if (i < segments)
                    {
                        int a = i * 2, b = a + 1, c2 = a + 2, d2 = a + 3;
                        tris.Add(a); tris.Add(c2); tris.Add(b);
                        tris.Add(b); tris.Add(c2); tris.Add(d2);
                    }
                }
                var mesh = new Mesh { name = "Fence" + (side < 0 ? "L" : "R") };
                mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(verts);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var go = MeshFactory.MeshObject("Fence", mesh, FenceMat, 11, false);
                go.transform.SetParent(Root, false);
            }
        }


        /// <summary>Marshal posts and elevated broadcast cameras distributed around the lap.</summary>
        private void CreateTracksideDetails()
        {
            Material marshalPaint = Mat(new Color(1f, 0.72f, 0.08f), 0.05f, 0.28f);
            Material postWhite = Mat(new Color(0.88f, 0.90f, 0.92f), 0.08f, 0.34f);
            Material cameraDark = Mat(new Color(0.035f, 0.045f, 0.06f), 0.45f, 0.62f);
            Material cameraLens = Mat(new Color(0.08f, 0.20f, 0.28f), 0.55f, 0.82f);

            // A marshal station every ~300 m, alternating sides to avoid visual repetition.
            int marshalCount = Mathf.Clamp(Mathf.RoundToInt(Track.Length / 300f), 12, 28);
            for (int i = 0; i < marshalCount; i++)
            {
                float d = Track.Length * (i + 0.5f) / marshalCount;
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 point = Track.PointAt(d);
                Vector3 right = Track.RightAt(d);
                Vector3 tangent = Track.TangentAt(d);
                Vector3 position = point + right * (side * (FormulaRacer.Track.BarrierOffset + 7.5f));
                position.y = Mathf.Max(0f, point.y);
                var station = new GameObject("MarshalPost_" + (i + 1).ToString("00")).transform;
                station.SetParent(PropsRoot, false);
                station.SetPositionAndRotation(position, Quaternion.LookRotation(tangent, Vector3.up));

                Part(station, PrimitiveType.Cube, "RaisedPlatform", new Vector3(0f, 0.22f, 0f),
                     Vector3.zero, new Vector3(3.8f, 0.44f, 3.0f), ConcreteMat);
                Part(station, PrimitiveType.Cube, "MarshalShelter", new Vector3(0f, 1.75f, 0f),
                     Vector3.zero, new Vector3(2.8f, 2.7f, 2.25f), marshalPaint);
                Part(station, PrimitiveType.Cube, "ShelterWindow", new Vector3(0f, 1.85f, 1.14f),
                     Vector3.zero, new Vector3(1.8f, 1.0f, 0.06f), cameraLens);
                Part(station, PrimitiveType.Cube, "ShelterRoof", new Vector3(0f, 3.15f, 0f),
                     Vector3.zero, new Vector3(3.15f, 0.22f, 2.55f), cameraDark);
                Part(station, PrimitiveType.Cube, "NumberPanel", new Vector3(0f, 2.55f, 1.18f),
                     Vector3.zero, new Vector3(1.0f, 0.42f, 0.08f), postWhite);
                CreateText(station, (i + 1).ToString("00"), new Vector3(0f, 2.55f, 1.235f),
                           Quaternion.identity, 0.035f, Color.black, TextAnchor.MiddleCenter);
                Part(station, PrimitiveType.Cylinder, "FlagPole", new Vector3(1.45f, 2.35f, -0.7f),
                     Vector3.zero, new Vector3(0.07f, 1.65f, 0.07f), MetalMat);
                Part(station, PrimitiveType.Cube, "YellowFlag", new Vector3(1.8f, 3.05f, -0.7f),
                     new Vector3(0f, 0f, -8f), new Vector3(0.8f, 0.48f, 0.06f), marshalPaint);
            }

            // Broadcast cameras sit above fence height with a clear view down the racing line.
            int cameraCount = Mathf.Clamp(Mathf.RoundToInt(Track.Length / 520f), 8, 18);
            for (int i = 0; i < cameraCount; i++)
            {
                float d = Track.Length * (i + 0.25f) / cameraCount;
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 point = Track.PointAt(d);
                Vector3 right = Track.RightAt(d);
                Vector3 tangent = Track.TangentAt(d);
                Vector3 position = point + right * (side * (FormulaRacer.Track.BarrierOffset + 10.5f));
                position.y = Mathf.Max(0f, point.y);
                var platform = new GameObject("BroadcastCamera_" + (i + 1).ToString("00")).transform;
                platform.SetParent(PropsRoot, false);
                platform.SetPositionAndRotation(position, Quaternion.LookRotation(-right * side, Vector3.up));

                Part(platform, PrimitiveType.Cube, "CameraDeck", new Vector3(0f, 4.0f, 0f),
                     Vector3.zero, new Vector3(3.2f, 0.28f, 2.6f), DarkMat);
                for (int leg = -1; leg <= 1; leg += 2)
                    Part(platform, PrimitiveType.Cube, "SupportLeg",
                         new Vector3(leg * 1.15f, 2.0f, 0f), Vector3.zero,
                         new Vector3(0.16f, 3.8f, 0.16f), MetalMat);
                Part(platform, PrimitiveType.Cube, "CameraBody", new Vector3(0f, 4.85f, 0.35f),
                     Vector3.zero, new Vector3(1.05f, 0.72f, 1.35f), cameraDark);
                Part(platform, PrimitiveType.Cylinder, "CameraLens", new Vector3(0f, 4.82f, 1.12f),
                     new Vector3(90f, 0f, 0f), new Vector3(0.42f, 0.52f, 0.42f), cameraLens);
                Part(platform, PrimitiveType.Cube, "CameraMonitor", new Vector3(-0.85f, 4.55f, -0.2f),
                     Vector3.zero, new Vector3(0.65f, 0.48f, 0.12f), cameraLens);
            }
        }

        private void CreateGrandstand(float progress, float side, float distance)
        {
            Vector3 trackPoint = Track.PointAt(progress);
            Vector3 trackRight = Track.RightAt(progress);
            Vector3 basePos = trackPoint + trackRight * (side * distance);
            basePos.y = Mathf.Max(0f, trackPoint.y) - 0.2f;

            var root = new GameObject("Grandstand_" + Mathf.RoundToInt(progress)).transform;
            root.SetParent(PropsRoot, false);
            root.position = basePos;
            root.rotation = Quaternion.LookRotation(side > 0f ? -trackRight : trackRight, Vector3.up);

            // Concrete stepped terrace and a proper roofed grandstand silhouette.
            Part(root, PrimitiveType.Cube, "Foundation", new Vector3(0f, 0.65f, 0f),
                 Vector3.zero, new Vector3(58f, 1.3f, 19f), ConcreteMat);
            Part(root, PrimitiveType.Cube, "RearWall", new Vector3(0f, 4.1f, -7.7f),
                 Vector3.zero, new Vector3(57f, 7f, 0.65f), DarkMat);

            for (int row = 0; row < 8; row++)
            {
                float y = 1.65f + row * 0.82f;
                float z = 6.5f - row * 1.72f;
                float width = 55f - row * 0.55f;
                Part(root, PrimitiveType.Cube, "TerraceRow",
                     new Vector3(0f, y, z), Vector3.zero,
                     new Vector3(width, 0.32f, 2.15f), ConcreteMat);
                Part(root, PrimitiveType.Cube, "SeatRow",
                     new Vector3(0f, y + 0.28f, z - 0.25f), Vector3.zero,
                     new Vector3(width - 1f, 0.28f, 0.62f), CrowdMat);
            }

            // Roof profile varies between permanent circuits and compact street venues.
            bool streetVenue = TrackCatalog.Selected.Name == "Monaco" ||
                TrackCatalog.Selected.Name == "Singapore" || TrackCatalog.Selected.Name == "Las Vegas" ||
                TrackCatalog.Selected.Name == "Baku" || TrackCatalog.Selected.Name == "Jeddah" ||
                TrackCatalog.Selected.Name == "Miami" || TrackCatalog.Selected.Name == "Abu Dhabi";
            float roofHeight = streetVenue ? 10.2f : 9.3f;
            Part(root, PrimitiveType.Cube, "Roof", new Vector3(0f, roofHeight, -0.5f),
                 new Vector3(streetVenue ? -1.5f : -4f, 0f, 0f),
                 new Vector3(streetVenue ? 57f : 61f, 0.55f, streetVenue ? 14f : 18f), DarkMat);
            Part(root, PrimitiveType.Cube, "RoofFascia", new Vector3(0f, roofHeight - 0.3f, 7.7f),
                 Vector3.zero, new Vector3(61f, 0.8f, 0.45f), streetVenue ? MetalMat : BarrierRedMat);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Part(root, PrimitiveType.Cube, "Support",
                         new Vector3(x * 27.5f, 4.8f, z * 7.2f), Vector3.zero,
                         new Vector3(0.5f, 9.6f, 0.5f), MetalMat);
                }
            }

            // Individually modelled low-poly fans replace the flat crowd billboard.
            var crowdRoot = new GameObject("AnimatedCrowd").transform;
            crowdRoot.SetParent(Root, false);
            crowdRoot.position = basePos;
            crowdRoot.rotation = root.rotation;
            var cheeringArms = new System.Collections.Generic.List<Transform>();
            var wavingFlags = new System.Collections.Generic.List<Transform>();
            var rng = new System.Random(Mathf.RoundToInt(progress * 17f) + 410);
            for (int row = 0; row < 3; row++)
            {
                float y = 2.0f + row * 1.45f;
                float z = 5.7f - row * 1.72f;
                for (int col = 0; col < 6; col++)
                {
                    float x = -21f + col * 8.4f + (row % 2) * 1.2f;
                    var fan = new GameObject("3D_Spectator").transform;
                    fan.SetParent(crowdRoot, false);
                    fan.localPosition = new Vector3(x, y, z);
                    fan.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 14f - 7f, 0f);
                    Material shirt = CrowdShirtMats[rng.Next(CrowdShirtMats.Length)];
                    Part(fan, PrimitiveType.Capsule, "FanBody", new Vector3(0f, 0.46f, 0f),
                         Vector3.zero, new Vector3(0.38f, 0.48f, 0.28f), shirt);
                    Part(fan, PrimitiveType.Sphere, "FanHead", new Vector3(0f, 1.02f, 0f),
                         Vector3.zero, new Vector3(0.29f, 0.32f, 0.29f), CrowdSkinMat);
                    for (int arm = -1; arm <= 1; arm += 2)
                    {
                        var pivot = new GameObject("CheeringArm").transform;
                        pivot.SetParent(fan, false);
                        pivot.localPosition = new Vector3(arm * 0.20f, 0.76f, 0f);
                        Part(pivot, PrimitiveType.Capsule, "Arm", new Vector3(arm * 0.02f, 0.22f, 0f),
                             new Vector3(0f, 0f, arm * -24f), new Vector3(0.12f, 0.34f, 0.12f), CrowdSkinMat);
                        cheeringArms.Add(pivot);
                    }
                }
            }

            // Track-facing flags use individual transforms so the cloth visibly waves.
            for (int flag = -1; flag <= 1; flag += 2)
            {
                Vector3 polePos = new Vector3(flag * 26f, 5.3f, 7.5f);
                Part(crowdRoot, PrimitiveType.Cylinder, "FlagPole", polePos + Vector3.up * 1.6f,
                     Vector3.zero, new Vector3(0.055f, 1.6f, 0.055f), MetalMat);
                var cloth = Part(crowdRoot, PrimitiveType.Cube, "WavingFlag",
                     polePos + new Vector3(flag * 0.9f, 2.75f, 0f),
                     new Vector3(0f, 0f, flag * -4f), new Vector3(1.8f, 0.95f, 0.035f),
                     flag < 0 ? BarrierRedMat : BoardMat);
                wavingFlags.Add(cloth.transform);
            }

            Part(root, PrimitiveType.Cube, "StandSign",
                 new Vector3(0f, 7.9f, 8.0f), Vector3.zero,
                 new Vector3(25f, 1.0f, 0.28f), BoardMat);
            CreateText(root, "GRAND PRIX  •  RACE DAY",
                 new Vector3(0f, 7.88f, 8.17f), Quaternion.identity,
                 0.085f, Color.white, TextAnchor.MiddleCenter);

            var crowdMotion = crowdRoot.gameObject.AddComponent<CrowdAnimator>();
            crowdMotion.Initialize(cheeringArms.ToArray(), wavingFlags.ToArray());
        }

        private void CreatePitComplex()
        {
            TrackCatalog.Entry circuit = TrackCatalog.Selected;
            string circuitName = circuit.Name;
            bool streetCircuit = circuitName == "Monaco" || circuitName == "Singapore" ||
                circuitName == "Las Vegas" || circuitName == "Baku" || circuitName == "Jeddah" ||
                circuitName == "Miami" || circuitName == "Abu Dhabi" || circuitName == "Albert Park";
            Color accent = streetCircuit ? new Color(0.12f, 0.18f, 0.27f) :
                                             new Color(0.18f, 0.22f, 0.25f);
            Material facade = Mat(accent, 0.18f, 0.48f);
            Material glass = Mat(new Color(0.10f, 0.23f, 0.34f), 0.35f, 0.82f);
            Material garage = Mat(new Color(0.045f, 0.055f, 0.07f), 0.15f, 0.35f);
            Material trim = Mat(new Color(0.86f, 0.13f, 0.12f), 0.2f, 0.55f);

            Vector3 start = Track.PointAt(0f);
            Vector3 right = Track.RightAt(0f);
            var complex = new GameObject(circuitName.Replace(" ", "") + "_PitAndPaddock").transform;
            complex.SetParent(PropsRoot, false);
            complex.position = start + right * 39f;
            // Local X follows the racing line; the garage doors face back toward the circuit.
            complex.rotation = Quaternion.LookRotation(-right, Vector3.up);

            float upperHeight = streetCircuit ? 13.5f : 9.5f;
            Part(complex, PrimitiveType.Cube, "PitBuildingBase", new Vector3(0f, 4.2f, 0f),
                 Vector3.zero, new Vector3(105f, 8.4f, 19f), facade);
            Part(complex, PrimitiveType.Cube, "PitRoof", new Vector3(0f, 8.55f, 0f),
                 Vector3.zero, new Vector3(108f, 0.55f, 21f), DarkMat);
            Part(complex, PrimitiveType.Cube, "RaceControlUpper", new Vector3(0f, upperHeight, -5.5f),
                 Vector3.zero, new Vector3(42f, 5.2f, 8f), facade);
            Part(complex, PrimitiveType.Cube, "ControlGlass", new Vector3(0f, upperHeight + 0.1f, -1.35f),
                 Vector3.zero, new Vector3(39f, 2.5f, 0.18f), glass);
            Part(complex, PrimitiveType.Cube, "PitSignBand", new Vector3(0f, 7.7f, 9.65f),
                 Vector3.zero, new Vector3(103f, 0.75f, 0.28f), trim);

            for (int bay = 0; bay < 10; bay++)
            {
                float x = -45f + bay * 10f;
                Part(complex, PrimitiveType.Cube, "GarageDoor", new Vector3(x, 2.65f, 9.72f),
                     Vector3.zero, new Vector3(8.9f, 5.0f, 0.18f), garage);
                Part(complex, PrimitiveType.Cube, "GarageHeader", new Vector3(x, 5.25f, 9.84f),
                     Vector3.zero, new Vector3(9.0f, 0.28f, 0.2f), trim);
                Part(complex, PrimitiveType.Cube, "GarageWindow", new Vector3(x, 6.35f, 9.72f),
                     Vector3.zero, new Vector3(8.5f, 0.8f, 0.16f), glass);
                CreateText(complex, "PIT " + (bay + 1),
                    new Vector3(x, 5.62f, 9.92f), Quaternion.identity,
                    0.045f, Color.white, TextAnchor.MiddleCenter);
            }

            // Dedicated pit lane between the garages and the racing surface.
            // The short modular slabs follow the start straight so the lane remains aligned
            // with each circuit's own opening direction instead of using world-space axes.
            Material pitAsphalt = Mat(new Color(0.105f, 0.115f, 0.13f), 0.05f, 0.28f);
            Material pitMarking = Mat(new Color(0.92f, 0.93f, 0.88f), 0f, 0.22f);
            for (int segment = 0; segment < 22; segment++)
            {
                float x = -63f + segment * 6f;
                Part(complex, PrimitiveType.Cube, "PitLaneSurface",
                     new Vector3(x, 0.055f, 19f), Vector3.zero,
                     new Vector3(6.08f, 0.11f, 8.2f), pitAsphalt);
                Part(complex, PrimitiveType.Cube, "PitLaneTrackSideLine",
                     new Vector3(x, 0.12f, 23.0f), Vector3.zero,
                     new Vector3(6.08f, 0.025f, 0.12f), pitMarking);
                Part(complex, PrimitiveType.Cube, "PitLaneGarageSideLine",
                     new Vector3(x, 0.12f, 15.0f), Vector3.zero,
                     new Vector3(6.08f, 0.025f, 0.12f), pitMarking);
            }

            // Individual pit boxes are painted in front of the corresponding garage doors.
            for (int bay = 0; bay < 10; bay++)
            {
                float x = -45f + bay * 10f;
                Part(complex, PrimitiveType.Cube, "PitBoxFront",
                     new Vector3(x, 0.135f, 22.15f), Vector3.zero,
                     new Vector3(8.8f, 0.025f, 0.12f), pitMarking);
                Part(complex, PrimitiveType.Cube, "PitBoxRear",
                     new Vector3(x, 0.135f, 15.85f), Vector3.zero,
                     new Vector3(8.8f, 0.025f, 0.12f), pitMarking);
                for (int side = -1; side <= 1; side += 2)
                    Part(complex, PrimitiveType.Cube, "PitBoxSide",
                         new Vector3(x + side * 4.35f, 0.135f, 19f), Vector3.zero,
                         new Vector3(0.12f, 0.025f, 6.3f), pitMarking);
                CreateText(complex, "BOX " + (bay + 1),
                    new Vector3(x, 0.16f, 19f), Quaternion.Euler(90f, 0f, 0f),
                    0.035f, Color.white, TextAnchor.MiddleCenter);
            }

            // A continuous pit wall separates the lane from the main straight.
            Part(complex, PrimitiveType.Cube, "PitWall",
                 new Vector3(0f, 0.62f, 25.2f), Vector3.zero,
                 new Vector3(132f, 1.24f, 0.42f), ConcreteMat);
            Part(complex, PrimitiveType.Cube, "PitWallTop",
                 new Vector3(0f, 1.27f, 25.2f), Vector3.zero,
                 new Vector3(132f, 0.12f, 0.58f), BarrierRedMat);
            Part(complex, PrimitiveType.Cube, "PitSpeedLimitSign",
                 new Vector3(-61f, 2.0f, 24.8f), Vector3.zero,
                 new Vector3(3.2f, 2.4f, 0.18f), BoardMat);
            CreateText(complex, "PIT LANE",
                new Vector3(-61f, 2.0f, 24.92f), Quaternion.identity,
                0.055f, Color.white, TextAnchor.MiddleCenter);
            Part(complex, PrimitiveType.Cube, "PitExitMarker",
                 new Vector3(64f, 0.18f, 19f), Vector3.zero,
                 new Vector3(1.0f, 0.08f, 8.2f), trim);

            // Timing tower and hospitality blocks give each selected venue a recognisable paddock silhouette.
            var tower = new GameObject("TimingTower").transform;
            tower.SetParent(complex, false);
            tower.localPosition = new Vector3(54f, 0f, -2f);
            Part(tower, PrimitiveType.Cube, "Tower", new Vector3(0f, streetCircuit ? 13f : 10f, 0f),
                 Vector3.zero, new Vector3(12f, streetCircuit ? 26f : 20f, 14f), facade);
            for (int floor = 0; floor < 5; floor++)
                Part(tower, PrimitiveType.Cube, "TowerWindowBand",
                     new Vector3(0f, 5f + floor * 3.5f, 7.08f), Vector3.zero,
                     new Vector3(10.8f, 1.1f, 0.12f), glass);
            CreateText(tower, circuitName.ToUpperInvariant(),
                new Vector3(0f, streetCircuit ? 26.5f : 20.5f, 7.2f),
                Quaternion.identity, 0.055f, Color.white, TextAnchor.MiddleCenter);
            CreateText(complex, circuit.GrandPrix.ToUpperInvariant(),
                new Vector3(0f, 8.0f, 10.0f), Quaternion.identity,
                0.065f, Color.white, TextAnchor.MiddleCenter);

            if (streetCircuit)
            {
                for (int block = 0; block < 4; block++)
                {
                    float x = -58f + block * 28f;
                    float h = 22f + (block % 2) * 9f;
                    Part(complex, PrimitiveType.Cube, "CircuitCityBlock",
                         new Vector3(x, h * 0.5f, -23f), Vector3.zero,
                         new Vector3(23f, h, 12f), facade);
                    for (int floor = 0; floor < 5; floor++)
                        Part(complex, PrimitiveType.Cube, "CityWindowBand",
                             new Vector3(x, 4f + floor * 4f, -16.8f), Vector3.zero,
                             new Vector3(19f, 1.0f, 0.12f), glass);
                }
            }
            else
            {
                Part(complex, PrimitiveType.Cube, "PaddockHospitality",
                     new Vector3(-57f, 5.5f, -18f), Vector3.zero,
                     new Vector3(24f, 11f, 13f), facade);
                Part(complex, PrimitiveType.Cube, "HospitalityGlass",
                     new Vector3(-57f, 6.5f, -11.35f), Vector3.zero,
                     new Vector3(21f, 5.2f, 0.12f), glass);
            }

            CreateVenueLandmarks(complex, circuitName, facade, glass, trim);
        }

        /// <summary>Distinct low-cost landmark silhouettes for each venue.</summary>
        private void CreateVenueLandmarks(Transform parent, string circuitName,
                                         Material facade, Material glass, Material trim)
        {
            Material dark = Mat(new Color(0.075f, 0.09f, 0.12f), 0.22f, 0.58f);
            Material light = Mat(new Color(0.72f, 0.75f, 0.77f), 0.12f, 0.42f);
            Material water = Mat(new Color(0.035f, 0.24f, 0.34f), 0.42f, 0.76f);

            switch (circuitName)
            {
                case "Monza":
                    Part(parent, PrimitiveType.Cube, "MonzaArchLeft", new Vector3(-72f, 5f, -35f), Vector3.zero, new Vector3(2f, 10f, 2f), light);
                    Part(parent, PrimitiveType.Cube, "MonzaArchRight", new Vector3(-48f, 5f, -35f), Vector3.zero, new Vector3(2f, 10f, 2f), light);
                    Part(parent, PrimitiveType.Cube, "MonzaArchTop", new Vector3(-60f, 10f, -35f), Vector3.zero, new Vector3(26f, 2f, 2f), trim);
                    break;
                case "Monaco":
                    Part(parent, PrimitiveType.Cube, "MonacoHarbourWater", new Vector3(-65f, 0.15f, -42f), Vector3.zero, new Vector3(58f, 0.2f, 26f), water);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -86f + i * 14f;
                        Part(parent, PrimitiveType.Cube, "MonacoYachtHull", new Vector3(x, 1.1f, -42f), Vector3.zero, new Vector3(10f, 1.3f, 3.2f), light);
                        Part(parent, PrimitiveType.Cube, "MonacoYachtDeck", new Vector3(x, 2.2f, -42f), Vector3.zero, new Vector3(5f, 1f, 2.8f), glass);
                    }
                    break;
                case "Shanghai":
                    Part(parent, PrimitiveType.Cylinder, "ShanghaiPagodaBase", new Vector3(-72f, 4f, -38f), Vector3.zero, new Vector3(13f, 4f, 13f), trim);
                    Part(parent, PrimitiveType.Cylinder, "ShanghaiPagodaUpper", new Vector3(-72f, 8f, -38f), Vector3.zero, new Vector3(9f, 4f, 9f), facade);
                    Part(parent, PrimitiveType.Cylinder, "ShanghaiPagodaRoof", new Vector3(-72f, 10.5f, -38f), Vector3.zero, new Vector3(16f, 1.2f, 16f), dark);
                    break;
                case "Suzuka":
                    Part(parent, PrimitiveType.Cylinder, "SuzukaFerrisWheel", new Vector3(-72f, 15f, -38f), new Vector3(90f, 0f, 0f), new Vector3(1f, 11f, 11f), trim);
                    Part(parent, PrimitiveType.Cylinder, "SuzukaWheelHub", new Vector3(-72f, 15f, -38f), new Vector3(90f, 0f, 0f), new Vector3(2f, 1.2f, 1.2f), light);
                    for (int i = 0; i < 8; i++)
                        Part(parent, PrimitiveType.Cube, "SuzukaWheelSpoke", new Vector3(-72f, 15f, -38f), new Vector3(0f, 0f, i * 45f), new Vector3(0.2f, 10.5f, 0.2f), light);
                    break;
                case "Silverstone":
                    Part(parent, PrimitiveType.Cube, "SilverstoneWing", new Vector3(-60f, 4.5f, -39f), Vector3.zero, new Vector3(68f, 9f, 16f), dark);
                    Part(parent, PrimitiveType.Cube, "SilverstoneWingGlass", new Vector3(-60f, 4.7f, -30.8f), Vector3.zero, new Vector3(62f, 5.8f, 0.15f), glass);
                    Part(parent, PrimitiveType.Cube, "SilverstoneWingRoof", new Vector3(-60f, 9.2f, -39f), Vector3.zero, new Vector3(71f, 0.9f, 18f), trim);
                    break;
                case "Singapore":
                    for (int i = 0; i < 3; i++)
                        Part(parent, PrimitiveType.Cube, "SingaporeMarinaTower", new Vector3(-78f + i * 18f, 18f, -42f), Vector3.zero, new Vector3(15f, 36f, 13f), glass);
                    Part(parent, PrimitiveType.Cube, "SingaporeSkyPark", new Vector3(-60f, 37f, -42f), Vector3.zero, new Vector3(62f, 2.2f, 17f), trim);
                    break;
                case "Baku":
                    Part(parent, PrimitiveType.Cube, "BakuFlameTowerLeft", new Vector3(-72f, 19f, -42f), new Vector3(0f, 0f, -8f), new Vector3(8f, 38f, 9f), glass);
                    Part(parent, PrimitiveType.Cube, "BakuFlameTowerRight", new Vector3(80f, 16f, -42f), new Vector3(0f, 0f, 8f), new Vector3(8f, 32f, 9f), glass);
                    break;
                case "Las Vegas":
                    Part(parent, PrimitiveType.Sphere, "VegasSphere", new Vector3(-70f, 13f, -42f), Vector3.zero, new Vector3(27f, 27f, 27f), glass);
                    Part(parent, PrimitiveType.Cube, "VegasHotelTower", new Vector3(75f, 22f, -43f), Vector3.zero, new Vector3(20f, 44f, 13f), facade);
                    break;
                case "Miami":
                    Part(parent, PrimitiveType.Cube, "MiamiStadiumFacade", new Vector3(-76f, 9f, -38f), Vector3.zero, new Vector3(34f, 18f, 18f), dark);
                    Part(parent, PrimitiveType.Cube, "MiamiStadiumRoof", new Vector3(-76f, 18.5f, -38f), Vector3.zero, new Vector3(38f, 1.4f, 21f), trim);
                    break;
                case "Albert Park":
                case "Montreal":
                    Part(parent, PrimitiveType.Cube, "ParkPavilion", new Vector3(-76f, 4f, -34f), Vector3.zero, new Vector3(28f, 8f, 13f), light);
                    Part(parent, PrimitiveType.Cube, "ParkPavilionGlass", new Vector3(-76f, 4f, -27.3f), Vector3.zero, new Vector3(23f, 4.5f, 0.12f), glass);
                    break;
                case "Barcelona":
                case "Madring":
                    Part(parent, PrimitiveType.Cube, "SpanishGrandstand", new Vector3(-74f, 7f, -36f), Vector3.zero, new Vector3(34f, 14f, 18f), light);
                    Part(parent, PrimitiveType.Cube, "SpanishGrandstandRoof", new Vector3(-74f, 14.5f, -36f), Vector3.zero, new Vector3(38f, 1.2f, 20f), trim);
                    break;
                case "Spielberg":
                case "Spa":
                case "Zandvoort":
                case "Hungaroring":
                    Part(parent, PrimitiveType.Cube, "AlpinePaddockChalet", new Vector3(-72f, 5f, -36f), Vector3.zero, new Vector3(27f, 10f, 15f), light);
                    Part(parent, PrimitiveType.Cube, "AlpineChaletRoof", new Vector3(-72f, 10.5f, -36f), new Vector3(0f, 0f, 4f), new Vector3(30f, 1.3f, 18f), trim);
                    break;
                case "Mexico City":
                    Part(parent, PrimitiveType.Cube, "MexicoStadiumBowl", new Vector3(-72f, 7f, -39f), Vector3.zero, new Vector3(38f, 14f, 30f), dark);
                    Part(parent, PrimitiveType.Cylinder, "MexicoStadiumCanopy", new Vector3(-72f, 15f, -39f), Vector3.zero, new Vector3(22f, 1.2f, 22f), trim);
                    break;
                case "Interlagos":
                    Part(parent, PrimitiveType.Cube, "SaoPauloSkylineA", new Vector3(-72f, 17f, -42f), Vector3.zero, new Vector3(18f, 34f, 14f), glass);
                    Part(parent, PrimitiveType.Cube, "SaoPauloSkylineB", new Vector3(-49f, 12f, -42f), Vector3.zero, new Vector3(16f, 24f, 13f), facade);
                    break;
                case "Lusail":
                case "Yas Marina":
                    Part(parent, PrimitiveType.Cylinder, "DesertHotelTower", new Vector3(-72f, 17f, -42f), Vector3.zero, new Vector3(13f, 17f, 13f), glass);
                    Part(parent, PrimitiveType.Cube, "DesertHotelPodium", new Vector3(-72f, 6f, -42f), Vector3.zero, new Vector3(38f, 12f, 25f), facade);
                    Part(parent, PrimitiveType.Cube, "DesertHotelCanopy", new Vector3(-72f, 12.5f, -42f), Vector3.zero, new Vector3(42f, 1.2f, 28f), trim);
                    break;
                case "Sepang":
                    Part(parent, PrimitiveType.Cube, "SepangTwinTowerA", new Vector3(-73f, 18f, -43f), Vector3.zero, new Vector3(13f, 36f, 13f), light);
                    Part(parent, PrimitiveType.Cube, "SepangTwinTowerB", new Vector3(-50f, 18f, -43f), Vector3.zero, new Vector3(13f, 36f, 13f), light);
                    Part(parent, PrimitiveType.Cube, "SepangSkybridge", new Vector3(-61.5f, 23f, -43f), Vector3.zero, new Vector3(24f, 2f, 5f), trim);
                    break;
                case "COTA":
                    Part(parent, PrimitiveType.Cylinder, "CotaObservationTower", new Vector3(-72f, 18f, -40f), Vector3.zero, new Vector3(5f, 18f, 5f), trim);
                    Part(parent, PrimitiveType.Cube, "CotaTowerDeck", new Vector3(-72f, 36f, -40f), Vector3.zero, new Vector3(15f, 1.6f, 15f), dark);
                    break;
                default:
                    Part(parent, PrimitiveType.Cube, "CircuitVenuePavilion", new Vector3(-72f, 5f, -38f), Vector3.zero, new Vector3(30f, 10f, 16f), light);
                    Part(parent, PrimitiveType.Cube, "CircuitVenueGlass", new Vector3(-72f, 5f, -29.8f), Vector3.zero, new Vector3(26f, 6f, 0.15f), glass);
                    break;
            }
        }

        private void CreateGantry()
        {
            Vector3 pos = Track.PointAt(0f);
            Vector3 tangent = Track.TangentAt(0f);
            var root = new GameObject("StartGantry").transform;
            root.SetParent(PropsRoot, false);
            root.position = pos;
            root.rotation = Quaternion.LookRotation(tangent, Vector3.up);

            Part(root, PrimitiveType.Cube, "PostL", new Vector3(-9f, 4f, 0f), Vector3.zero, new Vector3(0.5f, 8f, 0.5f), DarkMat);
            Part(root, PrimitiveType.Cube, "PostR", new Vector3(9f, 4f, 0f), Vector3.zero, new Vector3(0.5f, 8f, 0.5f), DarkMat);
            Part(root, PrimitiveType.Cube, "Beam", new Vector3(0f, 8.2f, 0f), Vector3.zero, new Vector3(19f, 1.9f, 0.5f), DarkMat);
            Part(root, PrimitiveType.Cube, "Stripe", new Vector3(0f, 8.2f, -0.27f), Vector3.zero, new Vector3(18f, 0.25f, 0.04f), LineMat);

            CreateText(root, "FORMULA RACER", new Vector3(0f, 8.5f, -0.31f), Quaternion.identity, 0.13f, Color.white, TextAnchor.MiddleCenter);
            CreateText(root, "START  /  FINISH", new Vector3(0f, 7.75f, -0.31f), Quaternion.identity, 0.055f, new Color(1f, 0.82f, 0.15f), TextAnchor.MiddleCenter);
        }

        /// <summary>Track-spanning timing and sector gantries away from the start line.</summary>
        private void CreateTracksideGantries()
        {
            Material beamMat = Mat(new Color(0.055f, 0.065f, 0.08f), 0.62f, 0.58f);
            Material accentMat = Mat(new Color(0.95f, 0.12f, 0.08f), 0.15f, 0.35f);
            accentMat.EnableKeyword("_EMISSION");
            accentMat.SetColor("_EmissionColor", new Color(0.7f, 0.035f, 0.015f));
            string[] labels = { "SECTOR 1", "SECTOR 2", "SECTOR 3" };
            var root = new GameObject("TracksideGantries").transform;
            root.SetParent(PropsRoot, false);
            for (int i = 0; i < labels.Length; i++)
            {
                float d = Track.Length * (i + 1f) / 4f;
                Vector3 p = Track.PointAt(d);
                Quaternion rotation = Quaternion.LookRotation(Track.TangentAt(d), Vector3.up);
                var gantry = new GameObject("SectorGantry_" + (i + 1)).transform;
                gantry.SetParent(root, false);
                gantry.SetPositionAndRotation(p, rotation);
                Part(gantry, PrimitiveType.Cube, "LeftSupport", new Vector3(-12.4f, 4.4f, 0f),
                    Vector3.zero, new Vector3(0.48f, 8.8f, 0.55f), beamMat);
                Part(gantry, PrimitiveType.Cube, "RightSupport", new Vector3(12.4f, 4.4f, 0f),
                    Vector3.zero, new Vector3(0.48f, 8.8f, 0.55f), beamMat);
                Part(gantry, PrimitiveType.Cube, "OverheadBeam", new Vector3(0f, 8.75f, 0f),
                    Vector3.zero, new Vector3(25.4f, 1.15f, 0.75f), beamMat);
                Part(gantry, PrimitiveType.Cube, "BeamAccent", new Vector3(0f, 8.15f, -0.39f),
                    Vector3.zero, new Vector3(24.8f, 0.12f, 0.06f), accentMat);
                Part(gantry, PrimitiveType.Cube, "TimingPanel", new Vector3(0f, 7.55f, -0.42f),
                    Vector3.zero, new Vector3(5.4f, 0.78f, 0.12f), DarkMat);
                CreateText(gantry, labels[i], new Vector3(0f, 7.55f, -0.50f),
                    Quaternion.identity, 0.055f, Color.white, TextAnchor.MiddleCenter);
            }
        }

        /// <summary>Braking reference boards placed in consistent 200/150/100/50 m sequences.</summary>
        private void CreateDistanceBoards()
        {
            Material boardMat = Mat(new Color(0.92f, 0.94f, 0.96f), 0.08f, 0.30f);
            Material frameMat = Mat(new Color(0.055f, 0.06f, 0.07f), 0.55f, 0.48f);
            var root = new GameObject("BrakingDistanceBoards").transform;
            root.SetParent(PropsRoot, false);
            int zones = Mathf.Clamp(Mathf.RoundToInt(Track.Length / 1150f), 3, 7);
            int[] markers = { 200, 150, 100, 50 };
            for (int zone = 0; zone < zones; zone++)
            {
                float cornerDistance = Track.Length * (zone + 0.72f) / zones;
                int side = zone % 2 == 0 ? 1 : -1;
                for (int j = 0; j < markers.Length; j++)
                {
                    float d = cornerDistance - markers[j];
                    Vector3 p = Track.PointAt(d);
                    Vector3 right = Track.RightAt(d);
                    Vector3 outward = right * side;
                    Vector3 position = p + outward * (FormulaRacer.Track.BarrierOffset + 3.4f);
                    position.y = p.y + 1.35f;
                    var sign = new GameObject("Distance_" + markers[j] + "m").transform;
                    sign.SetParent(root, false);
                    sign.SetPositionAndRotation(position, Quaternion.LookRotation(outward, Vector3.up));
                    Part(sign, PrimitiveType.Cube, "BoardFrame", Vector3.zero, Vector3.zero,
                        new Vector3(1.35f, 1.05f, 0.16f), frameMat);
                    Part(sign, PrimitiveType.Cube, "BoardFace", new Vector3(0f, 0f, -0.095f),
                        Vector3.zero, new Vector3(1.19f, 0.89f, 0.035f), boardMat);
                    CreateText(sign, markers[j].ToString(), new Vector3(0f, 0f, -0.12f),
                        Quaternion.identity, 0.055f, Color.black, TextAnchor.MiddleCenter);
                    Part(sign, PrimitiveType.Cube, "Support", new Vector3(0f, -0.95f, 0f),
                        Vector3.zero, new Vector3(0.10f, 1.0f, 0.10f), MetalMat);
                }
            }
        }

        private void CreateTrees()
        {
            var rng = new System.Random(8181);
            Bounds b = Track.Bounds;
            int treeTarget = Mathf.Clamp(Mathf.RoundToInt(Track.Length / 30f), 70, 260);
            int made = 0, attempts = 0;
            while (made < treeTarget && attempts < treeTarget * 9)
            {
                attempts++;
                float x = b.min.x - 140f + (float)rng.NextDouble() * (b.size.x + 280f);
                float z = b.min.z - 140f + (float)rng.NextDouble() * (b.size.z + 280f);
                Vector3 pos = new Vector3(x, 0f, z);
                float progress = Track.ProgressAt(pos);
                float lateral = Mathf.Abs(Track.LateralOffset(pos));
                if (lateral < 19f || lateral > 230f) continue;

                float t = Mathf.Clamp01((lateral - 10.2f) / 120f);
                float groundY = Mathf.Lerp(Track.PointAt(progress).y, -0.35f, t);
                pos.y = groundY - 0.05f;
                float scale = 0.85f + (float)rng.NextDouble() * 0.7f;

                var tree = new GameObject("Tree").transform;
                tree.SetParent(PropsRoot, false);
                tree.position = pos;
                tree.localScale = Vector3.one * scale;
                tree.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                Part(tree, PrimitiveType.Cylinder, "Trunk", new Vector3(0f, 1.2f, 0f), Vector3.zero,
                    new Vector3(0.28f, 1.2f, 0.28f), TrunkMat);
                Part(tree, PrimitiveType.Sphere, "Crown1", new Vector3(0f, 3.0f, 0f), Vector3.zero,
                    new Vector3(2.4f, 1.9f, 2.4f), TreeMat);
                Part(tree, PrimitiveType.Sphere, "Crown2", new Vector3(0f, 4.1f, 0f), Vector3.zero,
                    new Vector3(1.65f, 1.35f, 1.65f), TreeMat2);
                made++;
            }
        }

        private void CreateMountains()
        {
            var rng = new System.Random(3003);
            float ringRadius = Track.Bounds.extents.magnitude + 850f;
            for (int i = 0; i < 16; i++)
            {
                float a = (float)i / 16f * Mathf.PI * 2f + 0.2f;
                float radius = ringRadius + (float)rng.NextDouble() * 620f;
                float height = 210f + (float)rng.NextDouble() * 190f;
                float width = 290f + (float)rng.NextDouble() * 200f;
                var mesh = MeshFactory.Cone(width, height, 7);
                var go = MeshFactory.MeshObject("Mountain", mesh, MountainMat, 11, false);
                go.transform.SetParent(PropsRoot, false);
                go.transform.position = new Vector3(Mathf.Cos(a) * radius, -25f, Mathf.Sin(a) * radius);
                go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            }
        }

        private void CreateBoards()
        {
            string[] labels = { "APEX", "TURBO", "GRID", "PIT", "DRS", "SPEED", "FUEL", "RACING" };
            int boardCount = Mathf.Clamp(Mathf.RoundToInt(Track.Length / 180f), labels.Length, 24);
            for (int i = 0; i < boardCount; i++)
            {
                float d = 30f + i * Track.Length / boardCount;
                int side = i % 2 == 0 ? 1 : -1;
                Vector3 right = Track.RightAt(d);
                Vector3 pos = Track.PointAt(d) + right * (side * (FormulaRacer.Track.BarrierOffset + 2.2f));
                pos.y += 1.5f;
                var root = new GameObject("Board").transform;
                root.SetParent(PropsRoot, false);
                root.position = pos;
                root.rotation = Quaternion.LookRotation(right * side, Vector3.up);

                var mat = Mat(BoardColors[i % BoardColors.Length], 0.15f, 0.35f);
                Part(root, PrimitiveType.Cube, "Panel", Vector3.zero, Vector3.zero, new Vector3(5.4f, 1.7f, 0.18f), mat);
                Part(root, PrimitiveType.Cube, "Frame", new Vector3(0f, 0f, 0.06f), Vector3.zero, new Vector3(5.6f, 1.9f, 0.12f), DarkMat);
                CreateText(root, labels[i % labels.Length], new Vector3(0f, 0f, -0.12f), Quaternion.identity, 0.075f, Color.white, TextAnchor.MiddleCenter);
            }
        }

        private void CreateLighting()
        {
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(Root, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.63f, 0.74f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.55f, 0.60f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.27f, 0.23f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.70f, 0.80f, 0.90f);
            RenderSettings.fogDensity = Mathf.Clamp(600f / Mathf.Max(600f, Track.Length) * 0.00095f, 0.0003f, 0.00095f);

            Texture hdri = AssetLibrary.Sky;
            Shader equirect = Shader.Find("FormulaRacer/EquirectSky");
            if (hdri != null && equirect != null)
            {
                var sky = new Material(equirect);
                sky.name = "Imported HDRI Sky";
                sky.SetTexture("_MainTex", hdri);
                sky.SetFloat("_Exposure", 1.0f);
                sky.SetFloat("_Rotation", 0f);
                RenderSettings.skybox = sky;
            }
            else
            {
                var skyBase = Resources.Load<Material>("ProceduralSky");
                if (skyBase != null)
                {
                    RenderSettings.skybox = new Material(skyBase);
                }
                else
                {
                    Shader sh = Shader.Find("Skybox/Procedural");
                    if (sh != null)
                    {
                        var sky = new Material(sh);
                        sky.SetFloat("_SunDisk", 2f);
                        sky.SetFloat("_SunSize", 0.04f);
                        sky.SetFloat("_AtmosphereThickness", 1.0f);
                        sky.SetColor("_SkyTint", new Color(0.48f, 0.64f, 0.86f));
                        sky.SetColor("_GroundColor", new Color(0.40f, 0.42f, 0.38f));
                        sky.SetFloat("_Exposure", 1.3f);
                        RenderSettings.skybox = sky;
                    }
                }
            }
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>Low-count trackside floodlights for night-race atmosphere without flooding mobile with lights.</summary>
        private void CreateTracksideLighting()
        {
            Material poleMat = Mat(new Color(0.16f, 0.18f, 0.21f), 0.72f, 0.58f);
            Material lampMat = Mat(new Color(0.95f, 0.86f, 0.62f), 0.05f, 0.25f);
            lampMat.EnableKeyword("_EMISSION");
            lampMat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.38f) * 2.2f);
            var root = new GameObject("TracksideLighting").transform;
            root.SetParent(PropsRoot, false);
            int fixtures = Mathf.Clamp(Mathf.RoundToInt(Track.Length / 850f), 6, 12);
            for (int i = 0; i < fixtures; i++)
            {
                float d = Track.Length * (i + 0.35f) / fixtures;
                int side = i % 2 == 0 ? -1 : 1;
                Vector3 p = Track.PointAt(d);
                Vector3 right = Track.RightAt(d);
                Vector3 position = p + right * (side * (FormulaRacer.Track.BarrierOffset + 16f));
                position.y = p.y;
                var fixture = new GameObject("Floodlight_" + (i + 1)).transform;
                fixture.SetParent(root, false);
                fixture.SetPositionAndRotation(position, Quaternion.LookRotation(Track.TangentAt(d), Vector3.up));
                Part(fixture, PrimitiveType.Cylinder, "Mast", new Vector3(0f, 7f, 0f),
                    Vector3.zero, new Vector3(0.22f, 7f, 0.22f), poleMat);
                Part(fixture, PrimitiveType.Cube, "LampHousing", new Vector3(0f, 14.1f, 0f),
                    Vector3.zero, new Vector3(2.0f, 0.32f, 0.85f), poleMat);
                Part(fixture, PrimitiveType.Cube, "LuminousPanel", new Vector3(0f, 13.9f, -0.08f),
                    Vector3.zero, new Vector3(1.55f, 0.08f, 0.55f), lampMat);
                var lightObject = new GameObject("FloodlightBeam");
                lightObject.transform.SetParent(fixture, false);
                lightObject.transform.localPosition = new Vector3(0f, 13.7f, 0f);
                lightObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.86f, 0.68f);
                light.intensity = 2.0f;
                light.range = 52f;
                light.spotAngle = 92f;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.Auto;
            }
        }

        /// <summary>Realtime probes refreshed once give the car paint real sky/track reflections.</summary>
        private void CreateReflectionProbes()
        {
            Bounds b = Track.Bounds;
            Vector3[] centres =
            {
                new Vector3(b.center.x - b.size.x * 0.26f, 14f, b.center.z - b.size.z * 0.26f),
                new Vector3(b.center.x + b.size.x * 0.26f, 14f, b.center.z + b.size.z * 0.26f),
                new Vector3(b.center.x, 14f, b.center.z)
            };
            foreach (Vector3 centre in centres)
            {
                var go = new GameObject("ReflectionProbe");
                go.transform.SetParent(Root, false);
                go.transform.position = centre;
                var probe = go.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Realtime;
                probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.size = new Vector3(b.size.x + 150f, 90f, b.size.z + 150f);
                probe.resolution = 64;
                probe.intensity = 0.8f;
                probe.boxProjection = true;
                probe.blendDistance = 25f;
                probe.cullingMask = ~(1 << Car.CarLayer);
                probe.RenderProbe();
            }
        }

        private void CreateCrowdAudio()
        {
            var go = new GameObject("CrowdAudio");
            go.transform.SetParent(Root, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = AudioBank.Crowd;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0.10f;
            src.Play();
        }

        private GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos,
                                Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = 11;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Object.Destroy(col);
            }
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        private void CreateText(Transform parent, string text, Vector3 localPos, Quaternion localRot,
                                float characterSize, Color color, TextAnchor anchor)
        {
            var go = new GameObject("Text");
            go.layer = 11;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = Font;
            tm.fontSize = 64;
            tm.characterSize = characterSize;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (Font != null) mr.sharedMaterial = Font.material;
        }
    }
}
