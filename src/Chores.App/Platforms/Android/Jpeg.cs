using Android.Graphics;
using Android.Media;

namespace Chores.App;

/// <summary>Makes camera photos small enough to send and load quickly.</summary>
internal static class Jpeg
{
    private const int MaxSide = 1600;
    private const int Quality = 80;

    /// <summary>Shrinks a photo and turns it upright. Slow, so never call it on the UI thread.</summary>
    public static byte[] Shrink(System.IO.Stream picture)
    {
        using var original = new MemoryStream();
        picture.CopyTo(original);
        var bytes = original.ToArray();

        // Decode at a reduced size, because a full-size photo can use over 100 MB of memory.
        var options = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeByteArray(bytes, 0, bytes.Length, options);
        var longest = Math.Max(options.OutWidth, options.OutHeight);
        options.InSampleSize = 1;
        while (longest / (options.InSampleSize * 2) >= MaxSide)
        {
            options.InSampleSize *= 2;
        }

        options.InJustDecodeBounds = false;
        using var decoded = BitmapFactory.DecodeByteArray(bytes, 0, bytes.Length, options)
            ?? throw new InvalidDataException("The camera returned something that isn't a picture.");

        var scale = Math.Min(1f, (float)MaxSide / Math.Max(decoded.Width, decoded.Height));
        using var matrix = new Matrix();
        matrix.PostScale(scale, scale);
        matrix.PostRotate(Rotation(bytes));
        using var upright = Bitmap.CreateBitmap(decoded, 0, 0, decoded.Width, decoded.Height, matrix, true);

        using var result = new MemoryStream();
        upright.Compress(Bitmap.CompressFormat.Jpeg!, Quality, result);
        return result.ToArray();
    }

    private static float Rotation(byte[] jpeg)
    {
        using var stream = new MemoryStream(jpeg);
        using var exif = new ExifInterface(stream);
        return exif.GetAttributeInt(ExifInterface.TagOrientation, 1) switch
        {
            3 => 180,
            6 => 90,
            8 => 270,
            _ => 0,
        };
    }
}
