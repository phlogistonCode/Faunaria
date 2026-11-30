using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Faunaria.UI
{
    // Coordinates shared by the bowl illustration and IMGUI are in pixels, with Y pointing down.
    sealed class SunnyBasket : IDisposable
    {
        public const float EggWidth = 73f, EggHeight = 94f;
        const float PixelsPerUnit = 100f, Step = 1f / 90f;
        // Front inner rim of each illustration, from the left wall to the center.
        static readonly Vector2[][] HalfRims =
        {
            new[] { new Vector2(196, 153), new Vector2(196, 538), new Vector2(200, 551), new Vector2(206, 561),
                new Vector2(216, 568), new Vector2(228, 572), new Vector2(240, 573) },
            new[] { new Vector2(146, 153), new Vector2(146, 520), new Vector2(153, 552), new Vector2(166, 575),
                new Vector2(185, 594), new Vector2(211, 607), new Vector2(240, 613) },
            new[] { new Vector2(26, 153), new Vector2(26, 440), new Vector2(31, 479), new Vector2(47, 519),
                new Vector2(70, 551), new Vector2(101, 579), new Vector2(143, 603), new Vector2(190, 621), new Vector2(240, 629) },
            new[] { new Vector2(26, 153), new Vector2(26, 440), new Vector2(29, 479), new Vector2(44, 517),
                new Vector2(64, 549), new Vector2(91, 576), new Vector2(123, 600), new Vector2(160, 618),
                new Vector2(199, 630), new Vector2(240, 634) }
        };

        readonly Scene _scene;
        readonly EdgeCollider2D _rim;
        readonly PhysicsScene2D _physics;
        readonly PhysicsMaterial2D _shell = new PhysicsMaterial2D("Egg shell") { friction = .36f, bounciness = .19f };
        readonly List<Rigidbody2D> _eggs = new List<Rigidbody2D>();
        Rigidbody2D _pinned;
        Sensor _activeSensor;
        bool _enabledSensor;
        float _remaining;
        public int Tier { get; private set; }
        Vector2[] ActiveRim => HalfRims[Mathf.Min(Tier, HalfRims.Length - 1)];
        Vector2 _gravity = Vector2.down * 10.5f;

        public SunnyBasket()
        {
            _scene = SceneManager.CreateScene("SunnyBasket", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            _physics = _scene.GetPhysicsScene2D();
            _rim = CreateObject("Basket rim").AddComponent<EdgeCollider2D>();
            _rim.edgeRadius = .012f;
            _rim.sharedMaterial = _shell;
        }

        GameObject CreateObject(string name)
        {
            var obj = new GameObject(name);
            SceneManager.MoveGameObjectToScene(obj, _scene);
            return obj;
        }

        static Vector2 World(Vector2 pixels) => new Vector2(pixels.x, -pixels.y) / PixelsPerUnit;
        static Vector2 Pixels(Vector2 world) => new Vector2(world.x, -world.y) * PixelsPerUnit;

        public Vector2 Position(int index) => Pixels(_eggs[index].position);
        public float Angle(int index) => -_eggs[index].rotation;

        public void Clear()
        {
            for (int i = _eggs.Count - 1; i >= 0; i--) Remove(i);
            _remaining = 0;
        }

        public void Configure(int tier, int count)
        {
            Clear();
            Tier = tier;
            var half = ActiveRim;
            var rim = new Vector2[half.Length * 2 - 1];
            for (int i = 0; i < half.Length; i++)
            {
                rim[i] = World(half[i]);
                rim[rim.Length - 1 - i] = World(new Vector2(480 - half[i].x, half[i].y));
            }
            _rim.points = rim;

            int columns = tier == 0 ? 1 : tier == 1 ? 2 : 3;
            for (int i = 0; i < count; i++)
            {
                int row = i / columns;
                int rowCount = Mathf.Min(columns, count - row * columns);
                float x = 240 + (i % columns - (rowCount - 1) * .5f) * 82;
                Spawn(new Vector2(x, Floor(x) - 57 - row * 96));
            }
        }

        public void Drop()
        {
            float spread = Tier == 0 ? 4 : Tier == 1 ? 35 : 65;
            float x = 240 + UnityEngine.Random.Range(-spread, spread);
            float drift = Tier == 0 ? 0 : UnityEngine.Random.Range(-.35f, .35f);
            Spawn(new Vector2(x, 187), new Vector2(drift, -1.1f));
        }

        void Spawn(Vector2 pixelPosition, Vector2 velocity = default)
        {
            var obj = CreateObject("Basket egg");
            obj.transform.position = World(pixelPosition);
            var body = obj.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            if (Tier == 0) body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.linearDamping = .22f;
            body.angularDamping = 1.55f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = obj.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(EggWidth, EggHeight) / PixelsPerUnit;
            collider.sharedMaterial = _shell;
            body.linearVelocity = velocity;
            _eggs.Add(body);
        }

        public void Remove(int index)
        {
            var body = _eggs[index];
            if (body == _pinned) _pinned = null;
            body.simulated = false;
            _eggs.RemoveAt(index);
            UnityEngine.Object.Destroy(body.gameObject);
        }

        public bool IsPinned(int index) => _pinned != null && _eggs[index] == _pinned;

        public void TogglePin(int index)
        {
            var body = _eggs[index];
            bool wasPinned = body == _pinned;
            if (_pinned != null) _pinned.bodyType = RigidbodyType2D.Dynamic;
            _pinned = wasPinned ? null : body;
            if (_pinned == null) return;
            _pinned.linearVelocity = Vector2.zero;
            _pinned.angularVelocity = 0;
            _pinned.bodyType = RigidbodyType2D.Kinematic;
        }

        public void Hold(int index)
        {
            if (IsPinned(index)) TogglePin(index);
            _eggs[index].simulated = false;
        }

        public void Release(int index, Vector2 position)
        {
            var body = _eggs[index];
            float margin = ActiveRim[0].x + EggWidth / 2 + 3;
            float x = Mathf.Clamp(position.x, margin, 480 - margin);
            var releasePosition = World(new Vector2(x, Mathf.Clamp(position.y, 163, Floor(x) - 54)));
            // Re-enable the body before setting its pose. Otherwise Unity can restore its old transform.
            body.simulated = true;
            body.position = releasePosition;
            body.rotation = 0;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0;
            body.WakeUp();
        }

        float Floor(float x)
        {
            x = Mathf.Min(x, 480 - x);
            var half = ActiveRim;
            for (int i = 2; i < half.Length; i++)
            {
                Vector2 a = half[i - 1], b = half[i];
                if (x <= b.x) return Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x, b.x, x));
            }
            return half[half.Length - 1].y;
        }

        public void Bump(int index)
        {
            var body = _eggs[index];
            if (body == _pinned) TogglePin(index);
            body.AddForce(Vector2.up * .9f, ForceMode2D.Impulse);
            body.AddTorque(.12f, ForceMode2D.Impulse);
        }

        public void Update(float delta, bool active, bool dragging)
        {
            Sensor next = null;
            if (active) next = GravitySensor.current != null ? (Sensor)GravitySensor.current : Accelerometer.current;
            if (_activeSensor != next)
            {
                StopSensor();
                _activeSensor = next;
                if (next != null && !next.enabled)
                {
                    InputSystem.EnableDevice(next);
                    _enabledSensor = true;
                }
            }
            // Keep the intended target steady while the player lines up a merge or delivery.
            if (!active || dragging) return;

            Vector3 tilt = _activeSensor switch
            {
                GravitySensor sensor => sensor.gravity.ReadValue(),
                Accelerometer sensor => sensor.acceleration.ReadValue(),
                _ => Vector3.zero
            };
            // Limit tilt so the basket continues to catch eggs even when a device lies flat.
            Vector2 target = new Vector2(Mathf.Clamp(tilt.x, -.75f, .75f), Mathf.Min(-.58f, tilt.y)).normalized * 10.5f;
            _gravity = Vector2.Lerp(_gravity, target, 1 - Mathf.Exp(-delta * 8));
            _remaining = Mathf.Min(_remaining + delta, .1f);
            while (_remaining >= Step)
            {
                foreach (var egg in _eggs)
                    if (egg.simulated) egg.AddForce(egg.mass * _gravity);
                _physics.Simulate(Step);
                _remaining -= Step;
            }
        }

        void StopSensor()
        {
            if (_enabledSensor && _activeSensor != null && _activeSensor.added)
                InputSystem.DisableDevice(_activeSensor);
            _activeSensor = null;
            _enabledSensor = false;
        }

        public void Dispose()
        {
            StopSensor();
            Clear();
            UnityEngine.Object.Destroy(_shell);
            if (_scene.IsValid() && _scene.isLoaded) SceneManager.UnloadSceneAsync(_scene);
        }
    }
}

