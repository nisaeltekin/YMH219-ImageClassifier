namespace ImageClassifier
{
    // Etiketli veri setini okur: her alt klasör bir kategori, içindeki görüntüler o kategorinin örnekleri
    public static class DatasetLoader
    {
        public static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };

        public static bool IsSupportedImage(string path) =>
            SupportedExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

        // Klasördeki tüm görüntüleri (alt klasörler dahil) bulur
        public static List<string> FindImages(string folder)
        {
            if (!Directory.Exists(folder))
            {
                throw new ClassifierException("Klasör bulunamadı:\n" + folder);
            }

            return Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
                .Where(IsSupportedImage)
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Veri setini yükler ve eğitime uygun olup olmadığını kontrol eder
        public static List<ImageData> Load(string datasetFolder, int minImagesPerClass = 5)
        {
            if (!Directory.Exists(datasetFolder))
            {
                throw new ClassifierException("Veri seti klasörü bulunamadı:\n" + datasetFolder);
            }

            List<ImageData> images = new List<ImageData>();
            List<string> tooSmall = new List<string>();

            foreach (string classFolder in Directory.GetDirectories(datasetFolder).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
            {
                string label = Path.GetFileName(classFolder);
                List<string> files = Directory.EnumerateFiles(classFolder)
                    .Where(IsSupportedImage)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (files.Count == 0)
                {
                    continue; // Boş klasörler yok sayılır
                }
                if (files.Count < minImagesPerClass)
                {
                    tooSmall.Add($"{label} ({files.Count} görüntü)");
                    continue;
                }

                images.AddRange(files.Select(f => new ImageData { ImagePath = f, Label = label }));
            }

            int classCount = images.Select(i => i.Label).Distinct().Count();
            if (classCount < 2)
            {
                string extra = tooSmall.Count > 0
                    ? $"\n\nYetersiz örneği olan kategoriler (en az {minImagesPerClass} gerekli): {string.Join(", ", tooSmall)}"
                    : "";
                throw new ClassifierException(
                    "Eğitim için en az 2 kategori gerekir.\n\n" +
                    "Veri seti klasöründe her kategori için ayrı bir alt klasör olmalı " +
                    "(ör. Dataset\\Papatya, Dataset\\Gül) ve içinde görüntüler bulunmalıdır." + extra);
            }

            return images;
        }
    }
}