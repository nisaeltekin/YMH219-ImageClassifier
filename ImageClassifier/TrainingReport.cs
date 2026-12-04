using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ImageClassifier
{
    // Eğitim sonucunu (veri seti bilgisi, doğruluk, karışıklık matrisi) tutar; model dosyasının yanına JSON olarak kaydedilir
    public class TrainingReport
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public DateTime TrainedAt { get; set; }
        public string DatasetFolder { get; set; } = "";
        public string FeatureModel { get; set; } = "";
        public string Trainer { get; set; } = "";
        public List<string> ClassNames { get; set; } = new List<string>();
        public Dictionary<string, int> ImagesPerClass { get; set; } = new Dictionary<string, int>();
        public int ImageCount { get; set; }
        public int SkippedImages { get; set; }
        public int TrainCount { get; set; }
        public int TestCount { get; set; }
        public double Accuracy { get; set; }        // Test görüntülerinde doğru tahmin oranı (0..1)
        public double MacroAccuracy { get; set; }   // Kategorilerin ortalama doğruluğu (0..1)
        public double LogLoss { get; set; }
        public List<List<int>> ConfusionMatrix { get; set; } = new List<List<int>>(); // satır: gerçek, sütun: tahmin
        public double TrainingSeconds { get; set; }
        public string Environment { get; set; } = "";

        public static string InfoPathFor(string modelPath) =>
            Path.Combine(Path.GetDirectoryName(modelPath) ?? "", "model_info.json");

        public void Save(string path)
        {
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions), new UTF8Encoding(false));
        }

        // Rapor dosyası yoksa veya okunamazsa null döner (rapor isteğe bağlıdır, model yine çalışır)
        public static TrainingReport? TryLoad(string path)
        {
            try
            {
                return File.Exists(path)
                    ? JsonSerializer.Deserialize<TrainingReport>(File.ReadAllText(path, Encoding.UTF8), JsonOptions)
                    : null;
            }
            catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        // Arayüzdeki "Eğitim Raporu" sekmesinde gösterilen metin
        public string ToDisplayText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("EĞİTİM RAPORU");
            sb.AppendLine(new string('=', 60));
            sb.AppendLine($"Eğitim tarihi      : {TrainedAt:dd.MM.yyyy HH:mm:ss}");
            sb.AppendLine($"Özellik modeli     : {FeatureModel}");
            sb.AppendLine($"Sınıflandırıcı     : {Trainer}");
            sb.AppendLine($"Eğitim ortamı      : {Environment}");
            sb.AppendLine($"Eğitim süresi      : {TrainingSeconds:0.0} sn");
            sb.AppendLine($"Veri seti          : {DatasetFolder}");
            sb.AppendLine($"Toplam görüntü     : {ImageCount}  (eğitim: {TrainCount}, test: {TestCount})" +
                          (SkippedImages > 0 ? $"  - okunamayan {SkippedImages} görüntü atlandı" : ""));
            sb.AppendLine();
            sb.AppendLine("Kategoriler:");
            foreach (string name in ClassNames)
            {
                ImagesPerClass.TryGetValue(name, out int count);
                sb.AppendLine($"  - {name,-14} {count} görüntü");
            }
            sb.AppendLine();
            sb.AppendLine($"Test doğruluğu     : %{Accuracy * 100:0.0}");
            sb.AppendLine($"Ortalama sınıf doğ.: %{MacroAccuracy * 100:0.0}");
            sb.AppendLine($"Log-loss           : {LogLoss:0.000}");

            if (ConfusionMatrix.Count == ClassNames.Count && ClassNames.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Karışıklık matrisi (satır: gerçek kategori, sütun: tahmin)");
                int width = Math.Max(6, ClassNames.Max(n => n.Length) + 1);
                sb.Append(new string(' ', width));
                foreach (string name in ClassNames)
                {
                    sb.Append(Short(name).PadLeft(7));
                }
                sb.AppendLine();
                for (int i = 0; i < ClassNames.Count; i++)
                {
                    sb.Append(ClassNames[i].PadRight(width));
                    foreach (int value in ConfusionMatrix[i])
                    {
                        sb.Append(value.ToString().PadLeft(7));
                    }
                    sb.AppendLine();
                }
            }
            return sb.ToString();
        }

        private static string Short(string name) => name.Length <= 6 ? name : name.Substring(0, 6);
    }
}