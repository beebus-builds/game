using System.Collections.Generic;
using UnityEngine;

namespace TacticalShooter
{
    /// <summary>
    /// Runtime-built arena FPS prototype. No imported assets or scene wiring required.
    /// Controls: WASD move, mouse aim, left click fire, R reload, Shift sprint, Esc pause.
    /// </summary>
    public sealed class ShooterGame : MonoBehaviour
    {
        static ShooterGame instance;
        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<GameObject> mapObjects = new List<GameObject>();
        readonly List<Grenade> grenades = new List<Grenade>();
        readonly List<GameObject> pickups = new List<GameObject>();
        Camera cam;
        Transform actor;
        CharacterController controller;
        Transform weapon;
        Transform weaponRoot;
        Transform magazine;
        Vector3 magazineStartPosition;
        Vector3 magazineDropDirection;
        bool magazineDropValid;
        Light muzzleLight;
        GameObject muzzleFlashVisual;
        Material tracerMat;
        AudioClip rifleShotClip, enemyShotClip;
        int[] weaponAmmo = { 30, 12, 8 };
        int[] weaponReserve = { 180, 72, 48 };
        int currentWeapon, grenadesRemaining = 3;
        int kills, wave = 1;
        int ammo { get { return weaponAmmo[currentWeapon]; } set { weaponAmmo[currentWeapon] = value; } }
        int reserve { get { return weaponReserve[currentWeapon]; } set { weaponReserve[currentWeapon] = value; } }
        int MagazineSize { get { return currentWeapon == 0 ? 30 : currentWeapon == 1 ? 12 : 8; } }
        float CurrentFireInterval { get { return currentWeapon == 0 ? .105f : currentWeapon == 1 ? .24f : .72f; } }
        float CurrentReloadDuration { get { return currentWeapon == 0 ? 1.55f : currentWeapon == 1 ? 1.25f : 1.9f; } }
        float CurrentDamage { get { return currentWeapon == 0 ? 34f : currentWeapon == 1 ? 58f : 105f; } }
        float health = 100, fireAt, reloadAt, reloadStartedAt, damageFlash, waveDelay, flashUntil, hitMarkerUntil, grenadeCooldown;
        bool reloading, paused, gameOver, lastHitHeadshot;
        int headshots;
        Vector2 look;
        Vector2 touchMove;
        Vector2 touchLook;
        bool touchFire, touchSprint;
        int moveFinger = -1, lookFinger = -1;
        GUIStyle title, hud, small, button;
        Material enemyMat, heavyMat, floorMat, wallMat, accentMat, pickupMat, grenadeMat, detailMat, darkMat, hazardMat, emissiveMat, flashMat;
        AudioSource audioSource;

        public sealed class Enemy
        {
            public Transform root;
            public float health = 100, maxHealth = 100, attackAt, speed, attackDamage = 7f, strafeSign = 1, nextStrafeAt;
            public bool isHeavy, dead;
            public int combatRole;
            public float animationOffset;
            public Transform leftArm, rightArm, leftLeg, rightLeg;
        }

        sealed class Grenade
        {
            public GameObject root;
            public Vector3 velocity;
            public float detonateAt;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (instance != null) return;
            var go = new GameObject("TACTICAL STRIKE - Game");
            instance = go.AddComponent<ShooterGame>();
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            Application.targetFrameRate = 90;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            BuildMaterials();
            BuildArena();
            BuildPlayer();
            audioSource = gameObject.AddComponent<AudioSource>();
            SpawnWave();
        }

        void BuildMaterials()
        {
            enemyMat = MakeMat(new Color(.42f,.105f,.075f), .18f);
            heavyMat = MakeMat(new Color(.12f,.15f,.18f), .78f);
            pickupMat = MakeMat(new Color(.12f,.72f,.38f), .3f);
            grenadeMat = MakeMat(new Color(.105f,.14f,.09f), .72f);
            floorMat = MakeTexturedMat(new Color(.68f,.70f,.68f), .08f,
                "Asphalt_Diffuse", "Asphalt_nor_gl", 10f, 10f);
            wallMat = MakeTexturedMat(new Color(.92f,.97f,1f), .04f,
                "Concrete_Diffuse", "Concrete_nor_gl", 22f, 22f);
            accentMat = MakeMat(new Color(.92f,.39f,.075f), .42f);
            detailMat = MakeMat(new Color(.38f,.40f,.38f), .55f);
            darkMat = MakeMat(new Color(.055f,.07f,.075f), .68f);
            hazardMat = MakeMat(new Color(.95f,.57f,.08f), .28f);
            emissiveMat = MakeMat(new Color(.18f,.52f,.72f), .35f);
            emissiveMat.EnableKeyword("_EMISSION");
            emissiveMat.SetColor("_EmissionColor", new Color(.08f,.35f,.65f)*1.6f);
            flashMat = MakeMat(new Color(1f,.48f,.08f), .05f);
            flashMat.EnableKeyword("_EMISSION");
            flashMat.SetColor("_EmissionColor", new Color(1f,.22f,.025f)*3.5f);
            Shader tracerShader = Shader.Find("Sprites/Default");
            if (tracerShader == null) tracerShader = Shader.Find("Unlit/Color");
            if (tracerShader == null) tracerShader = Shader.Find("Standard");
            tracerMat = new Material(tracerShader);
            rifleShotClip = CreateShotClip(105f, .095f, .65f);
            enemyShotClip = CreateShotClip(72f, .12f, .5f);
        }

        Material MakeMat(Color c, float metallic)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            var m = new Material(shader);
            m.color = c;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", .34f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .34f);
            return m;
        }

