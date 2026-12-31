using System.IO;
using UnityEditor;

/// <summary>Films the shot named in Temp/trailer-request.txt, in Play Mode.</summary>
public static class ShootTrailer
{
    public static string Run()
    {
        if (!EditorApplication.isPlaying) return "not playing";
        return TankDestroyer.Trailer.Film.Shoot(File.ReadAllText("Temp/trailer-request.txt").Trim());
    }
}
