using System.Globalization;
using System.Text;

namespace ImageClassifier
{
    // Tahmin sonuçlarını CSV dosyasına kaydeder (Excel'de açılabilir; Türkçe Excel için ';' ayırıcı)
    public static class ResultExporter
    {
        public static void SaveCsv(IEnumerable<PredictionResult> results, string path)
        {
            CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
            using StreamWriter writer = new StreamWriter(path, false, new UTF8Encoding(true));
            writer.WriteLine("Zaman;Dosya;Tahmin;Güven (%);Gerçek Kategori;Sonuç;Tüm Olasılıklar;Dosya Yolu");
            foreach (PredictionResult r in results)
            {
                string all = string.Join(" | ", r.AllScores.Select(s => $"{s.Label} %{(s.Probability * 100).ToString("0.0", tr)}"));
                string outcome = r.IsCorrect == null ? "" : (r.IsCorrect.Value ? "Doğru" : "Yanlış");
                writer.WriteLine(string.Join(";",
                    r.Time.ToString("dd.MM.yyyy HH:mm:ss", tr),
                    Escape(r.FileName),
                    Escape(r.Label),
                    (r.Confidence * 100).ToString("0.0", tr),
                    Escape(r.ActualLabel ?? ""),
                    outcome,
                    Escape(all),
                    Escape(r.FilePath)));
            }
        }

        // Ayırıcı veya tırnak içeren değerleri CSV kurallarına göre tırnak içine alır
        private static string Escape(string value)
        {
            if (value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) < 0)
            {
                return value;
            }
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}