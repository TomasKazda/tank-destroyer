using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TankDestroyer.Core;
using TankDestroyer.Game;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace TankDestroyer.Trailer
{
    /// <summary>
    /// Films one shot of the trailer in the running game: opens the scene, lets the shot set the stage and records what follows.
    /// The recorder makes the game wait for every frame, so the picture is smooth however long a frame takes.
    /// </summary>
    public sealed class Film
    {
        public const int Fps = 60;
        const string Result = "Temp/trailer.txt", Data = "Assets/Game/Data/";

        readonly Shot _shot;
        CinemachineCamera _camera;
        RecorderController _recorder;

        public CrewStation Station { get; private set; }
        public TankChassis Tank { get; private set; }
        public TankTurret Turret { get; private set; }
        public VehicleHealth Health { get; private set; }
        public CameraRig Rig { get; private set; }
        public MissionDirector Director { get; private set; }
        /// <summary>The trailer's own camera, in charge unless the shot shows the player's view.</summary>
        public Transform Camera => _camera.transform;
        /// <summary>Seconds of the recording.</summary>
        public float Now { get; private set; }

        Film(Shot shot) => _shot = shot;

        /// <summary>Call in Play Mode. The outcome is written to Temp/trailer.txt.</summary>
        public static string Shoot(string id)
        {
            File.Delete(Result);
            if (!Shots.All.TryGetValue(id, out var shot)) return $"no shot {id}";
            var film = new Film(shot);
            // Scripts of the editor cannot be components, so the camera of the shot carries the coroutine.
            film._camera = new GameObject("TrailerCamera").AddComponent<CinemachineCamera>();
            Object.DontDestroyOnLoad(film._camera.gameObject);
            film._camera.StartCoroutine(film.Guard(film.Run(id)));
            return "started";
        }

        /// <summary>Steps through nested routines by hand, so that an exception ends the shot with a message.</summary>
        IEnumerator Guard(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            while (stack.Count > 0)
            {
                object current;
                try
                {
                    if (!stack.Peek().MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }
                    current = stack.Peek().Current;
                }
                catch (Exception e)
                {
                    if (_recorder != null && _recorder.IsRecording()) _recorder.StopRecording();
                    GiveControlsBack();
                    File.WriteAllText(Result, "FAILED " + e);
                    yield break;
                }
                if (current is IEnumerator inner) stack.Push(inner);
                else yield return current;
            }
        }

        IEnumerator Run(string id)
        {
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            TakeControls();
            EditorUtility.audioMasterMute = false;
            SaveFile.Folder = null; // the progress in the editor stays as it is
            SettingsFile.Current.Language = Language.English;
            Languages.Apply();
            PictureQuality.Use(Quality.Full);
            GameSession.Reset();
            Random.InitState(_shot.Seed);

            yield return Open();
            _camera.Lens.FarClipPlane = 2500;
            _camera.Lens.NearClipPlane = .1f;
            _camera.Lens.FieldOfView = 40;
            _camera.Priority = _shot.PlayerView ? -1 : 100;
            if (_shot.Setup != null) yield return _shot.Setup(this);
            if (!_shot.PlayerView)
                foreach (var canvas in Object.FindObjectsByType<Canvas>()) canvas.enabled = false;

            _recorder = Recorder(id);
            _recorder.PrepareRecording();
            if (!_recorder.StartRecording()) throw new InvalidOperationException("the recorder did not start");
            var action = _shot.Action(this);
            var from = Time.time;
            var alive = true;
            for (var frame = 0; frame < _shot.Seconds * Fps; frame++)
            {
                Now = Time.time - from;
                if (alive) alive = action.MoveNext();
                yield return null;
            }
            _recorder.StopRecording();
            GiveControlsBack();
            yield return null;
            var failed = _shot.Check?.Invoke(this);
            File.WriteAllText(Result, failed == null ? "OK" : "FAILED " + failed);
        }

        readonly List<InputDevice> _real = new(), _ours = new();

        /// <summary>The real mouse lies somewhere over the picture and would open notes there.</summary>
        void TakeControls()
        {
            foreach (var device in InputSystem.devices)
                if (device is Mouse or Keyboard && device.enabled) _real.Add(device);
            foreach (var device in _real)
            {
                // A disabled mouse keeps its last position, and the map would take that one when it is farther from the corner.
                if (device is Mouse mouse) InputState.Change(mouse.position, Vector2.zero);
                InputSystem.DisableDevice(device);
            }
            _ours.Add(InputSystem.AddDevice<Keyboard>());
            _ours.Add(InputSystem.AddDevice<Mouse>());
            foreach (var device in _ours) device.MakeCurrent();
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(960, 540) });
        }

        void GiveControlsBack()
        {
            foreach (var device in _ours) InputSystem.RemoveDevice(device);
            foreach (var device in _real) InputSystem.EnableDevice(device);
            _ours.Clear();
            _real.Clear();
        }

        IEnumerator Open()
        {
            GameSession.NewGame(Load<EconomyRules>("EconomyRules"), new[] { 30, 8, 8, 1500, 0 }, Load<GarageRules>("GarageRules"), Load<CombatRules>("CombatRules"));
            if (_shot.Mission == null)
            {
                GameSession.OpenMenu();
                for (var i = 0; i < 30; i++) yield return null;
                yield break;
            }
            var old = Object.FindAnyObjectByType<MissionDirector>(); // of the scene the editor had open
            GameSession.StartMission(Load<MissionDefinition>("Missions/" + _shot.Mission));
            while (!Director)
            {
                yield return null;
                if (Object.FindAnyObjectByType<MissionDirector>() is { Mission: not null } director && director != old) Director = director;
            }
            Station = Object.FindAnyObjectByType<CrewStation>();
            Tank = Station.GetComponent<TankChassis>();
            Turret = Station.GetComponent<TankTurret>();
            Health = Station.GetComponent<VehicleHealth>();
            Rig = Station.GetComponent<CameraRig>();
            Station.GetComponent<PauseController>().enabled = false; // the window may lose focus meanwhile
            if (!Tank.Engine.IsOn) Tank.Engine.Toggle();
            yield return Wait(1.5f); // the tank settles on its springs
        }

        static T Load<T>(string name) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{Data}{name}.asset");

        static RecorderController Recorder(string id)
        {
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4, EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom, TargetBitRate = 120
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.CaptureAudio = true;
            movie.OutputFile = Path.GetFullPath("Recordings/" + id);
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.FrameRate = Fps;
            settings.CapFrameRate = false;
            return new RecorderController(settings);
        }

        // --- help for the shots ------------------------------------------------------------

        public static IEnumerator Wait(float seconds)
        {
            for (var until = Time.time + seconds; Time.time < until;) yield return null;
        }

        /// <summary>What the player holds down until the next call.</summary>
        public static void Hold(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));

        /// <summary>Clears the battlefield and leaves the player's tank to the shot, which drives and aims it from now on.</summary>
        public void TakeOver(bool crewStays = false)
        {
            Director.enabled = false; // no more waves and no end of the mission
            foreach (var enemy in Object.FindObjectsByType<EnemyVehicle>()) Object.DestroyImmediate(enemy.gameObject);
            Station.GetComponent<TankCrew>().enabled = crewStays;
            Turret.SpreadFactor = 0; // every take has to hit
        }

        /// <summary>Puts a vehicle on the ground.</summary>
        public static void Put(Component vehicle, float x, float z, float yaw)
        {
            var body = vehicle.GetComponent<Rigidbody>();
            var place = Ground(x, z, body) + Vector3.up * .3f;
            var turn = Quaternion.Euler(0, yaw, 0);
            vehicle.transform.SetPositionAndRotation(place, turn);
            body.position = place;
            body.rotation = turn;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }

        public static Vector3 Ground(float x, float z, Rigidbody ignore = null) =>
            Ballistics.Raycast(new Vector3(x, 100, z), Vector3.down, 300, ignore, out var hit) ? hit.point : new Vector3(x, 0, z);

        /// <summary>An enemy that does only what the shot tells it, unless it is left its own head.</summary>
        public static EnemyVehicle Enemy(string name, float x, float z, float yaw, bool thinks = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}{name}.prefab");
            if (!prefab) throw new FileNotFoundException(name);
            var enemy = Object.Instantiate(prefab, Ground(x, z) + Vector3.up * .3f, Quaternion.Euler(0, yaw, 0)).GetComponent<EnemyVehicle>();
            enemy.Path = Array.Empty<Vector3>();
            enemy.Passive = true;
            enemy.Health.WasHit += hit =>
            {
                // A hit in the ammunition would be a matter of luck, in the trailer it is certain.
                if (hit.Ammo == AmmoType.MachineGun || !enemy.Alive) return;
                enemy.enabled = true;
                typeof(EnemyVehicle).GetField("_exploded", Private).SetValue(enemy, true);
            };
            enemy.enabled = thinks;
            enemy.GetComponent<TankTurret>().SpreadFactor = 0;
            return enemy;
        }

        const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        const string Prefabs = "Assets/Game/Prefabs/";

        /// <summary>One step towards the first of the places, the ones already reached are taken off.</summary>
        public static void Drive(TankChassis vehicle, List<Vector3> way, float throttle = 1)
        {
            while (way.Count > 0 && Vector3.ProjectOnPlane(way[0] - vehicle.transform.position, Vector3.up).magnitude < 12) way.RemoveAt(0);
            if (way.Count == 0)
            {
                vehicle.Input = new DriveInput { Brake = true };
                return;
            }
            var drive = RouteFollower.Steer(vehicle.transform.position, vehicle.transform.forward, vehicle.SpeedKmh, way[0], false, vehicle.TopSpeedKmh);
            drive.Throttle *= throttle;
            vehicle.Input = drive;
        }

        /// <summary>Keeps the gun on a target that may be moving.</summary>
        public static void Aim(TankTurret gun, Vector3 at, Vector3 velocity, bool fire)
        {
            var flight = Vector3.Distance(gun.transform.position, at) / gun.Weapons.MuzzleSpeed;
            gun.Input = new GunInput { AimPoint = at + velocity * flight, FireCannon = fire };
        }

        public void Look(Vector3 from, Vector3 at)
        {
            const float aboveTheGrass = 1.9f;
            from.y = Mathf.Max(from.y, Ground(from.x, from.z).y + aboveTheGrass);
            Camera.position = from;
            Camera.LookAt(at);
        }

        public static IEnumerator Tap(Key key)
        {
            Hold(key);
            yield return null;
            yield return null;
            Hold();
            yield return null;
        }

        public static IEnumerator Click(MouseButton button, Vector2 at)
        {
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = at }.WithButton(button));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = at });
            yield return null;
        }

        /// <summary>One notch of the wheel.</summary>
        public static IEnumerator Scroll(int step)
        {
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(960, 540), scroll = new Vector2(0, step) });
            yield return null;
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(960, 540) });
            yield return Wait(.25f);
        }

        public float FieldOfView { set => _camera.Lens.FieldOfView = value; }
    }

    /// <summary>One shot. Null mission = the base.</summary>
    public sealed class Shot
    {
        public string Mission;
        public float Seconds;
        public int Seed = 1;
        /// <summary>Shows what the player sees, with the controls on the screen.</summary>
        public bool PlayerView;
        public Func<Film, IEnumerator> Setup, Action;
        /// <summary>What went wrong; null = nothing.</summary>
        public Func<Film, string> Check;
    }
}
