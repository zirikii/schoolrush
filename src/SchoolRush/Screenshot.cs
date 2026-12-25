using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SchoolRush;

public static class Screenshot
{
    /// <summary>Saves what has been drawn this frame as a PNG, and returns its pixels.</summary>
    public static Color[] Save(GraphicsDevice device, string path)
    {
        var w = device.PresentationParameters.BackBufferWidth;
        var h = device.PresentationParameters.BackBufferHeight;
        var data = new Color[w * h];
        device.GetBackBufferData(data);
        for (var i = 0; i < data.Length; i++) data[i].A = byte.MaxValue;
        using var texture = new Texture2D(device, w, h);
        texture.SetData(data);
        using var file = File.Create(path);
        texture.SaveAsPng(file, w, h);
        return data;
    }
}
