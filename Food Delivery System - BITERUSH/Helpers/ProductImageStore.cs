namespace Food_Delivery_System___BITERUSH.Helpers
{
    // Product pictures on the disk: wwwroot/images/products/<random name>.png / .jpg
    //  - Validate : PNG / JPG only (checks the real file content, not only the name) and max 2 MB
    //  - Save     : writes the file and returns its path, e.g. "/images/products/3f2a....png"
    //  - Delete   : removes a picture file (only files inside /images/products/)
    public class ProductImageStore
    {
        private const long MaxSize = 2 * 1024 * 1024;     // 2 MB
        private const string Folder = "/images/products/";

        // The first bytes of every PNG / JPG file
        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        private static readonly byte[] JpgSignature = { 0xFF, 0xD8, 0xFF };

        private readonly IWebHostEnvironment _environment;

        public ProductImageStore(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        // null = OK, otherwise the error message
        public async Task<string?> ValidateAsync(IFormFile image)
        {
            if (image.Length == 0)
                return "The picture file is empty.";

            if (image.Length > MaxSize)
                return "The picture must be 2 MB or less.";

            string extension = Path.GetExtension(image.FileName).ToLower();
            if (extension != ".png" && extension != ".jpg" && extension != ".jpeg")
                return "The picture must be PNG or JPG.";

            // Read the first bytes: a file renamed to .png that is not really a picture is refused
            byte[] header = new byte[8];
            int read;
            using (var stream = image.OpenReadStream())
            {
                read = await stream.ReadAsync(header, 0, header.Length);
            }

            bool isPng = read >= PngSignature.Length && header.Take(PngSignature.Length).SequenceEqual(PngSignature);
            bool isJpg = read >= JpgSignature.Length && header.Take(JpgSignature.Length).SequenceEqual(JpgSignature);

            if (!isPng && !isJpg)
                return "The file is not a real PNG or JPG picture.";

            // The name must match the content (a JPG named .png is refused too)
            if ((extension == ".png" && !isPng) || (extension != ".png" && !isJpg))
                return "The picture type doesn't match its file name.";

            return null;
        }

        // Call ValidateAsync first
        public async Task<string> SaveAsync(IFormFile image)
        {
            string extension = Path.GetExtension(image.FileName).ToLower() == ".png" ? ".png" : ".jpg";
            string fileName = Guid.NewGuid().ToString("N") + extension;

            string folder = Path.Combine(_environment.WebRootPath, "images", "products");
            Directory.CreateDirectory(folder);

            using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew))
            {
                await image.CopyToAsync(stream);
            }

            return Folder + fileName;
        }

        // Deletes "/images/products/xxx.png". Other paths (e.g. the Home page pictures) are never deleted.
        public void Delete(string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath) || !imagePath.StartsWith(Folder))
                return;

            string fileName = Path.GetFileName(imagePath);       // no "../" tricks
            string fullPath = Path.Combine(_environment.WebRootPath, "images", "products", fileName);

            try
            {
                if (File.Exists(fullPath))
                    File.Delete(fullPath);
            }
            catch (IOException)
            {
                // The file is open somewhere -> leave it, it is not a reason to fail the request
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
