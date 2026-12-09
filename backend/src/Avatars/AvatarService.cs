using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using Exceptions;
using Data;

namespace Avatars;

public interface IAvatarService
{
    Task<AvatarResponse> Upload(int userId, Stream body, long? contentLength);
    Task Remove(int userId);
    Task<byte[]> Get(int userId);
}

public class AvatarService(AppDbContext db) : IAvatarService
{
    public const long MaxUploadBytes = 5 * 1024 * 1024;
    private const int Size = 256;
    // Checked from the header before decoding, so a small file cannot claim a huge canvas.
    private const long MaxPixels = 50_000_000;

    // Only these decoders are registered, so SVG, GIF and anything else is an unknown format.
    private static readonly Configuration Formats = new(
        new JpegConfigurationModule(),
        new PngConfigurationModule(),
        new WebpConfigurationModule());

    private static readonly DecoderOptions DecoderOptions = new() { Configuration = Formats };

    // ImageSharp 3.1 can hang or over-allocate on metadata in PNG text chunks; JPEG and WebP keep it for AutoOrient.
    private static readonly DecoderOptions PngDecoderOptions = new() { Configuration = Formats, SkipMetadata = true };

    private static readonly WebpEncoder Encoder = new() { SkipMetadata = true };

    public async Task<AvatarResponse> Upload(int userId, Stream body, long? contentLength)
    {
        if (contentLength > MaxUploadBytes)
            throw new BadRequestException("The photo is larger than 5 MB");

        using var upload = new MemoryStream();
        await body.CopyToAsync(upload);
        if (upload.Length == 0)
            throw new BadRequestException("No photo was uploaded");

        var image = Process(upload);

        var avatar = await db.Avatars.FirstOrDefaultAsync(a => a.UserId == userId);
        var now = DateTime.UtcNow;
        if (avatar is null)
        {
            db.Avatars.Add(new Avatar { UserId = userId, Image = image, UpdatedAt = now });
        }
        else
        {
            avatar.Image = image;
            avatar.UpdatedAt = now;
        }
        await db.SaveChangesAsync();

        return new AvatarResponse { AvatarUrl = AvatarMapper.ToUrl(userId, now)! };
    }

    public async Task Remove(int userId)
    {
        await db.Avatars.Where(a => a.UserId == userId).ExecuteDeleteAsync();
    }

    public async Task<byte[]> Get(int userId)
    {
        return await db.Avatars
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .Select(a => a.Image)
            .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Avatar not found");
    }

    private static byte[] Process(MemoryStream upload)
    {
        try
        {
            upload.Position = 0;
            var options = Image.DetectFormat(DecoderOptions, upload) is PngFormat
                ? PngDecoderOptions
                : DecoderOptions;

            upload.Position = 0;
            var info = Image.Identify(options, upload);
            if ((long)info.Width * info.Height > MaxPixels)
                throw new BadRequestException("The photo has too many pixels");
            if (info.FrameMetadataCollection.Count > 1)
                throw new BadRequestException("Animated images are not allowed");

            upload.Position = 0;
            using var image = Image.Load<Rgba32>(options, upload);
            image.Mutate(x => x
                .AutoOrient()
                .Resize(new ResizeOptions { Size = new Size(Size, Size), Mode = ResizeMode.Crop }));

            using var output = new MemoryStream();
            image.Save(output, Encoder);
            return output.ToArray();
        }
        catch (ImageFormatException)
        {
            throw new BadRequestException("The photo must be a JPEG, PNG or WebP image");
        }
    }
}
