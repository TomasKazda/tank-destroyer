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
            SettingsFile.Changed += OnSettings;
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
            SettingsFile.Changed -= OnSettings;
        }

        TextTable Texts { get; set; }

        void OnScene(Scene scene, LoadSceneMode mode)
        {
            var screens = FindAnyObjectByType<BaseScreens>();
            _station = FindAnyObjectByType<CrewStation>();
            if (Texts == null && (screens ? screens.Texts : _station ? _station.Texts : null) != null) Texts = Languages.Czech;
            if (Texts == null) return;
            _book ??= new PlayLogBook(Texts);
            if (!_station)
            {
                Write(Texts.Get("log.base"));
                return;
            }

            _book.StartMission(Time.time, _station.Role);
            Write(GameSession.Lesson ? Texts.Get("log.lesson", Texts.Get(GameSession.Lesson.TextKey + ".title")) : GameSession.Mission ? Texts.Get("log.mission", Texts.Get(GameSession.Mission.TextKey + ".title"), Texts.Get("difficulty." + GameSession.Difficulty.ToString().ToLowerInvariant()).ToLowerInvariant()) + ", " + Build(GameSession.Campaign.Garage) : Texts.Get("log.range"));
            _health = _station.GetComponent<VehicleHealth>();
            if (GameSession.Lesson && FindAnyObjectByType<LessonDirector>() is { } lesson)
            {
                lesson.StepBegan += step => Write(Texts.Get("log.lesson.step", step.Key, Texts.Get($"{lesson.Lesson.TextKey}.{step.Key}")));
                lesson.GivenUp += () => Write(Texts.Get("log.lesson.given_up"));
            }
            _station.GetComponent<Hud>().Tips.Given += key => Write(Texts.Get("log.tip", Texts.Get(key)));
            _station.RoleChanged += OnRole;
            _station.Announced += said => Write(Languages.InCzech(said)); // they die with the scene, nothing to unsubscribe
            _health.WasHit += OnHit;
            BattleRegistry.Active.TargetKnockedOut += OnKnockOut;
        }

        void Update()
        {
            if (GameSession.Campaign == _campaign) return;
            _campaign = GameSession.Campaign;
            if (_campaign == null) return;
            Write(Texts.Get(GameSession.Loaded ? "log.loaded" : "log.new_game"));
            _campaign.Traded += (item, price) => Write(Texts.Get(price < 0 ? "log.sold" : "log.bought", Name(item), Mathf.Abs(price), _campaign.Money));
            _campaign.Paid += (what, amount) => Write(Texts.Get("log.paid." + what, Mathf.Abs(amount)));
        }

        /// <summary>"stupeň 2, ocel, čelo 170 mm, výcvik 1 2 1"</summary>
        string Build(Garage garage)
        {
            var build = garage.Build;
            var text = $"{Texts.Get("workshop.level", garage.Level).ToLowerInvariant()}, {Texts.Get("material." + build.Material.ToString().ToLowerInvariant())}";
            for (var i = 0; i < CombatRules.Zones; i++)
            {
                var zone = Texts.Get("zone." + ((ArmorZone)i).ToString().ToLowerInvariant());
                if (build.Thickness[i] > 1) text += $", {zone} {build.Thickness[i]}";
                if (build.Era[i]) text += $", ERA {zone}";
                if (build.Slats[i]) text += $", {Texts.Get("workshop.slats").ToLowerInvariant()} {zone}";
            }
            if (build.Aps) text += ", APS";
            if (build.Camouflage) text += $", {Texts.Get("item.camouflage").ToLowerInvariant()}";
            return $"{text}, {Texts.Get("log.training", garage.Data.Training[0], garage.Data.Training[1], garage.Data.Training[2])}";
        }

        string Name(Item item) => item.Kind switch
        {
            ItemKind.Material => Texts.Get("material." + ((ArmorMaterial)item.Index).ToString().ToLowerInvariant()),
            ItemKind.Thickness => Texts.Get("log.thickness", Texts.Get("zone." + ((ArmorZone)item.Index).ToString().ToLowerInvariant())),
            ItemKind.Era or ItemKind.Slats => Texts.Get("item." + item.Kind.ToString().ToLowerInvariant(), Texts.Get("zone." + ((ArmorZone)item.Index).ToString().ToLowerInvariant())),
            ItemKind.Training => Texts.Get("item.training", Texts.Get("role." + ((CrewRole)item.Index).ToString().ToLowerInvariant()), _campaign.Garage.Data.Training[item.Index]),
            ItemKind.Level => Texts.Get("item.level", _campaign.Garage.Level),
            _ => Texts.Get("item." + item.Kind.ToString().ToLowerInvariant())
        };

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

        void OnSettings()
        {
            if (Texts == null) return;
            var s = SettingsFile.Current;
            string On(bool on) => Texts.Get(on ? "settings.on" : "settings.off").ToLowerInvariant();
            Write(Texts.Get("log.settings", s.LookSpeed * 100, s.AimSpeed * 100, Controls.ChangedCount, On(s.Tips), On(s.Tooltips), On(s.SlowHints)));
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
