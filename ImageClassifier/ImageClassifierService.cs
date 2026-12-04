using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier
{
    // Eğitilmiş ML.NET modelini yükler ve görüntüler için tahmin (Predict) yapar
    public class ImageClassifierService : IDisposable
    {
        private readonly MLContext _ml = new MLContext();
        private readonly object _lock = new object(); // PredictionEngine aynı anda tek iş parçacığından kullanılmalı
        private PredictionEngine<ImageData, ImagePrediction>? _engine;
        private string[] _classNames = Array.Empty<string>();

        public bool IsLoaded => _engine != null;
        public string? ModelPath { get; private set; }
        public TrainingReport? Report { get; private set; }
        public IReadOnlyList<string> ClassNames => _classNames;

        // Model dosyasını yükler. Hata olursa önceki model kullanılmaya devam eder.
        public void Load(string modelPath)
        {
            if (!File.Exists(modelPath))
            {
                throw new ClassifierException("Model dosyası bulunamadı:\n" + modelPath);
            }

            PredictionEngine<ImageData, ImagePrediction> engine;
            string[] classNames;
            try
            {
                ITransformer model = _ml.Model.Load(modelPath, out _);
                engine = _ml.Model.CreatePredictionEngine<ImageData, ImagePrediction>(model);
                classNames = ReadClassNames(engine);
            }
            catch (Exception ex) when (ex is not ClassifierException)
            {
                throw new ClassifierException(
                    "Model dosyası yüklenemedi. Dosya bozuk veya bu uygulamayla uyumsuz olabilir:\n" + modelPath +
                    "\n\nAyrıntı: " + ex.Message, ex);
            }

            lock (_lock)
            {
                _engine?.Dispose();
                _engine = engine;
                _classNames = classNames;
                ModelPath = modelPath;
                Report = TrainingReport.TryLoad(TrainingReport.InfoPathFor(modelPath));
            }
        }

        // Görüntünün kategorisini tahmin eder. actualLabel biliniyorsa doğru/yanlış karşılaştırması için saklanır.
        public PredictionResult Predict(string imagePath, string? actualLabel = null)
        {
            if (!File.Exists(imagePath))
            {
                throw new ClassifierException("Görüntü dosyası bulunamadı:\n" + imagePath);
            }
            if (!DatasetLoader.IsSupportedImage(imagePath))
            {
                throw new ClassifierException("Desteklenmeyen dosya türü: " + Path.GetExtension(imagePath) +
                                              "\nDesteklenen türler: " + string.Join(", ", DatasetLoader.SupportedExtensions));
            }
            if (!ImageValidator.IsReadable(imagePath))
            {
                throw new ClassifierException("Dosya açılamadı. Bozuk veya geçerli bir resim dosyası değil:\n" + imagePath);
            }

            lock (_lock)
            {
                if (_engine == null)
                {
                    throw new ClassifierException("Henüz yüklenmiş bir model yok. Önce modeli eğitin.");
                }

                ImagePrediction prediction;
                try
                {
                    prediction = _engine.Predict(new ImageData { ImagePath = imagePath });
                }
                catch (Exception ex) when (ex is not ClassifierException)
                {
                    throw new ClassifierException("Görüntü modele verilirken hata oluştu:\n" + imagePath + "\n\n" + ex.Message, ex);
                }

                List<ClassScore> scores = new List<ClassScore>();
                for (int i = 0; i < prediction.Score.Length && i < _classNames.Length; i++)
                {
                    scores.Add(new ClassScore(_classNames[i], prediction.Score[i]));
                }
                return new PredictionResult(imagePath, scores, actualLabel);
            }
        }

        // Görüntü, kategori adında bir klasördeyse (ör. TestImages\Lale\resim.jpg) o kategoriyi döndürür
        public string? GuessActualLabel(string imagePath)
        {
            string folder = Path.GetFileName(Path.GetDirectoryName(imagePath) ?? "");
            return _classNames.FirstOrDefault(c => string.Equals(c, folder, StringComparison.CurrentCultureIgnoreCase));
        }

        // Score sütunundaki olasılıkların hangi kategoriye ait olduğunu modelden okur
        private static string[] ReadClassNames(PredictionEngine<ImageData, ImagePrediction> engine)
        {
            VBuffer<ReadOnlyMemory<char>> names = default;
            engine.OutputSchema["Score"].GetSlotNames(ref names);
            string[] result = names.DenseValues().Select(n => n.ToString()).ToArray();
            if (result.Length == 0)
            {
                throw new ClassifierException("Modelde kategori adları bulunamadı.");
            }
            return result;
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _engine?.Dispose();
                _engine = null;
            }
        }
    }
}