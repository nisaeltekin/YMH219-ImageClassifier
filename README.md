# YMH219 - ML.NET ile Görüntü Sınıflandırma

Nesne Tabanlı Programlama (YMH 219) dersi için C#, Windows Forms ve **ML.NET** ile geliştirilmiş bir görüntü sınıflandırma uygulamasıdır. Kullanıcının seçtiği bir çiçek fotoğrafının **5 kategoriden hangisine ait olduğunu** (Ayçiçeği, Gül, Karahindiba, Lale, Papatya) tahmin eder ve tüm kategoriler için **güven skorlarını (olasılık)** gösterir. Model, uygulamanın içinden **kodla eğitilir** (transfer öğrenmesi) ve eğitilen model kaydedilip tahmin için tekrar yüklenir.

## Kullanılan Teknolojiler ve NuGet Paketleri
| Teknoloji / Paket | Kullanım amacı |
|---|---|
| C# / .NET 10, Windows Forms | Uygulama ve arayüz |
| **Microsoft.ML** 6.0.0 | Makine öğrenmesi altyapısı (MLContext, eğitim, değerlendirme, model kaydetme/yükleme, PredictionEngine) |
| **Microsoft.ML.ImageAnalytics** 6.0.0 | Görüntüyü yükleme, 224x224 boyutuna getirme, piksel değerlerini çıkarma |
| **Microsoft.ML.OnnxTransformer** 6.0.0 + **Microsoft.ML.OnnxRuntime** 1.23.2 | Hazır MobileNetV2 (ONNX) modelini ML.NET içinde çalıştırma |
| `mobilenetv2-7.onnx` | ImageNet ile ön eğitimli görüntü modeli ([ONNX Model Zoo](https://github.com/onnx/models), Apache 2.0) |

## Nasıl Çalışır? (Transfer Öğrenmesi)
1. **Görüntü işleme:** Her görüntü ML.NET ile yüklenir, ortası kırpılarak 224x224 boyutuna getirilir ve piksel değerleri modelin beklediği şekilde normalleştirilir.
2. **Özellik çıkarma:** Milyonlarca görüntüyle önceden eğitilmiş **MobileNetV2** modeli her görüntüden 1000 sayılık bir özellik vektörü üretir. Böylece az sayıda görüntüyle bile iyi sonuç alınır.
3. **Sınıflandırıcı eğitimi:** Bu özelliklerle ML.NET'in **LbfgsMaximumEntropy** (çok sınıflı lojistik regresyon) algoritması eğitilir. Çıktı, her kategori için bir olasılıktır.
4. **Değerlendirme:** Görüntülerin %80'i eğitim, %20'si test için ayrılır. Test doğruluğu ve karışıklık matrisi "Eğitim Raporu" sekmesinde gösterilir. Son model tüm görüntülerle eğitilip `model.zip` olarak kaydedilir.
5. **Tahmin:** Kaydedilen model `PredictionEngine` ile yüklenir ve seçilen görüntünün kategorisi tahmin edilir.

## Veri Seti ve Eğitim Ortamı
- **Veri seti:** TensorFlow "flower_photos" veri setinin küçük bir alt kümesi (ML.NET resmi örneklerindeki `flower_photos_small_set`). Görüntüler **CC BY 2.0** lisanslıdır; fotoğrafçı listesi `Dataset/LICENSE.txt` dosyasındadır.
- **Kategori sayısı:** 5 (Ayçiçeği, Gül, Karahindiba, Lale, Papatya)
- **Görüntü sayısı:** Eğitim için kategori başına 35 görüntü (`Dataset/`), modelin hiç görmediği kategori başına 5 test görüntüsü (`TestImages/`)
- **Eğitim ortamı:** CPU (Intel Core i7-13620H, 16 iş parçacığı), GPU kullanılmadı. Eğitim yaklaşık 5-10 saniye sürer.
- **Sonuç:** Test bölümünde %78,6 doğruluk (42 test görüntüsü). Ayrıntılar ekran görüntülerindeki "Eğitim Raporu"ndadır.

## Kurulum ve Çalıştırma
1. Depoyu klonlayın: `git clone https://github.com/nisaeltekin/YMH219-ImageClassifier.git`
2. `YMH219-ImageClassifier.slnx` dosyasını Visual Studio ile açın (NuGet paketleri otomatik yüklenir).
3. **F5** ile çalıştırın. Depodaki hazır model (`Models/model.zip`) otomatik yüklenir.
4. **Görüntü Seç** ile bir resim seçin veya resmi pencereye sürükleyip bırakın.
5. Modeli yeniden eğitmek için **Modeli Eğit** düğmesine basıp `Dataset` klasörünü seçin. Yeni model `Belgeler\YMH219-ImageClassifier` klasörüne kaydedilir ve öncelikli olarak kullanılır.

> Kendi veri setinizle eğitmek için her kategori için ayrı bir alt klasör oluşturun (ör. `Kedi/`, `Köpek/`) ve her birine en az 5 görüntü koyun.

## Temel Özellikler
**Tahmin**
- Görüntü seçme (dosya penceresi veya sürükle-bırak) ve görüntüyü PictureBox'ta gösterme
- Tahmin edilen kategori ve **güven skoru**
- **Tüm kategorilerin olasılıkları** çubuk grafik olarak (özel çizim kontrolü)
- Bir klasördeki **tüm görüntüleri toplu tahmin etme**. Görüntüler kategori adındaki klasörlerdeyse (ör. `TestImages/Lale/`) doğru/yanlış karşılaştırması ve toplam doğruluk gösterilir
- Tüm tahminlerin listelendiği "Tahmin Listesi" sekmesi; satıra tıklayınca görüntü ve skorlar tekrar gösterilir
- Tahmin sonuçlarını **CSV dosyasına kaydetme** (Excel'de açılabilir)

**Model**
- Uygulama içinden kodla model eğitme (veri seti klasörü seçilerek)
- Eğitim raporu: veri seti bilgisi, test doğruluğu, log-loss ve **karışıklık matrisi**
- Model ve rapor dosyalarını kaydetme/yükleme (`model.zip`, `model_info.json`)

**Kullanıcı geri bildirimi ve hata yönetimi**
- Başlıkta durum göstergesi: MODEL HAZIR / MODEL YOK / MODEL YÜKLENİYOR / EĞİTİLİYOR / TAHMİN EDİLİYOR
- Eğitim ve tahmin arka planda (async/await) çalışır, arayüz donmaz; o an kullanılamayan düğmeler gri ve pasif görünür
- **Bulunamayan dosya**, **bozuk veya resim olmayan dosya**, **desteklenmeyen dosya türü**, **bulunamayan veya bozuk model dosyası**, **eksik ONNX modeli** ve **yetersiz veri seti** (en az 2 kategori gerekir) durumlarında anlaşılır hata mesajı; uygulama çökmez
- Veri setindeki okunamayan görüntüler eğitimde otomatik atlanır

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `ImageData` / `ImagePrediction` | Modelin girdisi (görüntü yolu, etiket) ve çıktısı (tahmin, olasılıklar) |
| `ModelTrainer` | ML.NET eğitim hattı: görüntü işleme + MobileNetV2 özellik çıkarma + LBFGS sınıflandırıcı; değerlendirme ve kaydetme |
| `ImageClassifierService` | Eğitilmiş modeli yükleme ve `Predict` ile tahmin yapma |
| `PredictionResult` / `ClassScore` | Tahmin sonucu: kategori, güven skoru, tüm olasılıklar, gerçek kategori (biliniyorsa) |
| `TrainingReport` | Eğitim raporu; JSON olarak kaydedilir ve arayüzde gösterilir |
| `DatasetLoader` | Klasör yapısından etiketli veri setini okuma ve kontrol etme |
| `ImageValidator` | Dosyanın geçerli bir görüntü olup olmadığını kontrol etme, görüntüyü kilitlemeden yükleme |
| `ResultExporter` | Tahmin sonuçlarını CSV dosyasına yazma |
| `ScoreBarsControl` | Olasılıkları çubuklarla çizen özel kontrol (`Control` sınıfından kalıtım) |
| `ClassifierException` | Model, veri seti ve dosya hatalarını anlaşılır mesajla taşıyan özel istisna sınıfı |
| `Form1` | Arayüz ve olay yönetimi |

## Ekran Görüntüleri

### 1. Ana Ekran
![Ana ekran](screenshots/01-ana-ekran.png)

### 2. Tahmin Sonucu ve Tüm Kategorilerin Güven Skorları
![Tahmin](screenshots/02-tahmin.png)

### 3. Farklı Bir Kategoriden Tahmin
![Başka tahmin](screenshots/03-tahmin-2.png)

### 4. Klasördeki Görüntülerin Toplu Tahmini
![Toplu tahmin](screenshots/04-toplu-tahmin.png)

### 5. Model Eğitimi ve Eğitim Raporu
![Eğitim raporu](screenshots/05-egitim-raporu.png)

### 6. Sonuçların CSV Olarak Kaydedilmesi
![CSV](screenshots/06-csv.png)

### 7. Geçersiz Dosya Seçildiğinde Hata Mesajı
![Hata mesajı](screenshots/07-hata-mesaji.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Model yalnızca eğitildiği 5 çiçek türünü tanır. Başka bir nesnenin fotoğrafı verilirse yine bu 5 kategoriden birini seçer; bu durumda güven skoru genellikle düşük çıkar.
- Veri seti küçük olduğu için (kategori başına 35 görüntü) birbirine benzeyen türler (ör. Gül - Lale) zaman zaman karıştırılabilir. Daha fazla görüntüyle eğitmek doğruluğu artırır.
- Eğitim CPU üzerinde yapılır; çok büyük veri setlerinde süre uzar.
- Uygulama yalnızca Windows'ta (x64) çalışır.

## Öğrenci Bilgileri
- **Ad Soyad:** Nisanur Eltekin
- **Öğrenci No:** 250541100