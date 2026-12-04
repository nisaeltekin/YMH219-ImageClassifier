namespace ImageClassifier
{
    // Model, veri seti veya görüntü dosyasıyla ilgili hataları kullanıcıya anlaşılır mesajla taşıyan özel istisna sınıfı
    public class ClassifierException : Exception
    {
        public ClassifierException(string message)
            : base(message)
        {
        }

        public ClassifierException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}