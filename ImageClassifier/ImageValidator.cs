using System.Drawing;
using System.Runtime.InteropServices;

namespace ImageClassifier
{
    // Bir dosyanın gerçekten açılabilen bir görüntü olup olmadığını kontrol eder
    public static class ImageValidator
    {
        public static bool IsReadable(string path)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                using Image image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
                return image.Width > 0 && image.Height > 0;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException ||
                                       ex is ExternalException || ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        // Görüntüyü dosyayı kilitlemeden yükler (PictureBox'ta göstermek için)
        public static Bitmap LoadForDisplay(string path)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                using Image image = Image.FromStream(stream);
                return new Bitmap(image);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is OutOfMemoryException || ex is ExternalException)
            {
                throw new ClassifierException("Dosya açılamadı. Bozuk veya geçerli bir resim dosyası değil:\n" + path, ex);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new ClassifierException("Dosya okunamadı:\n" + path + "\n\n" + ex.Message, ex);
            }
        }
    }
}