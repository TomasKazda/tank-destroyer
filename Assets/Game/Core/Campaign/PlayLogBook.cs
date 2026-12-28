using System;
using System.IO;
using System.Text;

namespace TankDestroyer.Core
{
    /// <summary>
    /// Plain record of one test session for whoever watches the player: times, roles, hits and results.
    /// Nothing about the person or the computer. It stays in the folder of the game.
    /// </summary>
    public sealed class PlayLogBook
    {
        readonly TextTable _texts;
        readonly float[] _inRole = new float[Enum.GetValues(typeof(CrewRole)).Length];
        CrewRole _role;
        float _since;
        int _switches;

        public PlayLogBook(TextTable texts) => _texts = texts;

        public string Line(float seconds, string text) => $"[{(int)seconds / 60:00}:{(int)seconds % 60:00}] {text}";

        public void StartMission(float now, CrewRole role)
        {
            Array.Clear(_inRole, 0, _inRole.Length);
            _switches = 0;
            _role = role;
            _since = now;
        }

        public void SwitchRole(float now, CrewRole role)
        {
            if (role == _role) return;
            _inRole[(int)_role] += now - _since;
            _role = role;
            _since = now;
            _switches++;
        }

        public string RolesUntil(float now)
        {
            string Time(CrewRole role)
            {
                var seconds = (int)(_inRole[(int)role] + (role == _role ? now - _since : 0));
                return $"{seconds / 60}:{seconds % 60:00}";
            }
            var total = 0f;
            var most = 0f;
            for (var role = CrewRole.Driver; role <= CrewRole.Navigator; role++)
            {
                var seconds = _inRole[(int)role] + (role == _role ? now - _since : 0);
                total += seconds;
                most = Math.Max(most, seconds);
            }
            return _texts.Get("log.roles", Time(CrewRole.Driver), Time(CrewRole.Gunner), Time(CrewRole.Navigator), _switches, total > 0 ? (int)Math.Round(100 * most / total) : 0);
        }

        /// <returns>False when the file cannot be written; the game goes on without the record.</returns>
        public static bool TryAppend(string path, string line)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        }
    }
}
