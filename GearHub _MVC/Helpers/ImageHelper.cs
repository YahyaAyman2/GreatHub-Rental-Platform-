namespace GearHub.Helpers
{
    // Image upload code used by both equipment images and profile photos,
    // so it is written once instead of twice.
    public static class ImageHelper
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxBytes = 2 * 1024 * 1024; // 2 MB

        // Returns an error message, or null when the file is fine (or no file was chosen).
        public static string? Validate(IFormFile? file)
        {
            if (file == null)
                return null;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return "Only JPG, PNG or WEBP images are allowed.";

            if (file.Length > MaxBytes)
                return "The image must be 2 MB or smaller.";

            return null;
        }

        // Saves the file in wwwroot/<folder> with a random name and returns its web path,
        // e.g. "/uploads/profiles/3f2a....png". A random name (Guid) means two files
        // called "photo.jpg" never overwrite each other.
        public static async Task<string> SaveAsync(IFormFile file, string webRootPath, string folder)
        {
            var targetFolder = Path.Combine(webRootPath, folder.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(targetFolder); // does nothing if it already exists

            var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();

            using (var stream = new FileStream(Path.Combine(targetFolder, fileName), FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return "/" + folder + "/" + fileName;
        }

        // Deletes a file we saved earlier. Only touches files inside /uploads/.
        public static void Delete(string? webPath, string webRootPath)
        {
            if (string.IsNullOrEmpty(webPath) || !webPath.StartsWith("/uploads/"))
                return;

            var fullPath = Path.Combine(webRootPath, webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
    }
}
