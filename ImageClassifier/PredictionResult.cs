namespace ImageClassifier
{
    // Tek bir kategorinin olasılığı
    public class ClassScore
    {
        public string Label { get; }
        public float Probability { get; }

        public ClassScore(string label, float probability)
        {
            Label = label;
            Probability = probability;
        }
    }

    // Bir görüntü için tahmin sonucu: en olası kategori, güven skoru ve tüm kategorilerin olasılıkları
    public class PredictionResult
    {
        public string FilePath { get; }
        public string Label { get; }
        public float Confidence { get; }                 // 0..1 arası olasılık
        public IReadOnlyList<ClassScore> AllScores { get; } // Büyükten küçüğe sıralı
        public DateTime Time { get; }

        // Görüntü kategori adında bir klasördeyse (ör. TestImages\Lale\x.jpg) gerçek etiket; değilse null
        public string? ActualLabel { get; }

        public bool? IsCorrect => ActualLabel == null ? null : ActualLabel == Label;

        public string FileName => Path.GetFileName(FilePath);

        public PredictionResult(string filePath, IReadOnlyList<ClassScore> allScores, string? actualLabel)
        {
            if (allScores.Count == 0)
            {
                throw new ArgumentException("En az bir kategori skoru gerekli.", nameof(allScores));
            }

            FilePath = filePath;
            AllScores = allScores.OrderByDescending(s => s.Probability).ToList();
            Label = AllScores[0].Label;
            Confidence = AllScores[0].Probability;
            ActualLabel = actualLabel;
            Time = DateTime.Now;
        }

        public override string ToString() => $"{FileName}: {Label} (%{Confidence * 100:0.0})";
    }
}