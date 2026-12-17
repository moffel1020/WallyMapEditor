using System;
using System.Numerics;
using WallyMapSpinzor2;
using Raylib_cs;

namespace WallyMapEditor;

public sealed class RaylibCanvas : ICanvas
{
    public BucketPriorityQueue<(object?, Action)> DrawingQueue { get; } = new(Enum.GetValues<DrawPriorityEnum>().Length);
    public AssetLoader Loader { get; }
    public RaylibAnimator Animator { get; }
    public Matrix4x4 CameraMatrix { get; set; } = Matrix4x4.Identity;

    public RaylibCanvas(AssetLoader loader)
    {
        Loader = loader;
        Animator = new(this, Loader);
    }

    public void ClearTextureCache()
    {
        Loader.ClearCache();
        Animator.ClearCache();
    }

    public void DrawCircle(double x, double y, double radius, WmsColor color, WmsTransform trans, DrawPriorityEnum priority, object? caller)
    {
        // FIXME: doesn't account for transformations affecting radius (could be turned into an ellipse)
        (x, y) = trans * (x, y);

        DrawingQueue.Push((caller, () =>
        {
            Rl.DrawCircleV(new((float)x, (float)y), (float)radius, WmeUtils.WmsColorToRlColor(color));
        }
        ), (int)priority);
    }

    public void DrawLine(double x1, double y1, double x2, double y2, WmsColor color, WmsTransform trans, DrawPriorityEnum priority, object? caller)
    {
        (x1, y1) = trans * (x1, y1);
        (x2, y2) = trans * (x2, y2);

        DrawingQueue.Push((caller, () =>
        {
            Rl.DrawLineV(new((float)x1, (float)y1), new((float)x2, (float)y2), WmeUtils.WmsColorToRlColor(color));
        }
        ), (int)priority);
    }

    public void DrawLineMultiColor(double x1, double y1, double x2, double y2, WmsColor[] colors, WmsTransform trans, DrawPriorityEnum priority, object? caller)
    {
        if (!Matrix4x4.Invert(CameraMatrix, out Matrix4x4 invertedMat))
            throw new ArgumentException("Camera transform is not invertible");
        WmsTransform cam = WmeUtils.Matrix4x4ToTransform(CameraMatrix);
        WmsTransform inv = WmeUtils.Matrix4x4ToTransform(invertedMat);

        (x1, y1) = cam * trans * (x1, y1);
        (x2, y2) = cam * trans * (x2, y2);
        if (x1 > x2)
        {
            (x1, x2) = (x2, x1);
            (y1, y2) = (y2, y1);
        }
        double center = (colors.Length - 1) / 2.0;
        float baseOffset = Rlgl.GetLineWidth();
        (double offX, double offY) = (y1 - y2, x2 - x1);
        (offX, offY) = BrawlhallaMath.Normalize(offX, offY);
        for (int i = 0; i < colors.Length; ++i)
        {
            double mult = baseOffset * (i - center);
            DrawLine(x1 + offX * mult, y1 + offY * mult, x2 + offX * mult, y2 + offY * mult, colors[i], inv, priority, caller);
        }
    }

    public void DrawRect(double x, double y, double w, double h, bool filled, WmsColor color, WmsTransform trans, DrawPriorityEnum priority, object? caller)
    {
        DrawingQueue.Push((caller, () =>
        {
            if (filled)
            {
                DrawRectWithTransform(x, y, w, h, trans, color);
            }
            else
            {
                DrawLine(x, y, x + w, y, color, trans, priority, caller);
                DrawLine(x + w, y, x + w, y + h, color, trans, priority, caller);
                DrawLine(x + w, y + h, x, y + h, color, trans, priority, caller);
                DrawLine(x, y + h, x, y, color, trans, priority, caller);
            }
        }
        ), (int)priority);
    }

    public void DrawBoxCapsule(double x, double y, double w, double h, WmsColor color, WmsTransform trans, DrawPriorityEnum priority, object? caller)
    {
        double r = Math.Min(w, h) / 2;
        double cx1 = x + r;
        double cy1 = y + r;
        double cx2 = x + w - r;
        double cy2 = y + h - r;
        // uses the fact that the two centers equal either vertically or horizontally
        double dirX = w < h ? 0 : 1;
        double dirY = w < h ? 1 : 0;

        const int SEGMENTS = 36;
        const int POINT_COUNT = 2 * (SEGMENTS + 1);

        (double x, double y)[] points = new (double, double)[POINT_COUNT];
        // semicircle around c2
        for (int i = 0; i <= SEGMENTS; ++i)
        {
            double θ = Math.PI * i / SEGMENTS - Math.PI / 2;
            (double Sin, double Cos) = Math.SinCos(θ);
            points[i] = trans * (
                cx2 + r * (dirX * Cos - dirY * Sin),
                cy2 + r * (dirY * Cos + dirX * Sin)
            );
        }
        // semicircle around c1
        for (int i = 0; i <= SEGMENTS; ++i)
        {
            double θ = Math.PI * i / SEGMENTS + Math.PI / 2;
            (double Sin, double Cos) = Math.SinCos(θ);
            points[SEGMENTS + 1 + i] = trans * (
                cx1 + r * (dirX * Cos - dirY * Sin),
                cy1 + r * (dirY * Cos + dirX * Sin)
            );
        }

        (double centerX, double centerY) = trans * (x + w / 2, y + h / 2);

        // ensure counterclockwise order. TODO: check just determinant?
        if (WmeUtils.IsPolygonClockwise(points))
        {
            Array.Reverse(points);
        }

        DrawingQueue.Push((caller, () =>
        {
            Rlgl.Begin(DrawMode.Triangles);
            Rlgl.Color4ub(color.R, color.G, color.B, color.A);
            for (int i = 0; i < POINT_COUNT; i++)
            {
                int next = (i + 1) % POINT_COUNT;

                Rlgl.Vertex2f((float)centerX, (float)centerY);
                Rlgl.Vertex2f((float)points[i].x, (float)points[i].y);
                Rlgl.Vertex2f((float)points[next].x, (float)points[next].y);
            }
            Rlgl.End();
        }
        ), (int)priority);
    }

