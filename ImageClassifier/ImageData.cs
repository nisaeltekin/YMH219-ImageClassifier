using Microsoft.ML.Data;

namespace ImageClassifier
{
    // Modele verilen girdi: görüntü dosyasının yolu ve (eğitimde) etiketi
    public class ImageData
    {
        public string ImagePath { get; set; } = "";

        // Eğitimde klasör adı (kategori); tahminde boş bırakılır
        public string Label { get; set; } = "";
    }

    // Modelin çıktısı: tahmin edilen etiket ve her kategori için olasılık
    public class ImagePrediction
    {
        public string PredictedLabel { get; set; } = "";

        public float[] Score { get; set; } = Array.Empty<float>();
    }
}