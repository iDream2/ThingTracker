using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Options;
using ThingTrackerAPILayer.DTOs;
namespace ThingTrackerAPILayer.Services
{
    public class CloudinaryService
    {
        private readonly Cloudinary _cloudinary;

        public CloudinaryService(IOptions<CloudinarySettings> settings)
        {
            var account = new Account(
                settings.Value.CloudName,
                settings.Value.ApiKey,
                settings.Value.ApiSecret
                );

            _cloudinary = new Cloudinary( account );
        }

        public async Task<ImageUploadResult> UploadImage(IFormFile file)
        {
            await using var stream = file.OpenReadStream();

            var uploadParams = new ImageUploadParams
            {

                File = new FileDescription(
                    file.FileName,
                    stream
                    )
            };

            var result = await _cloudinary.UploadAsync(uploadParams);
            return result;
        }

    }
}
