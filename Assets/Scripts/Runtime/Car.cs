using UnityEngine;

namespace FormulaRacer
{
    public class Car : MonoBehaviour
    {
        public const int GroundLayer = 0;
        public const int WallLayer = 9;
        public const int CarLayer = 10;

        [Header("Identity")]
        public bool IsPlayer;
        public string DriverName = "DRIVER";
        public string TeamName = "TEAM";
        public int Number = 1;
        public int TeamIndex;
        public Color TeamColor = Color.cyan;

        [Header("Setup")]
        public Rigidbody Rb;
        public Transform BodyVisual;
        public Transform[] FrontSteerPivots = new Transform[2];
        public Transform[] SpinPivots = new Transform[4];
        public Material BrakeLightMaterial;
        public Track TrackRef;
        public AIDriver Ai;

        [Header("Tuning")]
        public float MaxSpeed = 72f;
        public float EnginePower = 22f;
        public float BrakePower = 34f;
        public float ReversePower = 8f;
        public float OnTrackGrip = 26f;
        public float OffTrackGrip = 7f;
        public float HoverHeight = 0.08f;
        public float HoverSpring = 95f;
        public float HoverDamping = 14f;

        [Header("Inputs (driven externally)")]
        public float SteerInput;
        public float ThrottleInput;
        public float BrakeInput;
        public bool Handbrake;
        public bool ControlsLocked = true;

        [Header("Race")]
        public int LapsCompleted;
        public int Position = 1;
        public float RaceDistance;
        public float LapStartTime;
        public float LastLap = -1f;
        public float BestLap = -1f;
        public float FinishTime = -1f;
        public bool Finished;

        private float _heading;
        private float _lastProgress;
        private bool _progressInit;
        private float _distanceOffset;
        private bool _started;
        private bool _grounded;
        private float _wheelSpin;
        private float _skidAmount;
        private float _lean;
        private float _pitch;
        private float _suspension;
        private Vector3 _lastGroundNormal = Vector3.up;

        private AudioSource _engine;
        private AudioSource _skid;
        private AudioSource _wind;

        private static readonly Vector3[] ProbePoints =
        {
            new Vector3(-0.78f, 0f, 1.35f),
            new Vector3(0.78f, 0f, 1.35f),
            new Vector3(-0.78f, 0f, -1.35f),
            new Vector3(0.78f, 0f, -1.35f)
        };

        public float ForwardSpeed { get { return Vector3.Dot(Rb != null ? Rb.linearVelocity : Vector3.zero, transform.forward); } }
        public float SpeedKmh { get { return Mathf.Abs(ForwardSpeed) * 3.6f; } }
        public float SkidVisual { get { return _skidAmount; } }
        public Vector3 Forward { get { return transform.forward; } }
        public bool IsGrounded { get { return _grounded; } }

        public void Setup(Track track, bool player, string driverName, int number, Color color, float maxSpeed)
        {
            TrackRef = track;
            IsPlayer = player;
            DriverName = driverName;
            Number = number;
            TeamColor = color;
            MaxSpeed = maxSpeed;
            _heading = transform.eulerAngles.y;
            SetupAudio();
        }

        private void SetupAudio()
        {
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.clip = AudioBank.Engine;
            _engine.loop = true;
            _engine.playOnAwake = false;
            _engine.spatialBlend = IsPlayer ? 0f : 0.75f;
            _engine.rolloffMode = AudioRolloffMode.Linear;
            _engine.minDistance = 8f;
            _engine.maxDistance = 90f;
            _engine.dopplerLevel = 0f;
            _engine.volume = 0.2f;
            _engine.Play();

            if (IsPlayer)
            {
                _skid = gameObject.AddComponent<AudioSource>();
                _skid.clip = AudioBank.Skid;
                _skid.loop = true;
                _skid.spatialBlend = 0f;
                _skid.volume = 0f;
                _skid.Play();

                _wind = gameObject.AddComponent<AudioSource>();
                _wind.clip = AudioBank.Wind;
                _wind.loop = true;
                _wind.spatialBlend = 0f;
                _wind.volume = 0f;
                _wind.Play();
            }
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (Rb != null)
            {
                Rb.isKinematic = false;
                Rb.linearVelocity = Vector3.zero;
                Rb.angularVelocity = Vector3.zero;
                Rb.position = position;
            }
            transform.SetPositionAndRotation(position, rotation);
            _heading = rotation.eulerAngles.y;
            _progressInit = false;
            _started = false;
            _lastProgress = 0f;
            _distanceOffset = 0f;
        }

        /// <summary>Parks the car on the menu stage with physics disabled.</summary>
        public void SetMenuPose(Vector3 position, Quaternion rotation)
        {
            if (Rb != null)
            {
                Rb.linearVelocity = Vector3.zero;
                Rb.angularVelocity = Vector3.zero;
                Rb.isKinematic = true;
                Rb.position = position;
            }
            transform.SetPositionAndRotation(position, rotation);
            _heading = rotation.eulerAngles.y;
        }

