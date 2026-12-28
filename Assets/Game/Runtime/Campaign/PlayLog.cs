using System;
using System.IO;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TankDestroyer.Game
{
    /// <summary>Listens to the game and writes the record of the session next to the game, folder Zaznamy. Not in the editor.</summary>
    public sealed class PlayLog : MonoBehaviour
    {
        string _path;
        PlayLogBook _book;
        CrewStation _station;
        VehicleHealth _health;
        CampaignState _campaign;
        bool _broken;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-benchmark") >= 0) return;
            DontDestroyOnLoad(new GameObject("PlayLog").AddComponent<PlayLog>().gameObject);
        }

        void Awake()
        {
            _path = Path.Combine(Application.dataPath, "..", "Zaznamy", $"zaznam-{DateTime.Now:yyyy-MM-dd-HHmmss}.txt");
            SceneManager.sceneLoaded += OnScene;
            GameSession.MissionFinished += OnFinished;
        }

        /// <summary>Somebody who gives up in the middle is the most interesting record of all.</summary>
        void OnApplicationQuit()
        {
            if (Texts == null) return;
            if (_station) Write(_book.RolesUntil(Time.time));
            Write(Texts.Get("log.quit"));
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnScene;
            GameSession.MissionFinished -= OnFinished;
        }

        TextTable Texts { get; set; }

        void OnScene(Scene scene, LoadSceneMode mode)
        {
            var screens = FindAnyObjectByType<BaseScreens>();
            _station = FindAnyObjectByType<CrewStation>();
            Texts ??= screens ? screens.Texts : _station ? _station.Texts : null;
            if (Texts == null) return;
            _book ??= new PlayLogBook(Texts);
            if (!_station)
            {
                Write(Texts.Get("log.base"));
                return;
            }

            _book.StartMission(Time.time, _station.Role);
            Write(GameSession.Mission ? Texts.Get("log.mission", Texts.Get(GameSession.Mission.TextKey + ".title")) : Texts.Get("log.range"));
            _health = _station.GetComponent<VehicleHealth>();
            _station.RoleChanged += OnRole;
            _station.Announced += Write; // they die with the scene, nothing to unsubscribe
            _health.WasHit += OnHit;
            BattleRegistry.Active.TargetKnockedOut += OnKnockOut;
        }

        void Update()
        {
            if (GameSession.Campaign == _campaign) return;
            _campaign = GameSession.Campaign;
            if (_campaign == null) return;
            Write(Texts.Get("log.new_game"));
            _campaign.Paid += (what, amount) => Write(Texts.Get("log.paid." + what, amount));
        }

        void OnRole(CrewRole from, CrewRole to)
        {
            _book.SwitchRole(Time.time, to);
            var name = Texts.Get("role." + to.ToString().ToLowerInvariant());
            Write(to == CrewRole.Navigator ? $"{name}, {Texts.Get(_station.OnMap ? "log.map" : "log.periscope")}" : name);
        }

        void OnHit(HitReport hit)
        {
            if (hit.Ammo != AmmoType.MachineGun) Write(Texts.Get("log.hit", HitText.Own(hit, _health.Parts, Texts)));
        }

        void OnKnockOut(IBattleTarget target) => Write(Texts.Get("target.out"));

        void OnFinished(MissionResult result)
        {
            Write(Texts.Get("log.end", Texts.Get("mission.end." + result.End.ToString().ToLowerInvariant()), result.Knocked, result.Enemies, result.Hits, result.Shots));
            Write(_book.RolesUntil(Time.time));
        }

        void Write(string text)
        {
            if (_broken) return;
            _broken = !PlayLogBook.TryAppend(_path, _book.Line(Time.realtimeSinceStartup, text));
        }
    }
}
