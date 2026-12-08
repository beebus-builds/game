using UnityEngine;

namespace FormulaRacer
{
    public class ChaseCamera : MonoBehaviour
    {
        public Camera Cam;
        public Car Target;
        public GameBootstrap Game;
        public int Mode;

        /// <summary>Dev-only: freeze the camera on an orbit around the target for asset shots.</summary>
        public bool CarShot;
        public float CarShotAngle;

        /// <summary>Dev-only: wide shot of the whole starting grid.</summary>
        public bool GridShot;

        /// <summary>Dev-only trailer camera: 0 = automatic, 1 = trackside pan.</summary>
        public int TrailerShot;

        private Vector3 _velocity;
        private float _shake;
        private float _menuAngle;
        private bool _menuSnap;

        private void Awake()
        {
            Cam = GetComponent<Camera>();
            if (Cam == null) Cam = gameObject.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.Skybox;
            Cam.nearClipPlane = 0.2f;
            Cam.farClipPlane = 2600f;
            Cam.fieldOfView = 62f;
            Cam.allowHDR = true;
            Cam.allowMSAA = !Application.isMobilePlatform;
            Cam.depth = -1;
            gameObject.tag = "MainCamera";
            if (GetComponent<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            if (RenderSettings.skybox == null)
                Cam.backgroundColor = new Color(0.52f, 0.68f, 0.86f);
        }

        public void Shake(float amount)
        {
            _shake = Mathf.Clamp(_shake + amount, 0f, 0.8f);
        }

        public void ToggleMode()
        {
            Mode = (Mode + 1) % 3;
        }

        /// <summary>Restarts the menu orbit from its opening angle.</summary>
        public void SnapMenu()
        {
            _menuSnap = false;
        }

        /// <summary>Places the camera behind the car when a race starts on a fresh circuit.</summary>
        public void SnapRace()
        {
            if (Target == null) return;
            Vector3 look = Target.transform.position + Target.Forward * 5.5f + Vector3.up * 1.15f;
            transform.position = Target.transform.position - Target.Forward * 8.5f + Vector3.up * 3.3f;
            transform.rotation = Quaternion.LookRotation(look - transform.position, Vector3.up);
            Cam.fieldOfView = 62f;
            _velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (Game == null) return;
            if (GridShot && Game.World != null)
            {
                GridShotCamera();
                return;
            }
            if (CarShot && Target != null)
            {
                CarShotOrbit();
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _shake = Mathf.MoveTowards(_shake, 0f, dt * 1.8f);
            float shakeX = (Mathf.PerlinNoise(Time.time * 41f, 3.2f) - 0.5f) * _shake * 0.7f;
            float shakeY = (Mathf.PerlinNoise(Time.time * 47f, 8.7f) - 0.5f) * _shake * 0.55f;

            switch (Game.State)
            {
                case GameState.Loading:
                case GameState.Menu:
                    Showcase(dt);
                    return;
                case GameState.Countdown:
                    OrbitCar(dt, 12.5f, 5.5f, 30f);
                    return;
                case GameState.Paused:
                    return;
                case GameState.Finished:
                    OrbitCar(dt, 8.5f, 4.0f, 16f);
                    return;
            }

            if (TrailerShot == 1 && Target != null)
            {
                TrailerTrackside();
                return;
            }

            if (Target == null) return;
            float speed01 = Mathf.Clamp01(Mathf.Abs(Target.ForwardSpeed) / Target.MaxSpeed);
            float distance = Mode == 0 ? 8.5f : Mode == 1 ? 5.8f : 12.5f;
            float height = Mode == 0 ? 3.3f : Mode == 1 ? 2.4f : 5.0f;

            Vector3 lookPoint = Target.transform.position + Target.Forward * 5.5f + Vector3.up * 1.15f;
            Vector3 desired = Target.transform.position - Target.Forward * distance + Vector3.up * height;

            RaycastHit hit;
            Vector3 from = Target.transform.position + Vector3.up * 1.4f;
            if (Physics.Linecast(from, desired, out hit, (1 << Car.GroundLayer) | (1 << Car.WallLayer), QueryTriggerInteraction.Ignore))
            {
                desired = hit.point + hit.normal * 0.35f + Vector3.up * 0.35f;
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, 0.10f);
            Quaternion lookRot = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            lookRot *= Quaternion.Euler(0f, 0f, -Target.SteerInput * speed01 * 2.8f);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 1f - Mathf.Exp(-dt * 9f));

            if (_shake > 0.001f)
                transform.position += new Vector3(shakeX, shakeY, 0f);

            float targetFov = Mathf.Lerp(62f, 78f, speed01) + (Mode == 1 ? 4f : 0f);
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, targetFov, 1f - Mathf.Exp(-dt * 3.5f));
        }

