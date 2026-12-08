using System.Collections.Generic;
using UnityEngine;

namespace FormulaRacer
{
    /// <summary>Lightweight spline-following opponent with basic overtaking and recovery.</summary>
    public class AIDriver
    {
        public float Skill = 0.95f;
        public float LaneOffset;
        public float Phase;

        private float _stuckTimer;
        private float _reverseTimer;

        public void Reset()
        {
            _stuckTimer = 0f;
            _reverseTimer = 0f;
        }

        public void Update(Car car, Track track, List<Car> cars, float dt)
        {
            if (car == null || track == null || car.Rb == null) return;

            float speed = Mathf.Abs(car.ForwardSpeed);
            float progress = track.ProgressAt(car.Rb.position);

            if (_reverseTimer > 0f)
            {
                _reverseTimer -= dt;
                car.ThrottleInput = 0f;
                car.BrakeInput = 1f;
                car.SteerInput = -Mathf.Sign(car.SteerInput);
                if (_reverseTimer <= 0f) _stuckTimer = 0f;
                return;
            }

            if (speed < 2.5f && !car.ControlsLocked) _stuckTimer += dt;
            else _stuckTimer = Mathf.Max(0f, _stuckTimer - dt * 2f);

            if (_stuckTimer > 2.4f)
            {
                _reverseTimer = 1.1f;
                return;
            }

            float wobble = Mathf.Sin(Time.time * 0.27f + Phase) * 0.9f;
            float lane = LaneOffset + wobble;
            float look = Mathf.Clamp(9f + speed * 0.55f, 10f, 34f);
            Vector3 target = track.PointAt(progress + look) + track.RightAt(progress + look) * lane;
            Vector3 delta = target - car.Rb.position;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.001f) delta = car.Forward;
            float angle = Vector3.SignedAngle(car.Forward, delta.normalized, Vector3.up);
            float steer = Mathf.Clamp(angle / 28f, -1f, 1f);

            // Corner speed limit, with braking distance for upcoming corners.
            float limit = car.MaxSpeed * 1.01f;
            float[] checks = { 0f, 16f, 36f, 64f, 100f };
            for (int i = 0; i < checks.Length; i++)
            {
                float at = progress + checks[i];
                float turn = Vector3.Angle(track.TangentAt(at), track.TangentAt(at + 22f));
                float cornerSpeed = Mathf.Lerp(car.MaxSpeed * 1.02f, 17f, Mathf.Clamp01(turn / 58f));
                float allowed = Mathf.Sqrt(cornerSpeed * cornerSpeed + 2f * 27f * checks[i]);
                if (allowed < limit) limit = allowed;
            }
            float desiredSpeed = limit;

            float trafficBrake = 0f;
            if (cars != null)
            {
                for (int i = 0; i < cars.Count; i++)
                {
                    Car other = cars[i];
                    if (other == null || other == car) continue;
                    Vector3 d = other.Rb.position - car.Rb.position;
                    float ahead = Vector3.Dot(d, car.Forward);
                    if (ahead <= 0f || ahead > 16f) continue;
                    float side = Vector3.Dot(d, car.transform.right);
                    if (Mathf.Abs(side) > 2.6f) continue;
                    float sideClear = Mathf.Abs(side);
                    steer += side > 0f ? -0.55f : 0.55f;
                    if (ahead < 7.5f && sideClear < 1.9f) trafficBrake = 0.7f;
                }
            }

            float rubberBand = 1f;
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.Player != null)
            {
                float diff = GameBootstrap.Instance.Player.RaceDistance - car.RaceDistance;
                rubberBand = 1f + Mathf.Clamp(diff / 700f, -0.03f, 0.07f);
            }

            float targetSpeed = desiredSpeed * Skill * rubberBand;
            float speedKmh = speed * 3.6f;
            float targetKmh = targetSpeed * 3.6f;

            if (speedKmh < targetKmh - 4f)
            {
                car.ThrottleInput = 1f;
                car.BrakeInput = 0f;
            }
            else if (speedKmh > targetKmh + 5f)
            {
                car.ThrottleInput = 0f;
                car.BrakeInput = Mathf.Max(0.7f, trafficBrake);
            }
            else
            {
                car.ThrottleInput = 0.55f;
                car.BrakeInput = trafficBrake * 0.5f;
            }

            car.SteerInput = Mathf.MoveTowards(car.SteerInput, Mathf.Clamp(steer, -1f, 1f), dt * 4.5f);
        }
    }
}
