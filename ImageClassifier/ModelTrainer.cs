using System.Diagnostics;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;
using Microsoft.ML.Transforms.Image;

namespace ImageClassifier
{
    // ML.NET ile transfer öğrenmesi:
    // 1) Görüntü yüklenir, 224x224 boyutuna getirilir ve piksel değerleri çıkarılır (ImageAnalytics)
    // 2) Hazır MobileNetV2 (ONNX) modeli her görüntüden 1000 sayılık bir özellik vektörü üretir
    // 3) Bu özelliklerle LBFGS lojistik regresyon (çok sınıflı) sınıflandırıcısı eğitilir
    public class ModelTrainer
    {
        public const int ImageSize = 224;
        public const string OnnxInputName = "data";
        public const string OnnxOutputName = "mobilenetv20_output_flatten0_reshape0";
        public const string FeatureModelName = "MobileNetV2 (ONNX, ImageNet ile ön eğitimli)";
        public const string TrainerName = "LbfgsMaximumEntropy (çok sınıflı lojistik regresyon)";

        private const double TestFraction = 0.2;

        private readonly MLContext _ml = new MLContext(seed: 1);

        // Veri setiyle modeli eğitir, değerlendirir ve modelPath'e kaydeder
        public TrainingReport Train(string datasetFolder, string onnxPath, string modelPath, IProgress<string>? progress = null)
        {
            if (!File.Exists(onnxPath))
            {
                throw new ClassifierException("Özellik çıkarma modeli (ONNX) bulunamadı:\n" + onnxPath);
            }

            Stopwatch watch = Stopwatch.StartNew();

            progress?.Report("Veri seti okunuyor...");
            List<ImageData> all = DatasetLoader.Load(datasetFolder);

            progress?.Report($"{all.Count} görüntü kontrol ediliyor...");
            List<ImageData> images = all.Where(i => ImageValidator.IsReadable(i.ImagePath)).ToList();
            int skipped = all.Count - images.Count;
            if (images.Select(i => i.Label).Distinct().Count() < 2)
            {
                throw new ClassifierException("Okunabilen görüntülerle en az 2 kategori oluşmuyor. Veri setini kontrol edin.");
            }

            IDataView data = _ml.Data.ShuffleRows(_ml.Data.LoadFromEnumerable(images), seed: 1);

            // Görüntüyü modele uygun sayılara çeviren ve MobileNetV2 ile özellik çıkaran adımlar
            var featurePipeline = _ml.Transforms.Conversion.MapValueToKey("LabelKey", nameof(ImageData.Label),
                    keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
                .Append(_ml.Transforms.LoadImages("Image", imageFolder: "", inputColumnName: nameof(ImageData.ImagePath)))
                .Append(_ml.Transforms.ResizeImages("Image", ImageSize, ImageSize, inputColumnName: "Image",
                    resizing: ImageResizingEstimator.ResizingKind.IsoCrop))
                .Append(_ml.Transforms.ExtractPixels(OnnxInputName, "Image", interleavePixelColors: false,
                    offsetImage: 117f, scaleImage: 1f / 57.6f))
                .Append(_ml.Transforms.ApplyOnnxModel(OnnxOutputName, OnnxInputName, onnxPath))
                .Append(_ml.Transforms.CopyColumns("Features", OnnxOutputName));

            progress?.Report($"MobileNetV2 ile {images.Count} görüntüden özellik çıkarılıyor...");
            var featurizer = featurePipeline.Fit(data);
            IDataView features = _ml.Data.Cache(featurizer.Transform(data), "LabelKey", "Features");

            List<string> classNames = GetClassNames(features);

            // Sınıflandırıcı: özellikleri normalleştirip çok sınıflı lojistik regresyon eğitir (L2 düzenlileştirme aşırı öğrenmeyi azaltır)
            var trainerPipeline = _ml.Transforms.NormalizeMeanVariance("Features")
                .Append(_ml.MulticlassClassification.Trainers.LbfgsMaximumEntropy(labelColumnName: "LabelKey", featureColumnName: "Features",
                    l1Regularization: 0f, l2Regularization: 1f))
                .Append(_ml.Transforms.Conversion.MapKeyToValue("PredictedLabel"));

            progress?.Report("Model eğitiliyor ve test görüntüleriyle değerlendiriliyor...");
            var split = _ml.Data.TrainTestSplit(features, TestFraction, seed: 1);
            var evalModel = trainerPipeline.Fit(split.TrainSet);
            MulticlassClassificationMetrics metrics = _ml.MulticlassClassification.Evaluate(
                evalModel.Transform(split.TestSet), labelColumnName: "LabelKey");

            progress?.Report("Son model tüm görüntülerle eğitiliyor...");
            var finalClassifier = trainerPipeline.Fit(features);
            var model = featurizer.Append(finalClassifier);

            progress?.Report("Model kaydediliyor...");
            SaveModel(model, data.Schema, modelPath);

            watch.Stop();
            TrainingReport report = new TrainingReport
            {
                TrainedAt = DateTime.Now,
                DatasetFolder = datasetFolder,
                FeatureModel = FeatureModelName,
                Trainer = TrainerName,
                ClassNames = classNames,
                ImagesPerClass = images.GroupBy(i => i.Label).ToDictionary(g => g.Key, g => g.Count()),
                ImageCount = images.Count,
                SkippedImages = skipped,
                TrainCount = (int)(split.TrainSet.GetRowCount() ?? CountRows(split.TrainSet)),
                TestCount = (int)(split.TestSet.GetRowCount() ?? CountRows(split.TestSet)),
                Accuracy = metrics.MicroAccuracy,
                MacroAccuracy = metrics.MacroAccuracy,
                LogLoss = metrics.LogLoss,
                ConfusionMatrix = metrics.ConfusionMatrix.Counts
                    .Select(row => row.Select(v => (int)Math.Round(v)).ToList()).ToList(),
                TrainingSeconds = watch.Elapsed.TotalSeconds,
                Environment = $"CPU ({System.Environment.ProcessorCount} çekirdek), {classNames.Count} kategori"
            };
            report.Save(TrainingReport.InfoPathFor(modelPath));
            return report;
        }

        // Etiket sütunundaki kategori adlarını anahtar (key) sırasıyla döndürür
        private static List<string> GetClassNames(IDataView data)
        {
            VBuffer<ReadOnlyMemory<char>> keys = default;
            data.Schema["LabelKey"].GetKeyValues(ref keys);
            return keys.DenseValues().Select(k => k.ToString()).ToList();
        }

        private static long CountRows(IDataView data)
        {
            long count = 0;
            using DataViewRowCursor cursor = data.GetRowCursor(Array.Empty<DataViewSchema.Column>());
            while (cursor.MoveNext())
            {
                count++;
            }
            return count;
        }

        // Önce geçici dosyaya kaydedip sonra yerine taşır; kayıt yarıda kalırsa eski model bozulmaz
        private void SaveModel(ITransformer model, DataViewSchema schema, string modelPath)
        {
            string? folder = Path.GetDirectoryName(modelPath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            string tempPath = modelPath + ".tmp";
            _ml.Model.Save(model, schema, tempPath);
            File.Move(tempPath, modelPath, overwrite: true);
        }
    }
}