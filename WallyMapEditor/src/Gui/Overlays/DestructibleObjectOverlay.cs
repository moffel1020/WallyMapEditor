using WallyMapSpinzor2;

namespace WallyMapEditor;

public sealed class DestructibleObjectOverlay(DestructibleObject dob) : IOverlay
{
    public DragCircle Position { get; set; } = new(dob.X, dob.Y);

    public void Draw(EditorLevel level, OverlayData data)
    {
        Position.Color = data.OverlayConfig.ColorDestructibleObjectPosition;
        Position.UsingColor = data.OverlayConfig.UsingColorDestructibleObjectPosition;

        Position.Draw(data);
    }

    public bool Update(EditorLevel level, OverlayData data)
    {
        Position.Radius = data.OverlayConfig.RadiusDestructibleObjectPosition;

        (Position.X, Position.Y) = (dob.X, dob.Y);
        Position.Update(level.Camera, data, true);

        if (Position.Dragging)
        {
            level.CommandHistory.Add(new PropChangeCommand<double, double>(
                (val1, val2) => (dob.X, dob.Y) = (val1, val2),
                dob.X, dob.Y,
                Position.X, Position.Y
            ));
        }

        return Position.Dragging;
    }
}