        public void EnablePhysics()
        {
            if (Rb != null) Rb.isKinematic = false;
        }

        public void ResetRaceState()
        {
            LapsCompleted = 0;
            RaceDistance = 0f;
            LapStartTime = 0f;
            LastLap = -1f;
            BestLap = -1f;
            FinishTime = -1f;
            Finished = false;
            _progressInit = false;
            _started = false;
            _lastProgress = 0f;
            _distanceOffset = 0f;
            SteerInput = 0f;
            ThrottleInput = 0f;
            BrakeInput = 0f;
            Handbrake = false;
            ControlsLocked = true;
        }

        private void FixedUpdate()
        {
            if (Rb == null || TrackRef == null) return;
            float dt = Time.fixedDeltaTime;

            if (!IsPlayer && Ai != null && !ControlsLocked && !Finished)
                Ai.Update(this, TrackRef, GameBootstrap.Instance != null ? GameBootstrap.Instance.Cars : null, dt);

            if (ControlsLocked || Finished)
            {
                ThrottleInput = 0f;
                BrakeInput = 1f;
                SteerInput = 0f;
            }

            float fSpeed = ForwardSpeed;
            float speed01 = Mathf.Clamp01(Mathf.Abs(fSpeed) / MaxSpeed);

            UpdateGrounding(dt);

            float lateral = Mathf.Abs(TrackRef.LateralOffset(Rb.position));
            bool onRoad = lateral <= Track.HalfWidth + 0.9f;
            float grip = onRoad ? OnTrackGrip : OffTrackGrip;
            if (Handbrake) grip *= 0.28f;
            if (lateral > CurbLimit()) grip *= 0.55f;

            Vector3 velocity = Rb.linearVelocity;
            Vector3 right = transform.right;
            Vector3 forward = transform.forward;

            // Lateral grip.
            Vector3 lateralVel = Vector3.Project(velocity, right);
            float latSpeed = lateralVel.magnitude;
            if (latSpeed > 0.01f)
            {
                Vector3 latForce = -lateralVel / latSpeed * Mathf.Min(latSpeed * grip, 48f);
                Rb.AddForce(latForce, ForceMode.Acceleration);
            }

            // Engine / brake / reverse.
            if (BrakeInput > 0.05f)
            {
                if (fSpeed > 1.0f)
                    Rb.AddForce(-forward * (BrakePower * BrakeInput), ForceMode.Acceleration);
                else if (!ControlsLocked)
                    Rb.AddForce(-forward * (ReversePower * BrakeInput), ForceMode.Acceleration);
            }

            if (ThrottleInput > 0.05f && !ControlsLocked)
            {
                float power = EnginePower * ThrottleInput * (1f - Mathf.Clamp01(fSpeed / MaxSpeed));
                Rb.AddForce(forward * power, ForceMode.Acceleration);
            }

            // Aero downforce.
            Rb.AddForce(Vector3.down * (speed01 * 16f), ForceMode.Acceleration);

            // Steering.
            float steerAuthority = Mathf.Clamp01(Mathf.Abs(fSpeed) / 3f);
            float maxTurn = Mathf.Lerp(95f, 22f, speed01);
            float direction = fSpeed < -0.3f ? -1f : 1f;
            _heading += SteerInput * maxTurn * steerAuthority * direction * dt;
            Rb.MoveRotation(Quaternion.Euler(0f, _heading, 0f));

            // Never let the arcade car run away vertically.
            if (Rb.linearVelocity.y > 12f)
                Rb.linearVelocity = new Vector3(Rb.linearVelocity.x, 12f, Rb.linearVelocity.z);

            // Visual state for the frame.
            _skidAmount = Mathf.Clamp01((latSpeed - 2f) / 7f);
            _lean = Mathf.Lerp(_lean, -SteerInput * speed01 * 5.5f, dt * 6f);
            _pitch = Mathf.Lerp(_pitch, -ThrottleInput * 1.2f + BrakeInput * 1.2f, dt * 4f);
        }

        private float CurbLimit()
        {
            return TrackRef != null ? Track.HalfWidth + Track.CurbOuter : 7.8f;
        }

        private void UpdateGrounding(float dt)
        {
            float highest = float.MinValue;
            int hits = 0;
            Vector3 normalSum = Vector3.zero;

            for (int i = 0; i < ProbePoints.Length; i++)
            {
                Vector3 origin = transform.TransformPoint(ProbePoints[i] + Vector3.up * 0.6f);
                RaycastHit hit;
                if (Physics.Raycast(origin, Vector3.down, out hit, 4f, 1 << GroundLayer, QueryTriggerInteraction.Ignore))
                {
                    if (hit.point.y > highest) highest = hit.point.y;
                    normalSum += hit.normal;
                    hits++;
                }
            }

            _grounded = hits > 0;
            if (!_grounded) return;

            _lastGroundNormal = (normalSum / hits).normalized;
            float targetY = highest + HoverHeight;
            float error = targetY - Rb.position.y;
            float vy = Rb.linearVelocity.y;
            float lift = 25f + error * HoverSpring - vy * HoverDamping;
            lift = Mathf.Clamp(lift, 0f, 80f);
            Rb.AddForce(Vector3.up * lift, ForceMode.Acceleration);
        }