    public void DrawString(double x, double y, string text, double fontSize, WmsColor color, WmsTransform trans, DrawPriorityEnum priority, object? caller)
    {

    }

    public void DrawTexture(string path, double x, double y, WmsTransform trans, DrawPriorityEnum priority, object? caller)
    {
        Texture2DWrapper texture = Loader.LoadTextureFromPath(path);
        DrawingQueue.Push((caller, () =>
        {
            DrawTextureWithTransform(texture.Texture, x, y, texture.Width, texture.Height, trans * texture.Transform);
        }
        ), (int)priority);
    }

    public void DrawTextureRect(string path, double x, double y, double? w, double? h, WmsTransform trans, DrawPriorityEnum priority, object? caller)
    {
        Texture2DWrapper texture = Loader.LoadTextureFromPath(path);
        w ??= texture.Texture.Width;
        h ??= texture.Texture.Height;
        DrawingQueue.Push((caller, () =>
        {
            DrawTextureWithTransform(texture.Texture, x, y, w.Value, h.Value, trans * texture.Transform);
        }
        ), (int)priority);
    }

    public void DrawAnim(Gfx gfx, string animName, long frame, WmsTransform trans, DrawPriorityEnum priority, object? caller, uint? loopLimit = null)
    {
        Animator.DrawAnim(gfx, animName, frame, trans, priority, caller, loopLimit);
    }

    public uint? GetAnimationFrameCount(Gfx gfx, string animName)
    {
        return Animator.GetAnimationFrameCount(gfx, animName);
    }

    public static void DrawTextureWithTransform(Texture2D texture, double x, double y, double w, double h, WmsTransform trans, float tintR = 1, float tintG = 1, float tintB = 1, float tintA = 1)
    {
        Rl.BeginBlendMode(BlendMode.AlphaPremultiply);
        Rlgl.SetTexture(texture.Id);
        Rlgl.Begin(DrawMode.Quads);
        Rlgl.Color4f(tintR * tintA, tintG * tintA, tintB * tintA, tintA);
        (double xMin, double yMin) = (x, y);
        (double xMax, double yMax) = (x + w, y + h);
        (double, double)[] texCoords = [(0, 0), (0, 1), (1, 1), (1, 0)];
        (double, double)[] points = [trans * (xMin, yMin), trans * (xMin, yMax), trans * (xMax, yMax), trans * (xMax, yMin)];
        // ensure counterclockwise order. TODO: check just determinant?
        if (WmeUtils.IsPolygonClockwise(points))
        {
            Array.Reverse(texCoords);
            Array.Reverse(points);
        }
        for (int i = 0; i < points.Length; ++i)
        {
            Rlgl.TexCoord2f((float)texCoords[i].Item1, (float)texCoords[i].Item2);
            Rlgl.Vertex2f((float)points[i].Item1, (float)points[i].Item2);
        }
        Rlgl.End();
        Rlgl.SetTexture(0);
        Rl.EndBlendMode();
    }

    public static void DrawRectWithTransform(double x, double y, double w, double h, WmsTransform trans, WmsColor color)
    {
        Rlgl.Begin(DrawMode.Quads);
        Rlgl.Color4ub(color.R, color.G, color.B, color.A);
        (double xMin, double yMin) = (x, y);
        (double xMax, double yMax) = (x + w, y + h);
        (double, double)[] points = [trans * (xMin, yMin), trans * (xMin, yMax), trans * (xMax, yMax), trans * (xMax, yMin)];
        // ensure counterclockwise order. TODO: check just determinant?
        if (WmeUtils.IsPolygonClockwise(points))
        {
            Array.Reverse(points);
        }
        for (int i = 0; i < points.Length; ++i)
        {
            Rlgl.Vertex2f((float)points[i].Item1, (float)points[i].Item2);
        }
        Rlgl.End();
    }

    public void FinalizeDraw()
    {
        Loader.Upload();

        while (DrawingQueue.Count > 0)
        {
            (_, Action drawAction) = DrawingQueue.PopMin();
            drawAction();
        }
    }
}