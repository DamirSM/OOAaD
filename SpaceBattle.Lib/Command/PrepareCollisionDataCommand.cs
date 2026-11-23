using System.Text.Json;

namespace SpaceBattle.Lib.Command;

public class PrepareCollisionDataCommand : ICommand
{
    internal static Dictionary<string, IReadOnlyList<Circle>> DefaultShapes() => new()
    {
        ["Ship"] = new Circle[] { new(new Vector(0, 0), 1.5), new(new Vector(1, 0), 0.8), new(new Vector(-1, 0), 0.8) },
        ["Torpedo"] = new Circle[] { new(new Vector(0, 0), 0.5) }
    };

    public void Execute()
    {
        var data = DefaultShapes().Select(pair => new
        {
            Type = pair.Key,
            LocalCircles = pair.Value.Select(circle => new { Center = circle.Center.Coordinates, circle.Radius })
        });
        File.WriteAllText("collision_data.json", JsonSerializer.Serialize(data));
    }
}