        private void Update()
        {
            if (Rb == null) return;
            float dt = Time.deltaTime;
            float fSpeed = ForwardSpeed;
            float speed01 = Mathf.Clamp01(Mathf.Abs(fSpeed) / MaxSpeed);

            if (BodyVisual != null)
            {
                Vector3 target = new Vector3(_pitch, 0f, _lean);
                BodyVisual.localRotation = Quaternion.Slerp(BodyVisual.localRotation,
                    Quaternion.Euler(target), 1f - Mathf.Exp(-dt * 8f));

                // Subtle suspension travel: squat on power, dive under braking, lift off ground.
                float suspensionTarget = _grounded
                    ? -0.012f - speed01 * 0.011f + (BrakeInput > 0.2f ? -0.014f : 0f)
                      + ThrottleInput * 0.006f
                    : 0.03f;
                _suspension = Mathf.Lerp(_suspension, suspensionTarget, 1f - Mathf.Exp(-dt * 7f));
                BodyVisual.localPosition = new Vector3(0f, _suspension, 0f);
            }

            float steerVisual = SteerInput * 24f;
            for (int i = 0; i < FrontSteerPivots.Length; i++)
                if (FrontSteerPivots[i] != null)
                    FrontSteerPivots[i].localRotation = Quaternion.Slerp(FrontSteerPivots[i].localRotation,
                        Quaternion.Euler(0f, steerVisual, 0f), 1f - Mathf.Exp(-dt * 12f));

            _wheelSpin += fSpeed / 0.36f * Mathf.Rad2Deg * dt;
            _wheelSpin %= 360f;
            for (int i = 0; i < SpinPivots.Length; i++)
                if (SpinPivots[i] != null)
                    SpinPivots[i].localRotation = Quaternion.Euler(_wheelSpin, 0f, 0f);

            if (_engine != null)
            {
                float throttle = Mathf.Clamp01(ThrottleInput);
                _engine.pitch = Mathf.Lerp(0.72f, 2.35f, speed01) + throttle * 0.06f;
                _engine.volume = (IsPlayer ? 0.30f : 0.22f) + throttle * 0.22f;
            }
            if (_skid != null)
            {
                _skid.volume = _skidAmount * 0.55f;
                _skid.pitch = 0.9f + speed01 * 0.35f;
            }
            if (_wind != null)
                _wind.volume = speed01 * 0.30f;

            if (BrakeLightMaterial != null)
            {
                float glow = BrakeInput > 0.2f ? 2.4f : 0.35f;
                BrakeLightMaterial.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.05f) * glow);
            }
        }

        /// <summary>Called by the race director every frame.</summary>
        public void UpdateRace(Track track, float raceTime)
        {
            float length = track.Length;
            float p = track.ProgressAt(Rb.position);

            if (!_progressInit)
            {
                _progressInit = true;
                _lastProgress = p;
                _distanceOffset = p > length * 0.5f ? -length : 0f;
            }
            else
            {
                bool forwardWrap = _lastProgress > length * 0.72f && p < length * 0.28f;
                bool backwardWrap = _lastProgress < length * 0.28f && p > length * 0.72f;
                if (forwardWrap)
                {
                    _distanceOffset += length;
                    if (!_started)
                    {
                        _started = true;
                        LapStartTime = raceTime;
                    }
                }
                else if (backwardWrap)
                {
                    _distanceOffset -= length;
                }
            }

            _lastProgress = p;
            RaceDistance = _distanceOffset + p;

            int laps = Mathf.FloorToInt(RaceDistance / length);
            if (laps < 0) laps = 0;
            if (laps > LapsCompleted)
            {
                for (int i = LapsCompleted; i < laps; i++)
                {
                    float lapTime = Mathf.Max(0.01f, raceTime - LapStartTime);
                    LastLap = lapTime;
                    if (BestLap < 0f || lapTime < BestLap) BestLap = lapTime;
                    LapStartTime = raceTime;
                }
                LapsCompleted = laps;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact < 3.5f) return;
            if (_engine != null)
                _engine.PlayOneShot(AudioBank.Impact, Mathf.Clamp01(impact / 30f) * 0.9f);
            if (IsPlayer && GameBootstrap.Instance != null)
                GameBootstrap.Instance.CameraShake(Mathf.Clamp01(impact / 28f) * 0.45f);
            var fx = GetComponent<CarEffects>();
            if (fx != null) fx.EmitSparks(impact);
        }
    }
}
