using UnityEngine;

namespace FormulaRacer
{
    /// <summary>Runtime particle effects: tire smoke, off-track dust and impact sparks.</summary>
    public class CarEffects : MonoBehaviour
    {
        private Car _car;
        private ParticleSystem _smoke;
        private ParticleSystem _dust;
        private ParticleSystem _sparks;
        private ParticleSystem.MainModule _smokeMain;
        private ParticleSystem.EmissionModule _smokeEmit;
        private ParticleSystem.EmissionModule _dustEmit;
        private ParticleSystem.EmissionModule _sparksEmit;

        public void Initialize(Car car)
        {
            _car = car;

            _smoke = CreateEmitter("TireSmoke", new Vector3(0f, 0.25f, -1.6f),
                new Color(0.62f, 0.62f, 0.64f, 0.85f), 1.6f, 0.35f, 3.2f, 2.4f, false);
            _smokeEmit = _smoke.emission;
            _smokeEmit.rateOverTime = 0f;
            _smokeMain = _smoke.main;

            _dust = CreateEmitter("OffTrackDust", new Vector3(0f, 0.15f, -1.2f),
                new Color(0.55f, 0.48f, 0.38f, 0.9f), 1.3f, 0.5f, 4.0f, 2.8f, false);
            _dustEmit = _dust.emission;
            _dustEmit.rateOverTime = 0f;

            _sparks = CreateEmitter("ImpactSparks", new Vector3(0f, 0.35f, 1.4f),
                new Color(1.0f, 0.75f, 0.25f, 1f), 0.45f, 0.05f, 0.35f, 1.6f, true);
            _sparksEmit = _sparks.emission;
            _sparksEmit.rateOverTime = 0f;
        }

        private ParticleSystem CreateEmitter(string name, Vector3 localPos, Color color,
                                             float lifetime, float startSize, float gravity, float speed, bool additive)
        {
            var go = new GameObject(name);
            go.layer = Car.CarLayer;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.6f, startSize);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 240;
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 24f;
            shape.radius = 0.35f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.6f;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find(additive ? "FormulaRacer/ParticleAdd" : "FormulaRacer/ParticleSoft");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            mat.mainTexture = TextureFactory.SoftCircle();
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            rend.sharedMaterial = mat;

            ps.Play();
            return ps;
        }

        private void Update()
        {
            if (_car == null) return;
            float speed = Mathf.Abs(_car.ForwardSpeed);
            float skid = _car.SkidVisual;

            // Smoke when sliding or lighting up throttle hard at low speed (wheelspin)
            float smoke = skid > 0.25f ? (skid - 0.25f) / 0.75f : 0f;
            if (_car.ThrottleInput > 0.8f && speed < 8f) smoke = Mathf.Max(smoke, 0.5f);
            _smokeEmit.rateOverTime = smoke * (18f + speed * 0.9f);

            // Dust when running off the racing surface
            float lateral = Mathf.Abs(_car.TrackRef.LateralOffset(_car.transform.position));
            bool offTrack = lateral > FormulaRacer.Track.HalfWidth + 0.4f;
            _dustEmit.rateOverTime = offTrack ? Mathf.Min(46f, speed * 0.75f + 8f) : 0f;
        }

        public void EmitSparks(float strength)
        {
            if (_sparks == null) return;
            float s = Mathf.Clamp01(strength / 30f);
            _sparks.Emit(Mathf.RoundToInt(Mathf.Lerp(8, 34, s)));
        }
    }
}
