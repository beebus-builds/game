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
        const int MagSize = 30;
        const float FireInterval = 0.105f;
        static ShooterGame instance;
        readonly List<Enemy> enemies = new List<Enemy>();
        readonly List<GameObject> mapObjects = new List<GameObject>();
        Camera cam;
        Transform actor;
        CharacterController controller;
        Transform weapon;
        int ammo = MagSize, reserve = 180, kills, wave = 1;
        float health = 100, fireAt, reloadAt, damageFlash, waveDelay;
        bool reloading, paused, gameOver;
        Vector2 look;
        GUIStyle title, hud, small, button;
        Material playerMat, enemyMat, floorMat, wallMat, accentMat;
        AudioSource audioSource;

        public sealed class Enemy
        {
            public Transform root;
            public float health = 100, attackAt, speed;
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
            playerMat = MakeMat(new Color(.12f,.42f,.34f), .25f);
            enemyMat = MakeMat(new Color(.56f,.16f,.13f), .12f);
            floorMat = MakeMat(new Color(.16f,.19f,.21f), .05f);
            wallMat = MakeMat(new Color(.25f,.29f,.31f), .18f);
            accentMat = MakeMat(new Color(.94f,.52f,.12f), .3f);
        }

        Material MakeMat(Color c, float metallic)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c; m.SetFloat("_Metallic", metallic); m.SetFloat("_Glossiness", .42f);
            return m;
        }

        GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=name; g.transform.position=pos; g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=mat; mapObjects.Add(g); return g;
        }

        void BuildArena()
        {
            RenderSettings.ambientLight = new Color(.43f,.46f,.5f);
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(.12f,.16f,.19f);
            RenderSettings.fogDensity = .008f;
            var sun = new GameObject("Arena key light").AddComponent<Light>();
            sun.type=LightType.Directional; sun.intensity=1.25f; sun.transform.rotation=Quaternion.Euler(48,-32,0);
            Cube("Arena floor",new Vector3(0,-.6f,0),new Vector3(64,1,64),floorMat);
            // Perimeter and staggered cover lanes create readable combat sightlines.
            Cube("North perimeter",new Vector3(0,3,31),new Vector3(64,7,1),wallMat);
            Cube("South perimeter",new Vector3(0,3,-31),new Vector3(64,7,1),wallMat);
            Cube("East perimeter",new Vector3(31,3,0),new Vector3(1,7,64),wallMat);
            Cube("West perimeter",new Vector3(-31,3,0),new Vector3(1,7,64),wallMat);
            for(int i=-2;i<=2;i++)
            {
                float x=i*10;
                Cube("Central barricade "+i,new Vector3(x,1.05f,0),new Vector3(3.5f,2.1f,7),wallMat);
                Cube("North cover "+i,new Vector3(x+4,1.0f,17),new Vector3(5,2,2.2f),wallMat);
                Cube("South cover "+i,new Vector3(x-4,1.0f,-17),new Vector3(5,2,2.2f),wallMat);
            }
            for(int i=0;i<4;i++)
            {
                float x=(i%2==0?-1:1)*23, z=(i<2?-1:1)*22;
                Cube("Tower "+i,new Vector3(x,4,z),new Vector3(4,8,4),wallMat);
                Cube("Tower beacon "+i,new Vector3(x,8.2f,z),new Vector3(4.2f,.35f,4.2f),accentMat);
            }
            for(int i=-3;i<=3;i++)
                Cube("Lane marker "+i,new Vector3(i*8,-.075f,0),new Vector3(.16f,.03f,50),accentMat);
            var sky=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sky.name="Arena atmosphere"; sky.transform.position=Vector3.zero; sky.transform.localScale=Vector3.one*180;
            sky.GetComponent<Collider>().enabled=false;
            var sm=new Material(Shader.Find("Skybox/Procedural")); if(sm!=null) RenderSettings.skybox=sm;
            Destroy(sky);
        }

        void BuildPlayer()
        {
            var p=new GameObject("Operator"); p.transform.position=new Vector3(0,1.2f,-25);
            actor=p.transform; controller=p.AddComponent<CharacterController>(); controller.height=1.8f; controller.radius=.38f;
            controller.stepOffset=.3f; controller.slopeLimit=48;
            cam=new GameObject("First person camera").AddComponent<Camera>();
            cam.transform.SetParent(p.transform); cam.transform.localPosition=new Vector3(0,.62f,0);
            cam.fieldOfView=82; cam.nearClipPlane=.04f; cam.farClipPlane=180;
            cam.gameObject.AddComponent<AudioListener>();
            var gun=GameObject.CreatePrimitive(PrimitiveType.Cube);
            gun.name="Rifle receiver"; gun.transform.SetParent(cam.transform,false);
            gun.transform.localPosition=new Vector3(.28f,-.25f,.55f);
            gun.transform.localRotation=Quaternion.Euler(0,0,-2);
            gun.transform.localScale=new Vector3(.16f,.17f,.62f);
            gun.GetComponent<Renderer>().sharedMaterial=wallMat;
            Destroy(gun.GetComponent<Collider>()); weapon=gun.transform;
            var barrel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name="Rifle barrel"; barrel.transform.SetParent(cam.transform,false);
            barrel.transform.localPosition=new Vector3(.28f,-.2f,.91f);
            barrel.transform.localRotation=Quaternion.Euler(90,0,0);
            barrel.transform.localScale=new Vector3(.035f,.25f,.035f);
            barrel.GetComponent<Renderer>().sharedMaterial=accentMat; Destroy(barrel.GetComponent<Collider>());
        }

        void Update()
        {
            if(gameOver){ if(Input.GetKeyDown(KeyCode.Return)) Restart(); return; }
            if(Input.GetKeyDown(KeyCode.Escape)){ paused=!paused; Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked; Cursor.visible=paused; }
            if(paused) return;
            if(Cursor.lockState!=CursorLockMode.Locked && Input.GetMouseButtonDown(0)){ Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
            Aim(); Move();
            if(Input.GetMouseButton(0)) Fire();
            if(Input.GetKeyDown(KeyCode.R)) BeginReload();
            if(reloading && Time.time>=reloadAt) FinishReload();
            UpdateEnemies();
            if(damageFlash>0) damageFlash-=Time.deltaTime;
            if(enemies.Count==0 && waveDelay<=0) waveDelay=2.5f;
            if(waveDelay>0 && (waveDelay-=Time.deltaTime)<=0){ wave++; SpawnWave(); }
        }

        void Aim()
        {
            look.x += Input.GetAxisRaw("Mouse X")*2.25f;
            look.y = Mathf.Clamp(look.y-Input.GetAxisRaw("Mouse Y")*2.1f,-82,82);
            actor.rotation=Quaternion.Euler(0,look.x,0);
            cam.transform.localRotation=Quaternion.Euler(look.y,0,0);
        }

        void Move()
        {
            float speed=Input.GetKey(KeyCode.LeftShift)?9.2f:6.1f;
            Vector3 dir=actor.right*Input.GetAxisRaw("Horizontal")+actor.forward*Input.GetAxisRaw("Vertical");
            if(dir.sqrMagnitude>1) dir.Normalize();
            controller.Move((dir*speed+Vector3.down*2.5f)*Time.deltaTime);
            if(weapon!=null) weapon.localPosition=Vector3.Lerp(weapon.localPosition,new Vector3(.28f,-.25f,.55f)+(dir.sqrMagnitude>.1f?new Vector3(0,Mathf.Sin(Time.time*12)*.012f,0):Vector3.zero),Time.deltaTime*12);
        }

        void Fire()
        {
            if(Time.time<fireAt || reloading) return;
            if(ammo<=0){ BeginReload(); return; }
            fireAt=Time.time+FireInterval; ammo--;
            weapon.localPosition+=new Vector3(0,0,-.055f);
            Ray ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
            if(Physics.Raycast(ray,out RaycastHit hit,110))
            {
                var target=hit.collider.GetComponentInParent<EnemyMarker>();
                if(target!=null) DamageEnemy(target.Owner,34f);
                else
                {
                    var impact=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    impact.transform.position=hit.point; impact.transform.localScale=Vector3.one*.07f;
                    impact.GetComponent<Renderer>().sharedMaterial=accentMat; Destroy(impact.GetComponent<Collider>()); Destroy(impact,1.1f);
                }
            }
        }

        void BeginReload()
        {
            if(reloading || ammo==MagSize || reserve<=0) return;
            reloading=true; reloadAt=Time.time+1.55f;
        }
        void FinishReload()
        {
            int n=Mathf.Min(MagSize-ammo,reserve); ammo+=n; reserve-=n; reloading=false;
        }

        void SpawnWave()
        {
            int count=Mathf.Min(4+wave*2,18);
            for(int i=0;i<count;i++)
            {
                float a=(i/(float)count)*Mathf.PI*2;
                Vector3 pos=new Vector3(Mathf.Cos(a)*25,1.05f,Mathf.Sin(a)*25);
                var root=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                root.name="Hostile "+(i+1); root.transform.position=pos;
                root.GetComponent<Renderer>().sharedMaterial=enemyMat;
                root.GetComponent<CapsuleCollider>().height=1.8f;
                var e=new Enemy{root=root.transform,health=100,speed=2.1f+Mathf.Min(wave*.12f,1.5f)};
                var marker=root.AddComponent<EnemyMarker>(); marker.Owner=e;
                var head=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name="Helmet"; head.transform.SetParent(root.transform,false); head.transform.localPosition=new Vector3(0,.72f,0); head.transform.localScale=new Vector3(.72f,.62f,.72f);
                head.GetComponent<Renderer>().sharedMaterial=wallMat; Destroy(head.GetComponent<Collider>());
                enemies.Add(e);
            }
        }

        void UpdateEnemies()
        {
            for(int i=enemies.Count-1;i>=0;i--)
            {
                Enemy e=enemies[i]; if(e.root==null){enemies.RemoveAt(i);continue;}
                Vector3 delta=actor.position-e.root.position; delta.y=0;
                float d=delta.magnitude;
                if(d>1.65f)
                {
                    Vector3 step=delta.normalized*e.speed*Time.deltaTime;
                    e.root.position+=step; e.root.rotation=Quaternion.Slerp(e.root.rotation,Quaternion.LookRotation(delta),Time.deltaTime*5);
                }
                else if(Time.time>=e.attackAt)
                {
                    e.attackAt=Time.time+1.05f; health-=8f; damageFlash=.18f;
                    if(health<=0){health=0;gameOver=true;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
                }
            }
        }

        void DamageEnemy(Enemy e,float amount)
        {
            if(e==null || e.root==null) return;
            e.health-=amount;
            if(e.health<=0)
            {
                Vector3 p=e.root.position; Destroy(e.root.gameObject); enemies.Remove(e); kills++;
                if(enemies.Count==0) waveDelay=2.5f;
            }
        }

        void Restart()
        {
            foreach(var e in enemies) if(e.root!=null) Destroy(e.root.gameObject);
            enemies.Clear(); health=100; ammo=MagSize; reserve=180; kills=0; wave=1; gameOver=false; waveDelay=0; SpawnWave();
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
            if(damageFlash>0) GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,ScaleMode.StretchToFill,false,0,new Color(.8f,.04f,.02f,damageFlash*1.8f),0,0);
            GUI.color=new Color(.025f,.04f,.055f,.8f); GUI.DrawTexture(new Rect(20,20,280,94),Texture2D.whiteTexture); GUI.color=Color.white;
            GUI.Label(new Rect(38,30,250,32),"TACTICAL STRIKE",title);
            GUI.Label(new Rect(40,72,250,25),"WAVE "+wave+"     ELIMINATED "+kills,small);
            GUI.Label(new Rect(24,Screen.height-86,300,44),"♥  "+Mathf.CeilToInt(health)+"%",title);
            GUI.Label(new Rect(Screen.width-245,Screen.height-88,220,42),reloading?"RELOADING…":ammo+"  /  "+reserve,hud);
            GUI.Label(new Rect(Screen.width-245,Screen.height-52,220,25),"ASSAULT RIFLE  •  AUTO",small);
            GUI.Label(new Rect(Screen.width/2-10,Screen.height/2-18,30,36),"+",new GUIStyle(hud){fontSize=30});
            GUI.Label(new Rect(24,126,420,24),"WASD MOVE  •  MOUSE AIM  •  LMB FIRE  •  R RELOAD  •  SHIFT SPRINT",small);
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