        Material MakeTexturedMat(Color tint, float metallic, string albedoName, string normalName, float tileX, float tileY)
        {
            Material m = MakeMat(tint, metallic);
            Texture2D albedo = Resources.Load<Texture2D>("Textures/" + albedoName);
            Texture2D normal = Resources.Load<Texture2D>("Textures/" + normalName);
            if (albedo != null)
            {
                m.SetTexture("_MainTex", albedo);
                m.SetTextureScale("_MainTex", new Vector2(tileX, tileY));
            }
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", .32f);
                m.EnableKeyword("_NORMALMAP");
            }
            return m;
        }

        AudioClip CreateShotClip(float frequency, float duration, float volume)
        {
            const int rate = 22050;
            int count = Mathf.CeilToInt(rate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Exp(-t * 34f);
                float tone = Mathf.Sin(2f * Mathf.PI * frequency * t) * .32f;
                float noise = Random.Range(-1f, 1f) * .68f;
                samples[i] = (tone + noise) * envelope * volume;
            }
            AudioClip clip = AudioClip.Create("Procedural weapon report", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void SpawnBrassCasing() {
            // Spawn casing ejected rear-right from muzzle
            Vector3 casingOrigin = cam.transform.position + cam.transform.forward * .35f + cam.transform.right * .15f + cam.transform.up * .05f;
            Vector3 casingDirection = cam.transform.forward * -0.7f + cam.transform.right * 0.6f + cam.transform.up * 0.2f;
            // Use a simpler tracer/visual for casing for now
            SpawnTracer(casingOrigin, casingOrigin + casingDirection * 1.5f, new Color(.95f,.88f,.58f), .01f, .12f);
        }
        void SpawnTracer(Vector3 from, Vector3 to, Color color, float width, float duration)
        {
            var go = new GameObject("Bullet tracer");
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = width;
            line.endWidth = width * .12f;
            line.sharedMaterial = tracerMat;
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, .12f);
            line.numCapVertices = 2;
            Destroy(go, duration);
        }

        GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=name; g.transform.position=pos; g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=mat; mapObjects.Add(g); return g;
        }

        GameObject VisualCube(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.transform.position = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            var col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
            mapObjects.Add(g);
            return g;
        }

        void BuildArena()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.34f,.39f,.44f);
            RenderSettings.ambientEquatorColor = new Color(.20f,.23f,.24f);
            RenderSettings.ambientGroundColor = new Color(.075f,.085f,.08f);
            RenderSettings.ambientIntensity = 1.05f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.30f,.34f,.35f);
            RenderSettings.fogDensity = .0038f;
            RenderSettings.reflectionIntensity = .72f;
            var sun = new GameObject("Overcast directional sunlight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.05f;
            sun.color = new Color(1f,.91f,.78f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .78f;
            sun.transform.rotation = Quaternion.Euler(38,-28,0);

            Cube("Arena foundation",new Vector3(0,-.6f,0),new Vector3(64,1,64),floorMat);
            // Concrete panel seams and painted tactical lane markings.
            for (int i=-3;i<=3;i++)
            {
                VisualCube("Concrete expansion seam X "+i,new Vector3(i*8,-.087f,0),new Vector3(.045f,.012f,62),darkMat);
                VisualCube("Concrete expansion seam Z "+i,new Vector3(0,-.086f,i*8),new Vector3(62,.012f,.045f),darkMat);
                VisualCube("Tactical lane stripe "+i,new Vector3(i*8,-.072f,0),new Vector3(.075f,.018f,47),hazardMat);
            }
            // Perimeter walls receive layered footing, coping and structural ribs.
            Cube("North perimeter",new Vector3(0,3,31),new Vector3(64,7,1),wallMat);
            Cube("South perimeter",new Vector3(0,3,-31),new Vector3(64,7,1),wallMat);
            Cube("East perimeter",new Vector3(31,3,0),new Vector3(1,7,64),wallMat);
            Cube("West perimeter",new Vector3(-31,3,0),new Vector3(1,7,64),wallMat);
            VisualCube("North wall footing",new Vector3(0,-.45f,30.35f),new Vector3(64,.45f,1.35f),darkMat);
            VisualCube("South wall footing",new Vector3(0,-.45f,-30.35f),new Vector3(64,.45f,1.35f),darkMat);
            VisualCube("East wall footing",new Vector3(30.35f,-.45f,0),new Vector3(1.35f,.45f,64),darkMat);
            VisualCube("West wall footing",new Vector3(-30.35f,-.45f,0),new Vector3(1.35f,.45f,64),darkMat);
            for (int i=-5;i<=5;i++)
            {
                float p=i*5.7f;
                VisualCube("North concrete buttress "+i,new Vector3(p,3,30.35f),new Vector3(.42f,7.2f,.32f),detailMat);
                VisualCube("South concrete buttress "+i,new Vector3(p,3,-30.35f),new Vector3(.42f,7.2f,.32f),detailMat);
                VisualCube("North warning panel "+i,new Vector3(p,5.65f,30.28f),new Vector3(1.25f,.16f,.08f),hazardMat);
            }
            for(int i=-2;i<=2;i++)
            {
                float x=i*10;
                Cube("Central barricade "+i,new Vector3(x,1.05f,0),new Vector3(3.5f,2.1f,7),wallMat);
                VisualCube("Barricade top armor "+i,new Vector3(x,2.12f,0),new Vector3(3.7f,.16f,7.15f),detailMat);
                VisualCube("Barricade front hazard "+i,new Vector3(x,1.05f,-3.56f),new Vector3(2.8f,.22f,.08f),hazardMat);
                Cube("North cover "+i,new Vector3(x+4,1.0f,17),new Vector3(5,2,2.2f),wallMat);
                Cube("South cover "+i,new Vector3(x-4,1.0f,-17),new Vector3(5,2,2.2f),wallMat);
            }
            // Reinforced guard towers with platforms, braces, vents and blue status lights.
            for(int i=0;i<4;i++)
            {
                float x=(i%2==0?-1:1)*23, z=(i<2?-1:1)*22;
                Cube("Guard tower "+i,new Vector3(x,4,z),new Vector3(4,8,4),wallMat);
                VisualCube("Tower armored platform "+i,new Vector3(x,7.8f,z),new Vector3(5.2f,.35f,5.2f),darkMat);
                VisualCube("Tower beacon housing "+i,new Vector3(x,8.35f,z),new Vector3(4.3f,.22f,4.3f),accentMat);
                VisualCube("Tower blue status light "+i,new Vector3(x,8.52f,z),new Vector3(1.5f,.08f,.12f),emissiveMat);
                for(int side=-1;side<=1;side+=2)
                    VisualCube("Tower vertical armor "+i+" "+side,new Vector3(x+side*2.08f,4,z),new Vector3(.16f,7.2f,4.15f),detailMat);
            }
            // Scattered industrial cover: crates, cable drums, barrels and sandbag stacks.
            GameObject cratePrefab = Resources.Load<GameObject>("Models/TacticalCrate");
            for(int i=0;i<8;i++)
            {
                float x=(i%4)*13f-19.5f;
                float z=(i<4?10f:-10f);
                if (cratePrefab != null)
                {
                    GameObject crateGo = Instantiate(cratePrefab);
                    crateGo.name = "Military supply crate " + i;
                    crateGo.transform.position = new Vector3(x, 0f, z);
                    crateGo.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                    crateGo.transform.localScale = new Vector3(2.8f, 2.8f, 2.8f);
                    // Add box collider for cover (sized in local space, pre-rotation)
                    var col = crateGo.AddComponent<BoxCollider>();
                    col.size = new Vector3(0.62f, 0.62f, 0.56f);
                    col.center = new Vector3(0, 0f, 0.28f);
                    mapObjects.Add(crateGo);
                }
                else
                {
                    var crate=Cube("Military supply crate "+i,new Vector3(x,.72f,z),new Vector3(2.0f,1.45f,1.7f),detailMat);
                    VisualCube("Crate lid "+i,new Vector3(x,1.48f,z),new Vector3(2.08f,.12f,1.78f),darkMat);
                    for(int k=-1;k<=1;k++)
                        VisualCube("Crate reinforcement "+i+" "+k,new Vector3(x+k*.68f,.72f,z-.87f),new Vector3(.12f,1.35f,.08f),hazardMat);
                }
            }
            for(int i=0;i<6;i++)
            {
                float x=(i%3)*17f-17f, z=(i<3?23f:-23f);
                var barrel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name="Industrial fuel drum "+i;
                barrel.transform.position=new Vector3(x,.58f,z);
                barrel.transform.localScale=new Vector3(.72f,.58f,.72f);
                barrel.GetComponent<Renderer>().sharedMaterial=darkMat;
                mapObjects.Add(barrel);
                VisualCube("Drum hazard band "+i,new Vector3(x, .58f, z),new Vector3(.74f,.12f,.74f),hazardMat);
            }
            for(int i=0;i<5;i++)
            {
                float x=-24f+i*12f;
                for(int row=0;row<2;row++)
                    VisualCube("Sandbag defensive stack "+i+" "+row,new Vector3(x, .34f+row*.38f, row==0?5.5f:5.25f),new Vector3(3.2f,.52f,1.1f),detailMat);
            }
            // Tall mast lights and warm point lights add depth to the combat lanes.
            for(int i=0;i<4;i++)
            {
                float x=(i%2==0?-27f:27f), z=(i<2?-8f:8f);
                VisualCube("Floodlight mast "+i,new Vector3(x,5.5f,z),new Vector3(.22f,11f,.22f),darkMat);
                VisualCube("Floodlight head "+i,new Vector3(x,10.9f,z),new Vector3(1.15f,.3f,.7f),detailMat);
                var lamp=new GameObject("Floodlight illumination "+i).AddComponent<Light>();
                lamp.type=LightType.Spot; lamp.color=new Color(.72f,.83f,1f);
                lamp.intensity=4.5f; lamp.range=24f; lamp.spotAngle=72f;
                lamp.shadows=LightShadows.None; lamp.transform.position=new Vector3(x,10.6f,z);
                lamp.transform.rotation=Quaternion.Euler(78,x>0?180:0,0);
            }
            // Keep the sky readable and avoid the old giant sphere artefact.
            Shader skyShader=Shader.Find("Skybox/Procedural");
            if(skyShader!=null)
            {
                var sky=new Material(skyShader);
                if(sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint",new Color(.58f,.64f,.68f));
                if(sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness",1.15f);
                RenderSettings.skybox=sky;
            }
            DynamicGI.UpdateEnvironment();
        }

        void BuildPlayer()
        {
            var p=new GameObject("Operator"); p.transform.position=new Vector3(0,1.2f,-25);
            actor=p.transform; controller=p.AddComponent<CharacterController>(); controller.height=1.8f; controller.radius=.38f;
            controller.stepOffset=.3f; controller.slopeLimit=48;
            cam=new GameObject("First person camera").AddComponent<Camera>();
            cam.transform.SetParent(p.transform); cam.transform.localPosition=new Vector3(0,.62f,0);
             cam.fieldOfView=defaultFOV; cam.nearClipPlane=.04f; cam.farClipPlane=180;
            cam.gameObject.AddComponent<AudioListener>();
            BuildWeaponModel();
            var flash = new GameObject("Muzzle flash light");
            flash.transform.SetParent(cam.transform, false);
            flash.transform.localPosition = new Vector3(.28f, -.2f, 1.08f);
            muzzleLight = flash.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.color = new Color(1f, .62f, .2f);
            muzzleLight.range = 5f;
            muzzleLight.intensity = 3.5f;
            muzzleLight.enabled = false;
            var flashOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flashOrb.name = "Visible muzzle flash";
            flashOrb.transform.SetParent(cam.transform, false);
            flashOrb.transform.localPosition = new Vector3(.28f,-.2f,1.08f);
            flashOrb.transform.localScale = new Vector3(.12f,.12f,.28f);
            flashOrb.GetComponent<Renderer>().sharedMaterial = flashMat;
            var flashCollider = flashOrb.GetComponent<Collider>();
            if (flashCollider != null) Destroy(flashCollider);
            muzzleFlashVisual = flashOrb;
            muzzleFlashVisual.SetActive(false);
        }

        GameObject WeaponPart(string name, PrimitiveType shape, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            return part;
        }

        void BuildWeaponModel()
        {
            if (weaponRoot != null) Destroy(weaponRoot.gameObject);
            weaponRoot = new GameObject("Equipped weapon").transform;
            weaponRoot.SetParent(cam.transform, false);
            weaponRoot.localPosition = new Vector3(.28f, -.25f, .55f);
            weaponRoot.localRotation = Quaternion.Euler(0, 0, -2);
            weapon = weaponRoot;

            // Generated FBX models (see tools/blender/generate_models.py); procedural fallback below
            string[] fbxPaths = { "Models/AssaultRifle", "Models/TacticalPistol", "Models/CombatShotgun" };
            string[] fbxRoots = { "Rifle_Root", "Pistol_Root", "Shotgun_Root" };
            if (TryBuildFBXWeapon(fbxPaths[currentWeapon], fbxRoots[currentWeapon])) return;
            float bodyWidth = currentWeapon == 1 ? .12f : currentWeapon == 2 ? .2f : .16f;
            float bodyLength = currentWeapon == 1 ? .34f : currentWeapon == 2 ? .48f : .62f;
            WeaponPart("Weapon receiver", PrimitiveType.Cube, weaponRoot, new Vector3(0,0,0), new Vector3(bodyWidth,.16f,bodyLength), wallMat);
            WeaponPart("Weapon grip", PrimitiveType.Cube, weaponRoot, new Vector3(0,-.14f,-.13f), new Vector3(.09f,.2f,.12f), heavyMat);
            WeaponPart("Weapon stock", PrimitiveType.Cube, weaponRoot, new Vector3(0,-.015f,-.34f), new Vector3(.13f,.13f,.22f), accentMat);
            if (currentWeapon == 1)
            {
                WeaponPart("Pistol slide", PrimitiveType.Cube, weaponRoot, new Vector3(0,.085f,.06f), new Vector3(.105f,.045f,.29f), heavyMat);
                WeaponPart("Pistol barrel", PrimitiveType.Cylinder, weaponRoot, new Vector3(0,.015f,.235f), new Vector3(.025f,.105f,.025f), accentMat).transform.localRotation = Quaternion.Euler(90,0,0);
            }
            else if (currentWeapon == 2)
            {
                for (int i=-1;i<=1;i+=2)
                    WeaponPart("Shotgun barrel", PrimitiveType.Cylinder, weaponRoot, new Vector3(i*.055f,.015f,.39f), new Vector3(.035f,.24f,.035f), accentMat).transform.localRotation = Quaternion.Euler(90,0,0);
                WeaponPart("Shotgun pump", PrimitiveType.Cube, weaponRoot, new Vector3(0,-.085f,.19f), new Vector3(.18f,.08f,.2f), pickupMat);
            }
            else
            {
                WeaponPart("Rifle barrel", PrimitiveType.Cylinder, weaponRoot, new Vector3(0,.015f,.42f), new Vector3(.035f,.25f,.035f), accentMat).transform.localRotation = Quaternion.Euler(90,0,0);
                WeaponPart("Rifle sight", PrimitiveType.Cube, weaponRoot, new Vector3(0,.115f,.08f), new Vector3(.055f,.06f,.12f), pickupMat);
            }
            magazine = WeaponPart("Detachable magazine", PrimitiveType.Cube, weaponRoot, new Vector3(0,-.105f,-.08f), currentWeapon==2 ? new Vector3(.12f,.2f,.12f) : new Vector3(.09f,.19f,.11f), heavyMat).transform;
            magazineStartPosition = magazine.localPosition;
            magazineDropDirection = Vector3.down;
            magazineDropValid = true;
        }

        bool TryBuildFBXWeapon(string resourcePath, string rootName)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return false;
            GameObject modelGo = Instantiate(prefab, weaponRoot);
            modelGo.name = resourcePath.Substring(resourcePath.LastIndexOf('/') + 1) + "_Model";
            // Blender Z-up -> Unity Y-up (-90 X), then face +Z forward (180 Y); same convention as the rifle
            modelGo.transform.localPosition = new Vector3(0f, -.04f, 0f);
            modelGo.transform.localRotation = Quaternion.Euler(-90f, 180f, 0f);
            modelGo.transform.localScale = Vector3.one;
            // Grab magazine child for reload animation
            Transform magChild = modelGo.transform.Find(rootName + "/Magazine");
            if (magChild == null) magChild = modelGo.transform.Find("Magazine");
            magazine = magChild != null ? magChild : modelGo.transform;
            CaptureMagazineMotion();
            return true;
        }

        void CaptureMagazineMotion()
        {
            // Remember where the magazine starts and which parent-space direction points "down the
            // grip", so the reload animation works for every FBX weapon regardless of its node axes.
            magazineStartPosition = magazine.localPosition;
            magazineDropDirection = Vector3.down;
            magazineDropValid = false;
            if (magazine.parent == null || weaponRoot == null) return;
            Vector3 weaponUpWorld = weaponRoot.TransformDirection(Vector3.up).normalized;
            Vector3 bestWorld = Vector3.up;
            float bestDot = -2f;
            Vector3[] axes = { magazine.TransformDirection(Vector3.right), magazine.TransformDirection(Vector3.up), magazine.TransformDirection(Vector3.forward) };
            for (int i = 0; i < axes.Length; i++)
            {
                Vector3 axis = axes[i].normalized;
                float d = Vector3.Dot(axis, weaponUpWorld);
                if (d > bestDot) { bestDot = d; bestWorld = axis; }
                if (-d > bestDot) { bestDot = -d; bestWorld = -axis; }
            }
            Vector3 dropParent = magazine.parent.InverseTransformDirection(-bestWorld);
            if (dropParent.sqrMagnitude > .001f)
            {
                magazineDropDirection = dropParent.normalized;
                magazineDropValid = true;
            }
        }

        void SwitchWeapon(int index)
        {
            if (index < 0 || index > 2 || index == currentWeapon || reloading) return;
            currentWeapon = index;
            BuildWeaponModel();
            fireAt = Time.time + .2f;
        }

        void AnimateReload()
        {
            if (!reloading || weaponRoot == null || magazine == null) return;
            float t = Mathf.Clamp01((Time.time - reloadStartedAt) / CurrentReloadDuration);
            float drop;
            if (t < .38f) drop = Mathf.Sin(Mathf.Clamp01(t / .38f) * Mathf.PI * .5f);
            else if (t < .78f) drop = 1f;
            else drop = 1f - ((t - .78f) / .22f);
            Vector3 dir = magazineDropValid ? magazineDropDirection : Vector3.down;
            magazine.localPosition = magazineStartPosition + dir * (drop * .28f);
            magazine.gameObject.SetActive(t < .38f || t > .78f);
            weaponRoot.localRotation = Quaternion.Slerp(Quaternion.Euler(0,0,-2), Quaternion.Euler(18,-8,-18), Mathf.Sin(t*Mathf.PI));
        }

        void HandleADS() {
            if (Input.GetMouseButton(1) || touchFire) { // Right mouse button or touch fire used for ADS
                isADS = true;
                cam.fieldOfView = adsFOV;
            } else {
                isADS = false;
                cam.fieldOfView = defaultFOV;
            }
        }
        void Update()
        {
            ReadTouchControls();
            if(gameOver){ if(Input.GetKeyDown(KeyCode.Return)) Restart(); return; }
            if(Input.GetKeyDown(KeyCode.Escape)){ paused=!paused; Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked; Cursor.visible=paused; }
            if(paused) return;
            if(Cursor.lockState!=CursorLockMode.Locked && Input.GetMouseButtonDown(0)){ Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
            Aim(); Move();
            if(Input.GetMouseButton(0) || touchFire) Fire();
            if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchWeapon(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchWeapon(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SwitchWeapon(2);
            if (Input.GetKeyDown(KeyCode.G)) ThrowGrenade();
            if(Input.GetKeyDown(KeyCode.R)) BeginReload();
            if(reloading && Time.time>=reloadAt) FinishReload();
            UpdateEnemies();
            UpdatePickups();
            UpdateGrenades();
            AnimateReload();
            if (muzzleLight != null && muzzleLight.enabled && Time.time >= flashUntil)
            {
                muzzleLight.enabled = false;
                if (muzzleFlashVisual != null) muzzleFlashVisual.SetActive(false);
            }
            if(damageFlash>0) damageFlash-=Time.deltaTime;
            if(enemies.Count==0 && waveDelay<=0) waveDelay=2.5f;
            if(waveDelay>0 && (waveDelay-=Time.deltaTime)<=0){ wave++; SpawnWave(); }
        }

        void Aim()
        {
            look.x += Input.GetAxisRaw("Mouse X")*2.25f + touchLook.x;
            look.y = Mathf.Clamp(look.y-Input.GetAxisRaw("Mouse Y")*2.1f-touchLook.y,-82,82);
            actor.rotation=Quaternion.Euler(0,look.x,0);
            cam.transform.localRotation=Quaternion.Euler(look.y,0,0);
        }

        void Move()
        {
            bool sprinting = Input.GetKey(KeyCode.LeftShift) || touchSprint;
            float speed=sprinting?9.2f:6.1f;
            Vector3 dir=actor.right*Mathf.Clamp(Input.GetAxisRaw("Horizontal")+touchMove.x,-1,1)+actor.forward*Mathf.Clamp(Input.GetAxisRaw("Vertical")+touchMove.y,-1,1);
            if(dir.sqrMagnitude>1) dir.Normalize();
            controller.Move((dir*speed+Vector3.down*2.5f)*Time.deltaTime);
            if(weapon!=null && !reloading)
            {
                Vector3 bob = dir.sqrMagnitude > .1f
                    ? new Vector3(Mathf.Sin(Time.time * (sprinting ? 17f : 12f)) * .012f, Mathf.Abs(Mathf.Cos(Time.time * (sprinting ? 17f : 12f))) * .018f, 0)
                    : Vector3.zero;
                weapon.localPosition=Vector3.Lerp(weapon.localPosition,new Vector3(.28f,-.25f,.55f)+bob,Time.deltaTime*12);
            }
        }

        void ReadTouchControls()
        {
            touchLook = Vector2.zero;
            touchFire = false;
            touchSprint = false;
            if (Application.isEditor || !Application.isMobilePlatform) return;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 p = t.position;
                float nx = p.x / Screen.width, ny = p.y / Screen.height;
                if (nx > .78f && ny < .30f) { touchFire = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled; continue; }
                if (nx > .56f && nx < .78f && ny < .18f) { touchSprint = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled; continue; }
                if (t.phase == TouchPhase.Began)
                {
                    if (nx > .56f && nx < .78f && ny >= .18f && ny < .36f) BeginReload();
                    else if (nx > .78f && ny >= .22f && ny < .34f) ThrowGrenade();
                    else if (nx > .56f && nx < .78f && ny >= .24f && ny < .36f) SwitchWeapon((currentWeapon+1)%3);
                    else if (nx > .90f && ny > .88f) paused = true;
                }
                if (p.x < Screen.width * .48f)
                {
                    if (t.phase == TouchPhase.Began && moveFinger < 0) moveFinger = t.fingerId;
                    if (t.fingerId == moveFinger)
                    {
                        float radius = Mathf.Min(Screen.width, Screen.height) * .18f;
                        Vector2 center = new Vector2(Screen.width * .18f, Screen.height * .22f);
                        touchMove = Vector2.ClampMagnitude((p - center) / radius, 1f);
                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { moveFinger = -1; touchMove = Vector2.zero; }
                    }
                }
                else
                {
                    if (t.phase == TouchPhase.Began && lookFinger < 0 && p.y > Screen.height * .2f) lookFinger = t.fingerId;
                    if (t.fingerId == lookFinger)
                    {
                        if (t.phase == TouchPhase.Moved) touchLook = t.deltaPosition * .12f;
                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookFinger = -1;
                    }
                }
            }
        }

        void Fire()
        {
            if(Time.time<fireAt || reloading) return;
            if(ammo<=0){ BeginReload(); return; }
            fireAt=Time.time+CurrentFireInterval; ammo--;
            weapon.localPosition+=new Vector3(0,0,-.075f);
            look.y = Mathf.Clamp(look.y + .65f, -82f, 82f);
            muzzleLight.enabled = true;
            if (muzzleFlashVisual != null) muzzleFlashVisual.SetActive(true);
            flashUntil = Time.time + .055f;
            if (audioSource != null && rifleShotClip != null) audioSource.PlayOneShot(rifleShotClip, .55f);
            lastHitHeadshot = false;
            int pellets = currentWeapon == 2 ? 7 : 1;
            bool confirmedHit = false;
            bool confirmedHeadshot = false;
            for (int pellet = 0; pellet < pellets; pellet++)
            {
                Vector3 spread = currentWeapon == 2
                    ? new Vector3(Random.Range(-.065f,.065f), Random.Range(-.065f,.065f), 0)
                    : Vector3.zero;
                Ray ray = cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
                Vector3 direction = (ray.direction + cam.transform.right*spread.x + cam.transform.up*spread.y).normalized;
                if (!Physics.Raycast(ray.origin,direction,out RaycastHit hit,110)) continue;
                var target=hit.collider.GetComponentInParent<EnemyMarker>();
                if(target!=null)
                {
                    bool headshot = hit.collider.name == "Helmet";
                    confirmedHit = true;
                    confirmedHeadshot |= headshot;
                    float pelletDamage = CurrentDamage / pellets;
                    DamageEnemy(target.Owner, headshot ? pelletDamage * 2f : pelletDamage);
                    if (pellet < 3)
                        SpawnTracer(cam.transform.position + cam.transform.forward * .35f, hit.point, headshot ? new Color(1f,.78f,.25f) : new Color(.95f,.88f,.58f), .025f, .045f);
                }
                else if (pellet == 0 || currentWeapon == 2 && pellet < 3)
                {
                    SpawnTracer(cam.transform.position + cam.transform.forward * .35f, hit.point, new Color(1f,.72f,.28f), .018f, .035f);
                    var impact=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    impact.transform.position=hit.point;
                    impact.transform.localScale=Vector3.one*.055f;
                    impact.GetComponent<Renderer>().sharedMaterial=accentMat;
                    Destroy(impact.GetComponent<Collider>());
                    Destroy(impact,1.1f);
                }
            }
            if (confirmedHit)
            {
                lastHitHeadshot = confirmedHeadshot;
                if (confirmedHeadshot) headshots++;
                hitMarkerUntil = Time.time + .16f;
            }
        }

        void BeginReload()
        {
            if(reloading || ammo==MagazineSize || reserve<=0) return;
            reloading=true; reloadStartedAt=Time.time; reloadAt=Time.time+CurrentReloadDuration;
        }
        void FinishReload()
        {
            int n=Mathf.Min(MagazineSize-ammo,reserve); ammo+=n; reserve-=n; reloading=false;
            if (magazine != null) { magazine.gameObject.SetActive(true); magazine.localPosition = magazineStartPosition; }
            if (weaponRoot != null) weaponRoot.localRotation = Quaternion.Euler(0,0,-2);
        }

        void SpawnWave()
        {
            int count=Mathf.Min(4+wave*2,18);
            List<Vector3> usedSpawnPositions = new List<Vector3>(count);
            for(int i=0;i<count;i++)
            {
                Vector3 pos = Vector3.zero;
                bool foundPosition = false;
                for (int attempt = 0; attempt < 100 && !foundPosition; attempt++)
                {
                    Vector3 candidate = new Vector3(Random.Range(-26f,26f),1.05f,Random.Range(-26f,26f));
                    if (actor != null && (candidate - actor.position).sqrMagnitude < 18f * 18f) continue;
                    bool overlapsSpawn = false;
                    for (int j = 0; j < usedSpawnPositions.Count; j++)
                        if ((candidate - usedSpawnPositions[j]).sqrMagnitude < 5f * 5f) { overlapsSpawn = true; break; }
                    if (overlapsSpawn) continue;
                    pos = candidate;
                    foundPosition = true;
                }
                if (!foundPosition)
                {
                    float a = (i / (float)count) * Mathf.PI * 2f;
                    pos = new Vector3(Mathf.Cos(a) * 25f,1.05f,Mathf.Sin(a) * 25f);
                }
                usedSpawnPositions.Add(pos);
                var root=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                root.name="Hostile "+(i+1); root.transform.position=pos;
                root.GetComponent<Renderer>().sharedMaterial=enemyMat;
                Destroy(root.GetComponent<CapsuleCollider>());
                BoxCollider bodyCollider = root.AddComponent<BoxCollider>();
                bodyCollider.center = new Vector3(0,.08f,0);
                bodyCollider.size = new Vector3(.72f,.9f,.42f);
                root.GetComponent<Renderer>().enabled=false;
                bool heavy = wave >= 2 && Random.value < Mathf.Min(.16f + wave * .018f, .38f);
                var e=new Enemy
                {
                    root=root.transform,
                    health=heavy ? 180f : 100f,
                    maxHealth=heavy ? 180f : 100f,
                    speed=heavy ? 1.45f : 2.1f+Mathf.Min(wave*.12f,1.5f),
                    attackDamage=heavy ? 11f : 7f,
                    isHeavy=heavy,
                    combatRole=i%3,
                    animationOffset=Random.Range(0f,6.28f),
                    attackAt=Time.time+Random.Range(.8f,2.2f),
                    strafeSign=Random.value>.5f?1f:-1f,
                    nextStrafeAt=Time.time+Random.Range(1.5f,3f)
                };
                if (heavy)
                {
                    root.transform.localScale = new Vector3(1.13f,1.08f,1.13f);
                    root.GetComponent<Renderer>().sharedMaterial = heavyMat;
                    // Heavy armor is added to the procedural torso below.
                }
                var marker=root.AddComponent<EnemyMarker>(); marker.Owner=e;
                BuildEnemyModel(e);

                enemies.Add(e);
            }
        }

        void BuildEnemyModel(Enemy e)
        {
            Transform root = e.root;
            Material armorMat = e.isHeavy ? heavyMat : enemyMat;

            // Try to load the generated FBX soldier model
            GameObject soldierPrefab = Resources.Load<GameObject>("Models/EnemySoldier");
            if (soldierPrefab != null)
            {
                GameObject soldierGo = Instantiate(soldierPrefab, root);
                soldierGo.name = "EnemySoldier_Model";
                soldierGo.transform.localPosition = new Vector3(0, -1.13f, 0);
                soldierGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                soldierGo.transform.localScale = e.isHeavy ? new Vector3(1.25f, 1.25f, 1.25f) : Vector3.one;
                // Wire up limb references for animation (best-effort)
                e.leftArm  = soldierGo.transform.Find("Enemy_Root/Arm_L")  ?? soldierGo.transform.Find("Arm_L");
                e.rightArm = soldierGo.transform.Find("Enemy_Root/Arm_R")  ?? soldierGo.transform.Find("Arm_R");
                e.leftLeg  = soldierGo.transform.Find("Enemy_Root/Leg_L")  ?? soldierGo.transform.Find("Leg_L");
                e.rightLeg = soldierGo.transform.Find("Enemy_Root/Leg_R")  ?? soldierGo.transform.Find("Leg_R");
                return;
            }

            // Fallback to procedural model if FBX not found
            WeaponPart("Combat torso", PrimitiveType.Cube, root, new Vector3(0,.08f,0), e.isHeavy ? new Vector3(.82f,.68f,.42f) : new Vector3(.62f,.62f,.34f), armorMat);
            WeaponPart("Chest plate", PrimitiveType.Cube, root, new Vector3(0,.12f,.19f), new Vector3(.48f,.34f,.055f), wallMat);
            WeaponPart("Field backpack", PrimitiveType.Cube, root, new Vector3(0,.12f,-.23f), new Vector3(.42f,.48f,.18f), heavyMat);
            WeaponPart("Utility belt", PrimitiveType.Cube, root, new Vector3(0,-.22f,0), new Vector3(.58f,.12f,.36f), accentMat);
            e.leftArm = WeaponPart("Left arm", PrimitiveType.Capsule, root, new Vector3(-.39f,-.02f,.02f), new Vector3(.19f,.48f,.19f), armorMat).transform;
            e.rightArm = WeaponPart("Right arm", PrimitiveType.Capsule, root, new Vector3(.39f,-.02f,.02f), new Vector3(.19f,.48f,.19f), armorMat).transform;
            WeaponPart("Soldier rifle receiver", PrimitiveType.Cube, root, new Vector3(.18f,-.12f,.31f), new Vector3(.12f,.11f,.48f), wallMat);
            WeaponPart("Soldier rifle barrel", PrimitiveType.Cylinder, root, new Vector3(.18f,-.12f,.59f), new Vector3(.022f,.18f,.022f), accentMat).transform.localRotation = Quaternion.Euler(90,0,0);
            e.leftLeg = WeaponPart("Left leg", PrimitiveType.Capsule, root, new Vector3(-.17f,-.57f,0), new Vector3(.23f,.58f,.23f), heavyMat).transform;
            e.rightLeg = WeaponPart("Right leg", PrimitiveType.Capsule, root, new Vector3(.17f,-.57f,0), new Vector3(.23f,.58f,.23f), heavyMat).transform;
            WeaponPart("Left boot", PrimitiveType.Cube, root, new Vector3(-.17f,-.88f,.07f), new Vector3(.25f,.13f,.38f), wallMat);
            WeaponPart("Right boot", PrimitiveType.Cube, root, new Vector3(.17f,-.88f,.07f), new Vector3(.25f,.13f,.38f), wallMat);
            var helmet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            helmet.name = "Helmet";
            helmet.transform.SetParent(root,false);
            helmet.transform.localPosition = new Vector3(0,.72f,0);
            helmet.transform.localScale = new Vector3(.72f,.62f,.72f);
            helmet.GetComponent<Renderer>().sharedMaterial = wallMat;
            helmet.GetComponent<SphereCollider>().radius = .5f;
            WeaponPart("Helmet visor", PrimitiveType.Cube, root, new Vector3(0,.75f,.22f), new Vector3(.42f,.13f,.08f), accentMat);
            if (e.isHeavy)
            {
                WeaponPart("Heavy shoulder armor", PrimitiveType.Cube, root, new Vector3(0,.37f,0), new Vector3(.94f,.2f,.46f), heavyMat);
                WeaponPart("Heavy chest shield", PrimitiveType.Cube, root, new Vector3(0,.06f,.24f), new Vector3(.66f,.48f,.08f), wallMat);
            }
        }

        void AnimateEnemy(Enemy e)
        {
            if (e.leftArm == null) return;
            float phase = Time.time * (e.isHeavy ? 5f : 8f) + e.animationOffset;
            float stride = Mathf.Sin(phase) * .45f;
            e.leftLeg.localRotation = Quaternion.Euler(stride * 55f,0,0);
            e.rightLeg.localRotation = Quaternion.Euler(-stride * 55f,0,0);
            e.leftArm.localRotation = Quaternion.Euler(-stride * 38f,0,-8f);
            e.rightArm.localRotation = Quaternion.Euler(stride * 38f,0,8f);
        }

        void ThrowGrenade()
        {
            if (grenadesRemaining <= 0 || Time.time < grenadeCooldown) return;
            grenadesRemaining--;
            grenadeCooldown = Time.time + .65f;
            GameObject body;
            GameObject grenadePrefab = Resources.Load<GameObject>("Models/FragGrenade");
            if (grenadePrefab != null)
            {
                body = Instantiate(grenadePrefab);
                body.name = "Thrown fragmentation grenade";
                body.transform.position = cam.transform.position + cam.transform.forward * .65f - cam.transform.right * .12f;
                // Blender Z-up -> Unity Y-up (same convention as the soldier/crate models); it tumbles in flight anyway.
                body.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                foreach (var existing in body.GetComponentsInChildren<Collider>()) Destroy(existing);
                body.AddComponent<SphereCollider>().radius = .11f;
            }
            else
            {
                body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                body.name = "Thrown fragmentation grenade";
                body.transform.position = cam.transform.position + cam.transform.forward * .65f - cam.transform.right * .12f;
                body.transform.localScale = Vector3.one * .22f;
                body.GetComponent<Renderer>().sharedMaterial = grenadeMat;
                body.GetComponent<SphereCollider>().radius = .5f;
            }
            grenades.Add(new Grenade { root=body, velocity=cam.transform.forward*12f+Vector3.up*5.5f, detonateAt=Time.time+2.35f });
        }

        void HandleADS() {
            if (Input.GetMouseButton(1) || touchFire) { // Right mouse button or touch fire used for ADS
                isADS = true;
                cam.fieldOfView = adsFOV;
            } else {
                isADS = false;
                cam.fieldOfView = defaultFOV;
            }
        }
        void Update()
        {
            for (int i=grenades.Count-1;i>=0;i--)
            {
                Grenade grenade=grenades[i];
                if (grenade.root == null) { grenades.RemoveAt(i); continue; }
                Vector3 old=grenade.root.transform.position;
                grenade.velocity += Vector3.down*9.81f*Time.deltaTime;
                Vector3 step=grenade.velocity*Time.deltaTime;
                if (step.sqrMagnitude > .000001f && Physics.Raycast(old,step.normalized,out RaycastHit hit,step.magnitude))
                {
                    grenade.root.transform.position=hit.point+hit.normal*.08f;
                    grenade.velocity=Vector3.Reflect(grenade.velocity,hit.normal)*.42f;
                }
                else grenade.root.transform.position=old+step;
                grenade.root.transform.Rotate(260f*Time.deltaTime,190f*Time.deltaTime,120f*Time.deltaTime);
                if (Time.time >= grenade.detonateAt)
                {
                    Vector3 blast=grenade.root.transform.position;
                    Destroy(grenade.root);
                    ExplodeGrenade(blast);
                    grenades.RemoveAt(i);
                }
            }
        }

        void ExplodeGrenade(Vector3 position)
        {
            const float radius=6.5f;
            for(int i=enemies.Count-1;i>=0;i--)
            {
                Enemy e=enemies[i];
                if(e.root==null)continue;
                float distance=Vector3.Distance(position,e.root.position);
                if(distance<radius) DamageEnemy(e,160f*(1f-distance/radius));
            }
            float playerDistance=Vector3.Distance(position,actor.position);
            if(playerDistance<radius) DamagePlayer(45f*(1f-playerDistance/radius));
            GameObject blast=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            blast.name="Grenade blast";
            blast.transform.position=position;
            blast.transform.localScale=Vector3.one*.5f;
            blast.GetComponent<Renderer>().sharedMaterial=accentMat;
            Destroy(blast.GetComponent<Collider>());
            Light light=blast.AddComponent<Light>();
            light.color=new Color(1f,.38f,.08f);
            light.range=12f;
            light.intensity=5f;
            Destroy(blast, .28f);
        }

        bool HasLineOfSight(Vector3 origin, Vector3 target, out RaycastHit hit)
        {
            Vector3 delta = target - origin;
            float distance = delta.magnitude;
            if (distance <= .01f) { hit = default; return false; }
            if (!Physics.Raycast(origin, delta / distance, out hit, distance + .25f)) return false;
            return hit.collider.GetComponentInParent<CharacterController>() == controller ||
                   hit.collider.transform == actor || hit.collider.transform.IsChildOf(actor);
        }

        void DamagePlayer(float amount)
        {
            if (gameOver) return;
            health = Mathf.Max(0, health - amount);
            damageFlash = .22f;
            if (health <= 0)
            {
                gameOver = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void EnemyShoot(Enemy e, Vector3 target)
        {
            Vector3 origin = e.root.position + Vector3.up * .62f;
            Vector3 aim = (target - origin).normalized;
            float spread = Mathf.Lerp(.095f, .025f, Mathf.Clamp01(Vector3.Distance(origin, target) / 28f));
            Vector3 direction = (aim + e.root.right * Random.Range(-spread, spread) + Vector3.up * Random.Range(-spread, spread)).normalized;
            Vector3 end = origin + direction * 30f;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, 30f))
            {
                end = hit.point;
                if (hit.collider.GetComponentInParent<CharacterController>() == controller ||
                    hit.collider.transform == actor || hit.collider.transform.IsChildOf(actor))
                    DamagePlayer(Random.Range(e.attackDamage * .72f, e.attackDamage * 1.12f));
            }
            SpawnTracer(origin, end, new Color(1f,.22f,.12f), .025f, .075f);
            if (audioSource != null && enemyShotClip != null) audioSource.PlayOneShot(enemyShotClip, .24f);
        }

        void HandleADS() {
            if (Input.GetMouseButton(1) || touchFire) { // Right mouse button or touch fire used for ADS
                isADS = true;
                cam.fieldOfView = adsFOV;
            } else {
                isADS = false;
                cam.fieldOfView = defaultFOV;
            }
        }
        void Update()
        {
            Vector3 playerTarget = actor.position + Vector3.up * .55f;
            for(int i=enemies.Count-1;i>=0;i--)
            {
                Enemy e=enemies[i];
                if(e.root==null){enemies.RemoveAt(i);continue;}
                Vector3 delta=actor.position-e.root.position; delta.y=0;
                float d=delta.magnitude;
                if (d < .01f) continue;
                Vector3 toward = delta / d;
                Vector3 desired = Vector3.zero;

                if (e.combatRole == 0)
                {
                    Vector3 flank = Vector3.Cross(Vector3.up,toward) * e.strafeSign;
                    desired = d > 5.5f ? (toward + flank*.48f) : (toward*.35f + flank*.65f);
                }
                else if (e.combatRole == 1)
                {
                    if (d > 19f) desired = toward;
                    else if (d < 11f) desired = -toward;
                    else desired = Vector3.Cross(Vector3.up,toward) * e.strafeSign;
                }
                else if (d > 17f) desired = toward;
                else if (d < 8f) desired = -toward * .7f;
                else
                {
                    if (Time.time >= e.nextStrafeAt)
                    {
                        e.strafeSign *= -1f;
                        e.nextStrafeAt = Time.time + Random.Range(1.4f, 2.8f);
                    }
                    desired = Vector3.Cross(Vector3.up, toward) * e.strafeSign;
                }

                Vector3 probeOrigin = e.root.position + Vector3.up * .7f;
                if (desired.sqrMagnitude > .01f &&
                    Physics.SphereCast(probeOrigin, .38f, desired.normalized, out RaycastHit obstacle, 1.15f))
                {
                    if (obstacle.collider.GetComponentInParent<EnemyMarker>() == null)
                    {
                        Vector3 sideA = Vector3.Cross(Vector3.up, toward);
                        Vector3 sideB = -sideA;
                        bool blockedA = Physics.Raycast(probeOrigin, sideA, 1.4f);
                        bool blockedB = Physics.Raycast(probeOrigin, sideB, 1.4f);
                        if (!blockedA) desired = sideA;
                        else if (!blockedB) desired = sideB;
                        else desired = -toward * .45f;
                    }
                }

                if (desired.sqrMagnitude > .01f)
                    e.root.position += desired.normalized * e.speed * Time.deltaTime;

                Vector3 face = actor.position - e.root.position; face.y = 0;
                if (face.sqrMagnitude > .01f)
                    e.root.rotation = Quaternion.Slerp(e.root.rotation, Quaternion.LookRotation(face), Time.deltaTime * 7f);

                AnimateEnemy(e);
                Vector3 eye = e.root.position + Vector3.up * .62f;
                if (d <= 28f && Time.time >= e.attackAt && HasLineOfSight(eye, playerTarget, out _))
                {
                    float roleDelay = e.combatRole == 1 ? Random.Range(1.8f,2.5f) : e.combatRole == 0 ? Random.Range(1.25f,1.7f) : Random.Range(1.45f,2f);
                    e.attackAt = Time.time + (e.isHeavy ? roleDelay*1.2f : roleDelay);
                    if (d < 2.2f) DamagePlayer(e.attackDamage + 4f);
                    else EnemyShoot(e, playerTarget);
                }
            }
        }

        void DamageEnemy(Enemy e,float amount)
        {
            if(e==null || e.root==null || e.dead) return;
            e.health-=amount;
            if(e.health<=0)
            {
                e.dead = true;
                Vector3 dropPosition = e.root.position;
                Destroy(e.root.gameObject); enemies.Remove(e); kills++;
                if (kills % 4 == 0) SpawnSupply(dropPosition);
                if(enemies.Count==0) waveDelay=2.5f;
            }
        }

        void SpawnSupply(Vector3 position)
        {
            var supply = GameObject.CreatePrimitive(PrimitiveType.Cube);
            supply.name = "Combat supply";
            supply.transform.position = position + Vector3.up * .35f;
            supply.transform.localScale = new Vector3(.48f,.48f,.48f);
            supply.GetComponent<Renderer>().sharedMaterial = pickupMat;
            supply.GetComponent<Collider>().isTrigger = true;
            pickups.Add(supply);
        }

        void HandleADS() {
            if (Input.GetMouseButton(1) || touchFire) { // Right mouse button or touch fire used for ADS
                isADS = true;
                cam.fieldOfView = adsFOV;
            } else {
                isADS = false;
                cam.fieldOfView = defaultFOV;
            }
        }
        void Update()
        {
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                GameObject pickup = pickups[i];
                if (pickup == null) { pickups.RemoveAt(i); continue; }
                pickup.transform.Rotate(0, 95f * Time.deltaTime, 0, Space.World);
                if (Vector3.Distance(actor.position, pickup.transform.position) <= 1.55f)
                {
                    reserve = Mathf.Min(240, reserve + 45);
                    health = Mathf.Min(100, health + 18f);
                    grenadesRemaining = Mathf.Min(5, grenadesRemaining + 1);
                    Destroy(pickup);
                    pickups.RemoveAt(i);
                }
            }
        }

        void Restart()
        {
            foreach(var e in enemies) if(e.root!=null) Destroy(e.root.gameObject);
            foreach(var pickup in pickups) if(pickup!=null) Destroy(pickup);
            foreach(var grenade in grenades) if(grenade.root!=null) Destroy(grenade.root);
            grenades.Clear();
            pickups.Clear();
            enemies.Clear(); health=100; weaponAmmo=new int[]{30,12,8}; weaponReserve=new int[]{180,72,48}; currentWeapon=0; grenadesRemaining=3; kills=0; headshots=0; wave=1; gameOver=false; reloading=false; paused=false; waveDelay=0; damageFlash=0; BuildWeaponModel(); SpawnWave();
            actor.position=new Vector3(0,1.2f,-25); actor.rotation=Quaternion.identity; look=Vector2.zero;
        }

        void OnGUI()
        {
            if(title==null)
            {
                title=new GUIStyle(GUI.skin.label){fontSize=30,fontStyle=FontStyle.Bold,normal={textColor=Color.white}};
                hud=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold,normal={textColor=Color.white}};
                small=new GUIStyle(GUI.skin.label){fontSize=13,normal={textColor=new Color(.75f,.82f,.86f)}};
                button=new GUIStyle(GUI.skin.button){fontSize=20,fontStyle=FontStyle.Bold};
            }
            if (Application.isMobilePlatform && !Application.isEditor && !paused && !gameOver)
            {
                float s = Mathf.Clamp(Screen.height * .095f, 54f, 88f);
                GUI.color = new Color(1f,1f,1f,.72f);
                GUI.Box(new Rect(Screen.width*.18f-s*.62f, Screen.height*.78f-s*.62f, s*1.24f, s*1.24f), "MOVE");
                GUI.Box(new Rect(Screen.width-s*1.35f, Screen.height-s*1.35f, s*1.2f, s*1.2f), "FIRE");
                GUI.Box(new Rect(Screen.width-s*2.55f, Screen.height-s*.95f, s, s*.72f), "SPRINT");
                GUI.Box(new Rect(Screen.width-s*2.55f, Screen.height-s*1.85f, s, s*.72f), "RELOAD");
                GUI.Box(new Rect(Screen.width-s*1.35f, Screen.height-s*2.5f, s, s*.72f), "GRENADE");
                GUI.Box(new Rect(Screen.width-s*2.55f, Screen.height-s*2.75f, s, s*.65f), "WEAPON");
                GUI.Box(new Rect(Screen.width-24-s*.72f, 18, s*.72f, s*.62f), "PAUSE");
                GUI.color = Color.white;
            }
            if(damageFlash>0) GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,ScaleMode.StretchToFill,false,0,new Color(.8f,.04f,.02f,damageFlash*1.8f),0,0);
            GUI.color=new Color(.025f,.04f,.055f,.8f); GUI.DrawTexture(new Rect(20,20,280,94),Texture2D.whiteTexture); GUI.color=Color.white;
            GUI.Label(new Rect(38,30,250,32),"TACTICAL STRIKE",title);
            GUI.Label(new Rect(40,72,250,25),"WAVE "+wave+"     ELIMINATED "+kills+"     HEADSHOTS "+headshots,small);
            GUI.Label(new Rect(24,Screen.height-86,300,44),"♥  "+Mathf.CeilToInt(health)+"%",title);
            GUI.Label(new Rect(Screen.width-245,Screen.height-88,220,42),reloading?"RELOADING…":ammo+"  /  "+reserve,hud);
            string[] weaponNames = { "ASSAULT RIFLE", "TACTICAL PISTOL", "COMBAT SHOTGUN" };
            GUI.Label(new Rect(Screen.width-245,Screen.height-52,220,25),weaponNames[currentWeapon]+"  •  "+(currentWeapon==2?"PUMP":"SEMI / AUTO"),small);
            GUI.Label(new Rect(Screen.width-245,Screen.height-112,220,22),"GRENADES  "+grenadesRemaining+"  [G]",small);
            GUI.Label(new Rect(Screen.width-245,Screen.height-135,220,22),"WEAPON  [1] [2] [3]",small);
            GUI.Label(new Rect(Screen.width/2-10,Screen.height/2-18,30,36),"+",new GUIStyle(hud){fontSize=30});
            if (Time.time < hitMarkerUntil)
            {
                GUIStyle hitStyle = new GUIStyle(hud) { fontSize = 27, alignment = TextAnchor.MiddleCenter, normal = { textColor = lastHitHeadshot ? new Color(1f,.72f,.18f) : Color.white } };
                GUI.Label(new Rect(Screen.width/2-24,Screen.height/2-34,48,48), lastHitHeadshot ? "✦" : "×", hitStyle);
            }
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (e.root == null || e.health >= e.maxHealth) continue;
                Vector3 screen = cam.WorldToScreenPoint(e.root.position + Vector3.up * 1.35f);
                if (screen.z <= 0) continue;
                float x = screen.x - 24f, y = Screen.height - screen.y;
                GUI.color = new Color(.02f,.02f,.02f,.8f);
                GUI.DrawTexture(new Rect(x,y,48,5),Texture2D.whiteTexture);
                GUI.color = e.isHeavy ? new Color(.95f,.58f,.16f,1f) : new Color(.85f,.16f,.12f,1f);
                GUI.DrawTexture(new Rect(x,y,48f*Mathf.Clamp01(e.health/e.maxHealth),5),Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            GUI.Label(new Rect(24,126,520,24),"WASD MOVE  •  MOUSE AIM  •  LMB FIRE  •  R RELOAD  •  SHIFT SPRINT",small);
            GUI.Label(new Rect(24,170,500,22),"1 RIFLE  •  2 PISTOL  •  3 SHOTGUN  •  G THROW GRENADE",small);
            GUI.Label(new Rect(24,148,360,22),"GREEN SUPPLY CRATES RESTORE HEALTH + AMMO",small);
            if(enemies.Count==0 && waveDelay>0) GUI.Label(new Rect(Screen.width/2-170,100,340,45),"AREA SECURED — NEXT WAVE",hud);
            if(paused || gameOver)
            {
                GUI.color=new Color(.015f,.025f,.04f,.92f); GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture); GUI.color=Color.white;
                string heading=gameOver?"MISSION FAILED":"PAUSED";
                GUI.Label(new Rect(Screen.width/2-220,Screen.height/2-120,440,60),heading,new GUIStyle(title){fontSize=42,alignment=TextAnchor.MiddleCenter});
                if(gameOver) GUI.Label(new Rect(Screen.width/2-150,Screen.height/2-45,300,35),"ELIMINATIONS  "+kills,new GUIStyle(hud){alignment=TextAnchor.MiddleCenter});
                if(GUI.Button(new Rect(Screen.width/2-110,Screen.height/2+15,220,54),gameOver?"REDEPLOY":"RESUME",button))
                { if(gameOver) Restart(); else paused=false; Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
                if(GUI.Button(new Rect(Screen.width/2-110,Screen.height/2+82,220,48),"QUIT TO DESKTOP",button)) Application.Quit();
            }
        }
    }

    sealed class EnemyMarker : MonoBehaviour { public ShooterGame.Enemy Owner; }
}