        /// <summary>Slow orbit around the hero car parked on the menu stage.</summary>
        private void Showcase(float dt)
        {
            if (Game.World == null) return;

            Vector3 centre = Game.World.MenuStage != null
                ? Game.World.MenuStage.position
                : Game.World.Track.PointAt(-20f);

            if (!_menuSnap) _menuAngle = Mathf.PI * 0.78f;
            _menuAngle += dt * 0.105f;

            Vector3 pos = centre + new Vector3(Mathf.Cos(_menuAngle) * 6.9f, 2.35f,
                                               Mathf.Sin(_menuAngle) * 6.9f);
            if (!_menuSnap)
            {
                transform.position = pos;
                _menuSnap = true;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-dt * 3f));
            }

            Vector3 look = centre + Vector3.up * 0.38f;
            Quaternion rot = Quaternion.LookRotation(look - transform.position, Vector3.up);
            if (Time.frameCount <= 2) transform.rotation = rot;
            else transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-dt * 4.5f));

            if (Time.frameCount <= 2) Cam.fieldOfView = 47f;
            else Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 47f, 1f - Mathf.Exp(-dt * 2f));
        }

        /// <summary>Fixed low trackside camera used for the trailer cutting shot.</summary>
        private void TrailerTrackside()
        {
            Track t = Game.World.Track;
            float p = Target.Rb != null ? t.ProgressAt(Target.Rb.position) : 0f;
            float ahead = p + 34f;
            Vector3 pos = t.PointAt(ahead) + t.RightAt(ahead) * 7.8f + Vector3.up * 1.3f;
            transform.position = pos;
            Vector3 look = Target.transform.position + Vector3.up * 0.7f;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            Cam.fieldOfView = 32f;
        }

        /// <summary>Wide fixed camera over the starting grid.</summary>
        private void GridShotCamera()
        {
            Track t = Game.World.Track;
            Vector3 centre = t.PointAt(-27f);
            Vector3 pos = t.PointAt(-56f) + Vector3.up * 17f + t.RightAt(-27f) * 7f;
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(centre + Vector3.up * 0.7f - pos, Vector3.up);
            Cam.fieldOfView = 56f;
        }

        /// <summary>Fixed orbit used by the -carshot asset-capture mode.</summary>
        private void CarShotOrbit()
        {
            float a = CarShotAngle * Mathf.Deg2Rad;
            Vector3 centre = Target.transform.position;
            Vector3 pos = centre + new Vector3(Mathf.Sin(a) * 6.2f, 2.35f, Mathf.Cos(a) * 6.2f);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(centre + Vector3.up * 0.5f - pos, Vector3.up);
            Cam.fieldOfView = 48f;
        }

        private void OrbitCar(float dt, float radius, float height, float degreesPerSecond)
        {
            if (Target == null) return;
            float angle = Time.time * degreesPerSecond * Mathf.Deg2Rad;
            Vector3 centre = Target.transform.position;
            Vector3 pos = centre + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-dt * 2.5f));
            Vector3 look = centre + Vector3.up * 0.9f;
            Quaternion rot = Quaternion.LookRotation(look - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-dt * 3f));
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 60f, 1f - Mathf.Exp(-dt * 2f));
        }
    }
}
