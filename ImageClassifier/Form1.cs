using System.Diagnostics;

namespace ImageClassifier
{
    public partial class Form1 : Form
    {
        // ---------- Renkler ----------
        private static readonly Color HeaderColor = Color.FromArgb(32, 39, 51);
        private static readonly Color GreenColor = Color.FromArgb(39, 174, 96);
        private static readonly Color BlueColor = Color.FromArgb(41, 128, 185);
        private static readonly Color OrangeColor = Color.FromArgb(230, 126, 34);
        private static readonly Color PurpleColor = Color.FromArgb(142, 68, 173);
        private static readonly Color GrayColor = Color.FromArgb(127, 140, 141);
        private static readonly Color RedColor = Color.FromArgb(192, 57, 43);
        private static readonly Color DisabledColor = Color.FromArgb(206, 212, 218);
        private static readonly Color PanelColor = Color.FromArgb(244, 246, 249);

        // ---------- Dosya yolları ----------
        private readonly string _baseFolder = AppContext.BaseDirectory;
        private readonly string _userFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YMH219-ImageClassifier");
        private string BundledModelPath => Path.Combine(_baseFolder, "Models", "model.zip");
        private string UserModelPath => Path.Combine(_userFolder, "model.zip");
        private string OnnxPath => Path.Combine(_baseFolder, "Models", "mobilenetv2-7.onnx");
        private string DefaultDatasetFolder => Path.Combine(_baseFolder, "Dataset");
        private string TestImagesFolder => Path.Combine(_baseFolder, "TestImages");

        // ---------- Veri ----------
        private readonly ImageClassifierService _classifier = new ImageClassifierService();
        private readonly List<PredictionResult> _results = new List<PredictionResult>();
        private bool _busy;
        private string _busyText = "";

        // ---------- Arayüz ----------
        private readonly Label lblState = new Label();
        private readonly TabControl tabs = new TabControl();
        private readonly PictureBox picImage = new PictureBox();
        private readonly ListView lvResults = new ListView();
        private readonly TextBox txtReport = new TextBox();

        private readonly Button btnSelect = new Button();
        private readonly Button btnBatch = new Button();
        private readonly Label lblResult = new Label();
        private readonly Label lblConfidence = new Label();
        private readonly ScoreBarsControl scoreBars = new ScoreBarsControl();

        private readonly Label lblModelInfo = new Label();
        private readonly Button btnTrain = new Button();
        private readonly Button btnModelFolder = new Button();
        private readonly ProgressBar prgBusy = new ProgressBar();

        private readonly Label lblResultCount = new Label();
        private readonly Button btnSaveCsv = new Button();
        private readonly Button btnClear = new Button();

        private readonly StatusStrip statusStrip = new StatusStrip();
        private readonly ToolStripStatusLabel lblStatus = new ToolStripStatusLabel();

        private readonly Font _placeholderFont = new Font("Segoe UI", 12);
        private readonly Font _listBoldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        public Form1()
        {
            InitializeComponent();
            BuildUi();
            WireEvents();
            UpdateUi();
        }

        // =====================================================================
        // ARAYÜZ
        // =====================================================================
        private void BuildUi()
        {
            Text = "Görüntü Sınıflandırma (ML.NET) - YMH219";
            ClientSize = new Size(1180, 740);
            MinimumSize = new Size(1000, 680);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = PanelColor;

            // ---------- Başlık ----------
            Panel header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = HeaderColor };
            Label lblTitle = new Label
            {
                Text = "Görüntü Sınıflandırma",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 17, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 6)
            };
            Label lblSub = new Label
            {
                Text = "ML.NET + MobileNetV2 (ONNX) ile transfer öğrenmesi - görüntünün hangi çiçek türü olduğunu tahmin eder",
                ForeColor = Color.FromArgb(190, 200, 215),
                Font = new Font("Segoe UI", 9),
                AutoSize = true,
                Location = new Point(21, 40)
            };
            lblState.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblState.TextAlign = ContentAlignment.MiddleRight;
            lblState.Dock = DockStyle.Right;
            lblState.Width = 300;
            lblState.Padding = new Padding(0, 0, 18, 0);
            header.Controls.Add(lblState);
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            // ---------- Sol: sekmeler ----------
            Panel left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 12, 6, 12) };
            tabs.Dock = DockStyle.Fill;
            tabs.Font = new Font("Segoe UI", 10);

            TabPage tabImage = new TabPage("Görüntü") { BackColor = Color.White };
            picImage.Dock = DockStyle.Fill;
            picImage.SizeMode = PictureBoxSizeMode.Zoom;
            picImage.BackColor = Color.FromArgb(28, 32, 40);
            picImage.AllowDrop = true;
            tabImage.Controls.Add(picImage);

            TabPage tabResults = new TabPage("Tahmin Listesi") { BackColor = Color.White };
            lvResults.Dock = DockStyle.Fill;
            lvResults.View = View.Details;
            lvResults.FullRowSelect = true;
            lvResults.GridLines = true;
            lvResults.MultiSelect = false;
            lvResults.HideSelection = false;
            lvResults.Font = new Font("Segoe UI", 9.5f);
            lvResults.Columns.Add("#", 44, HorizontalAlignment.Right);
            lvResults.Columns.Add("Dosya", 230);
            lvResults.Columns.Add("Tahmin", 120);
            lvResults.Columns.Add("Güven", 80, HorizontalAlignment.Right);
            lvResults.Columns.Add("Gerçek", 110);
            lvResults.Columns.Add("Sonuç", 80);
            lvResults.Columns.Add("Zaman", 80);
            tabResults.Controls.Add(lvResults);

            TabPage tabReport = new TabPage("Eğitim Raporu") { BackColor = Color.White };
            txtReport.Dock = DockStyle.Fill;
            txtReport.Multiline = true;
            txtReport.ReadOnly = true;
            txtReport.ScrollBars = ScrollBars.Both;
            txtReport.WordWrap = false;
            txtReport.BorderStyle = BorderStyle.None;
            txtReport.BackColor = Color.White;
            txtReport.Font = new Font("Consolas", 10.5f);
            txtReport.TabStop = false;
            tabReport.Padding = new Padding(10);
            tabReport.Controls.Add(txtReport);

            tabs.TabPages.AddRange(new[] { tabImage, tabResults, tabReport });
            left.Controls.Add(tabs);

            // ---------- Sağ panel ----------
            Panel right = new Panel { Dock = DockStyle.Right, Width = 380, Padding = new Padding(6, 12, 12, 12) };

            // Tahmin grubu
            GroupBox grpPredict = MakeGroup("Tahmin", 330);
            StyleButton(btnSelect, "Görüntü Seç", BlueColor);
            StyleButton(btnBatch, "Klasörü Toplu Tahmin", PurpleColor);
            btnSelect.Bounds = new Rectangle(12, 26, 160, 38);
            btnBatch.Bounds = new Rectangle(180, 26, 164, 38);

            Label lblResultTitle = new Label
            {
                Text = "Tahmin edilen kategori",
                Bounds = new Rectangle(12, 74, 330, 20),
                ForeColor = Color.FromArgb(100, 110, 125)
            };
            lblResult.Bounds = new Rectangle(10, 94, 334, 40);
            lblResult.Font = new Font("Segoe UI", 20, FontStyle.Bold);
            lblResult.ForeColor = Color.FromArgb(30, 36, 46);
            lblResult.AutoEllipsis = true;
            lblConfidence.Bounds = new Rectangle(12, 134, 330, 22);
            lblConfidence.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);

            Label lblAll = new Label
            {
                Text = "Tüm kategorilerin olasılıkları",
                Bounds = new Rectangle(12, 162, 330, 20),
                ForeColor = Color.FromArgb(100, 110, 125)
            };
            scoreBars.Bounds = new Rectangle(12, 184, 332, 136);
            scoreBars.RowHeight = 27;
            scoreBars.Font = new Font("Segoe UI", 9.5f);
            scoreBars.ForeColor = Color.FromArgb(40, 48, 60);
            grpPredict.Controls.AddRange(new Control[] { btnSelect, btnBatch, lblResultTitle, lblResult, lblConfidence, lblAll, scoreBars });

            // Model grubu
            GroupBox grpModel = MakeGroup("Model", 196);
            lblModelInfo.Bounds = new Rectangle(12, 24, 334, 92);
            lblModelInfo.Font = new Font("Segoe UI", 9.25f);
            StyleButton(btnTrain, "Modeli Eğit", OrangeColor);
            StyleButton(btnModelFolder, "Model Klasörünü Aç", GrayColor);
            btnTrain.Bounds = new Rectangle(12, 120, 160, 38);
            btnModelFolder.Bounds = new Rectangle(180, 120, 164, 38);
            prgBusy.Bounds = new Rectangle(12, 168, 332, 14);
            prgBusy.Style = ProgressBarStyle.Marquee;
            prgBusy.MarqueeAnimationSpeed = 0;
            grpModel.Controls.AddRange(new Control[] { lblModelInfo, btnTrain, btnModelFolder, prgBusy });

            // Sonuçlar grubu
            GroupBox grpResults = MakeGroup("Sonuçlar", 112);
            lblResultCount.Bounds = new Rectangle(12, 24, 334, 22);
            lblResultCount.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            StyleButton(btnSaveCsv, "Sonuçları Kaydet (CSV)", GreenColor);
            StyleButton(btnClear, "Listeyi Temizle", GrayColor);
            btnSaveCsv.Bounds = new Rectangle(12, 54, 190, 38);
            btnClear.Bounds = new Rectangle(210, 54, 134, 38);
            grpResults.Controls.AddRange(new Control[] { lblResultCount, btnSaveCsv, btnClear });

            // Gruplar yukarıdan aşağıya: Dock=Top olanlar ters sırayla eklenir
            right.Controls.Add(grpResults);
            right.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            right.Controls.Add(grpModel);
            right.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            right.Controls.Add(grpPredict);

            // ---------- Durum çubuğu ----------
            lblStatus.Spring = true;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            statusStrip.Items.Add(lblStatus);

            // Fill önce, kenara yaslananlar sonra eklenir
            Controls.Add(left);
            Controls.Add(right);
            Controls.Add(statusStrip);
            Controls.Add(header);
        }

        private static GroupBox MakeGroup(string text, int height)
        {
            return new GroupBox
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = height,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 48, 60),
                BackColor = Color.White,
                Padding = new Padding(8)
            };
        }

        private static void StyleButton(Button button, string text, Color color)
        {
            button.Text = text;
            button.Tag = color; // Asıl renk saklanır; pasifken gri gösterilir
            button.BackColor = color;
            button.ForeColor = Color.White;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Font = new Font("Segoe UI", 9.75f, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
        }

        // =====================================================================
        // OLAYLAR
        // =====================================================================
        private void WireEvents()
        {
            Shown += async (s, e) => await LoadModelOnStartupAsync();
            FormClosed += (s, e) => _classifier.Dispose();

            btnSelect.Click += async (s, e) => await SelectAndPredictAsync();
            btnBatch.Click += async (s, e) => await BatchPredictAsync();
            btnTrain.Click += async (s, e) => await TrainAsync();
            btnModelFolder.Click += (s, e) => OpenModelFolder();
            btnSaveCsv.Click += (s, e) => SaveCsv();
            btnClear.Click += (s, e) => ClearResults();

            lvResults.SelectedIndexChanged += (s, e) => ShowSelectedResult();
            picImage.Paint += PicImage_Paint;
            picImage.DragEnter += (s, e) =>
            {
                bool ok = !_busy && _classifier.IsLoaded && GetDroppedFile(e) != null;
                e.Effect = ok ? DragDropEffects.Copy : DragDropEffects.None;
            };
            picImage.DragDrop += async (s, e) =>
            {
                string? file = GetDroppedFile(e);
                if (file != null)
                {
                    await PredictSingleAsync(file);
                }
            };
        }

        private static string? GetDroppedFile(DragEventArgs e)
        {
            return e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length == 1 ? files[0] : null;
        }

        // Görüntü yokken PictureBox'a yönlendirme yazısı çizer
        private void PicImage_Paint(object? sender, PaintEventArgs e)
        {
            if (picImage.Image != null)
            {
                return;
            }

            string text = _classifier.IsLoaded
                ? "\"Görüntü Seç\" ile bir resim seçin\nveya bir resim dosyasını buraya sürükleyip bırakın"
                : "Model hazır değil.\n\"Modeli Eğit\" düğmesiyle modeli eğitin.";
            TextRenderer.DrawText(e.Graphics, text, _placeholderFont, picImage.ClientRectangle,
                Color.FromArgb(160, 170, 185), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        // =====================================================================
        // MODEL YÜKLEME
        // =====================================================================
        private async Task LoadModelOnStartupAsync()
        {
            // Önce bu bilgisayarda eğitilen model, yoksa projeyle gelen hazır model kullanılır
            string? path = File.Exists(UserModelPath) ? UserModelPath : File.Exists(BundledModelPath) ? BundledModelPath : null;
            if (path == null)
            {
                SetStatus("Model dosyası bulunamadı. \"Modeli Eğit\" ile yeni model oluşturun.");
                UpdateModelInfo();
                UpdateUi();
                ShowWarning("Eğitilmiş model dosyası bulunamadı:\n" + BundledModelPath +
                            "\n\nTahmin yapabilmek için \"Modeli Eğit\" düğmesiyle modeli eğitin.", "Model Bulunamadı");
                return;
            }

            await LoadModelAsync(path);
        }

        private async Task<bool> LoadModelAsync(string path)
        {
            SetBusy(true, "MODEL YÜKLENİYOR");
            SetStatus("Model yükleniyor: " + path);
            try
            {
                await Task.Run(() => _classifier.Load(path));
                SetStatus($"Model yüklendi ({_classifier.ClassNames.Count} kategori: {string.Join(", ", _classifier.ClassNames)}).");
                return true;
            }
            catch (ClassifierException ex)
            {
                ShowError(ex.Message, "Model Hatası");
                SetStatus("Model yüklenemedi.");
                return false;
            }
            finally
            {
                SetBusy(false);
                UpdateModelInfo();
                picImage.Invalidate();
            }
        }

        // =====================================================================
        // TAHMİN
        // =====================================================================
        private async Task SelectAndPredictAsync()
        {
            using OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Tahmin edilecek görüntüyü seçin",
                Filter = "Görüntü dosyaları (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Tüm dosyalar (*.*)|*.*",
                InitialDirectory = Directory.Exists(TestImagesFolder) ? TestImagesFolder : ""
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                await PredictSingleAsync(dialog.FileName);
            }
        }

        private async Task PredictSingleAsync(string path)
        {
            Bitmap display;
            try
            {
                if (!File.Exists(path))
                {
                    throw new ClassifierException("Dosya bulunamadı:\n" + path);
                }
                display = ImageValidator.LoadForDisplay(path);
            }
            catch (ClassifierException ex)
            {
                ShowError(ex.Message, "Geçersiz Dosya");
                return;
            }

            ShowImage(display);
            tabs.SelectedIndex = 0;
            SetBusy(true, "TAHMİN EDİLİYOR");
            try
            {
                PredictionResult result = await Task.Run(() => _classifier.Predict(path, _classifier.GuessActualLabel(path)));
                AddResult(result);
                ShowResult(result);
                SetStatus($"{result.FileName} → {result.Label} (%{result.Confidence * 100:0.0} güven)");
            }
            catch (ClassifierException ex)
            {
                ShowResult(null);
                ShowError(ex.Message, "Tahmin Hatası");
                SetStatus("Tahmin yapılamadı.");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task BatchPredictAsync()
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = "İçindeki tüm görüntüler tahmin edilecek klasörü seçin (alt klasörler dahil)",
                UseDescriptionForTitle = true,
                InitialDirectory = Directory.Exists(TestImagesFolder) ? TestImagesFolder : ""
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            List<string> files;
            try
            {
                files = DatasetLoader.FindImages(dialog.SelectedPath);
            }
            catch (ClassifierException ex)
            {
                ShowError(ex.Message, "Klasör Hatası");
                return;
            }

            if (files.Count == 0)
            {
                ShowWarning("Seçilen klasörde görüntü dosyası bulunamadı.\nDesteklenen türler: " +
                            string.Join(", ", DatasetLoader.SupportedExtensions), "Görüntü Yok");
                return;
            }

            SetBusy(true, "TOPLU TAHMİN");
            tabs.SelectedIndex = 1;
            int done = 0;
            List<string> failed = new List<string>();
            List<PredictionResult> batch = new List<PredictionResult>();
            Progress<PredictionResult?> progress = new Progress<PredictionResult?>(r =>
            {
                done++;
                if (r != null)
                {
                    AddResult(r);
                }
                SetStatus($"Toplu tahmin: {done} / {files.Count}");
            });

            try
            {
                await Task.Run(() =>
                {
                    IProgress<PredictionResult?> report = progress;
                    foreach (string file in files)
                    {
                        try
                        {
                            PredictionResult r = _classifier.Predict(file, _classifier.GuessActualLabel(file));
                            batch.Add(r);
                            report.Report(r);
                        }
                        catch (ClassifierException)
                        {
                            failed.Add(Path.GetFileName(file));
                            report.Report(null);
                        }
                    }
                });
            }
            finally
            {
                SetBusy(false);
            }

            string summary = $"{batch.Count} görüntü tahmin edildi.";
            List<PredictionResult> labeled = batch.Where(r => r.IsCorrect != null).ToList();
            if (labeled.Count > 0)
            {
                int correct = labeled.Count(r => r.IsCorrect == true);
                summary += $"\n\nKategorisi bilinen {labeled.Count} görüntüden {correct} tanesi doğru tahmin edildi " +
                           $"(doğruluk: %{100.0 * correct / labeled.Count:0.0}).";
            }
            if (failed.Count > 0)
            {
                summary += $"\n\nOkunamayan {failed.Count} dosya atlandı: " + string.Join(", ", failed.Take(5)) +
                           (failed.Count > 5 ? " ..." : "");
            }
            SetStatus(summary.Replace("\n\n", " "));
            MessageBox.Show(this, summary, "Toplu Tahmin Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // =====================================================================
        // EĞİTİM
        // =====================================================================
        private async Task TrainAsync()
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = "Veri seti klasörünü seçin (her kategori için bir alt klasör olmalı)",
                UseDescriptionForTitle = true,
                InitialDirectory = Directory.Exists(DefaultDatasetFolder) ? DefaultDatasetFolder : ""
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string datasetFolder = dialog.SelectedPath;
            SetBusy(true, "EĞİTİLİYOR");
            tabs.SelectedIndex = 2;
            txtReport.Text = "Eğitim başladı...\r\n";
            Progress<string> progress = new Progress<string>(message =>
            {
                SetStatus(message);
                txtReport.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\r\n");
            });

            try
            {
                TrainingReport report = await Task.Run(() =>
                    new ModelTrainer().Train(datasetFolder, OnnxPath, UserModelPath, progress));

                SetBusy(false);
                if (await LoadModelAsync(UserModelPath))
                {
                    MessageBox.Show(this,
                        $"Model eğitildi ve kaydedildi.\n\nKategoriler: {string.Join(", ", report.ClassNames)}\n" +
                        $"Görüntü sayısı: {report.ImageCount}\nTest doğruluğu: %{report.Accuracy * 100:0.0}\n" +
                        $"Süre: {report.TrainingSeconds:0.0} sn",
                        "Eğitim Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (ClassifierException ex)
            {
                txtReport.AppendText("\r\nHATA: " + ex.Message.Replace("\n", "\r\n"));
                ShowError(ex.Message, "Eğitim Hatası");
                SetStatus("Eğitim başarısız.");
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is IOException ||
                                       ex is UnauthorizedAccessException)
            {
                txtReport.AppendText("\r\nHATA: " + ex.Message);
                ShowError("Eğitim sırasında hata oluştu:\n\n" + ex.Message, "Eğitim Hatası");
                SetStatus("Eğitim başarısız.");
            }
            finally
            {
                SetBusy(false);
                UpdateModelInfo();
            }
        }

        // =====================================================================
        // SONUÇLAR
        // =====================================================================
        private void AddResult(PredictionResult result)
        {
            _results.Add(result);
            ListViewItem item = new ListViewItem(_results.Count.ToString());
            item.SubItems.Add(result.FileName);
            item.SubItems.Add(result.Label);
            item.SubItems.Add($"%{result.Confidence * 100:0.0}");
            item.SubItems.Add(result.ActualLabel ?? "-");
            item.SubItems.Add(result.IsCorrect == null ? "-" : result.IsCorrect.Value ? "Doğru" : "Yanlış");
            item.SubItems.Add(result.Time.ToString("HH:mm:ss"));
            item.Tag = result;
            item.UseItemStyleForSubItems = false;
            if (result.IsCorrect != null)
            {
                item.SubItems[5].ForeColor = result.IsCorrect.Value ? GreenColor : RedColor;
                item.SubItems[5].Font = _listBoldFont;
            }
            lvResults.Items.Add(item);
            item.EnsureVisible();
            UpdateUi();
        }

        private void ShowSelectedResult()
        {
            if (lvResults.SelectedItems.Count == 0 || lvResults.SelectedItems[0].Tag is not PredictionResult result)
            {
                return;
            }

            ShowResult(result);
            try
            {
                ShowImage(ImageValidator.LoadForDisplay(result.FilePath));
            }
            catch (ClassifierException)
            {
                ShowImage(null); // Dosya sonradan silinmiş olabilir; sonuç yine gösterilir
            }
        }

        private void ShowResult(PredictionResult? result)
        {
            if (result == null)
            {
                lblResult.Text = "-";
                lblConfidence.Text = "";
                scoreBars.Scores = Array.Empty<ClassScore>();
                return;
            }

            lblResult.Text = result.Label;
            lblConfidence.Text = $"Güven skoru: %{result.Confidence * 100:0.0}" +
                                 (result.IsCorrect == null ? "" : result.IsCorrect.Value ? "   ✓ doğru" : $"   ✗ gerçek: {result.ActualLabel}");
            lblConfidence.ForeColor = result.IsCorrect == false ? RedColor
                : result.Confidence >= 0.6f ? GreenColor : OrangeColor;
            scoreBars.Scores = result.AllScores;
        }

        private void ShowImage(Bitmap? bitmap)
        {
            Image? old = picImage.Image;
            picImage.Image = bitmap;
            old?.Dispose();
            picImage.Invalidate();
        }

        private void SaveCsv()
        {
            if (_results.Count == 0)
            {
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Tahmin sonuçlarını kaydet",
                Filter = "CSV dosyası (*.csv)|*.csv",
                FileName = $"tahmin_sonuclari_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                ResultExporter.SaveCsv(_results, dialog.FileName);
                SetStatus($"{_results.Count} sonuç kaydedildi: {dialog.FileName}");
                DialogResult open = MessageBox.Show(this,
                    $"{_results.Count} tahmin sonucu kaydedildi:\n{dialog.FileName}\n\nDosya şimdi açılsın mı?",
                    "Kaydedildi", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (open == DialogResult.Yes)
                {
                    OpenWithShell(dialog.FileName);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                ShowError("Dosya kaydedilemedi:\n" + dialog.FileName + "\n\n" + ex.Message +
                          "\n\nDosya Excel'de açıksa kapatıp tekrar deneyin.", "Kaydetme Hatası");
            }
        }

        private void ClearResults()
        {
            _results.Clear();
            lvResults.Items.Clear();
            ShowResult(null);
            ShowImage(null);
            SetStatus("Tahmin listesi temizlendi.");
            UpdateUi();
        }

        private void OpenModelFolder()
        {
            string folder = _classifier.ModelPath != null
                ? Path.GetDirectoryName(_classifier.ModelPath) ?? _userFolder
                : _userFolder;
            Directory.CreateDirectory(folder);
            OpenWithShell(folder);
        }

        // =====================================================================
        // GÖRÜNÜM
        // =====================================================================
        private void UpdateModelInfo()
        {
            if (!_classifier.IsLoaded)
            {
                lblModelInfo.Text = "Model yüklü değil.\n\nVeri seti klasörünü seçip \"Modeli Eğit\" düğmesine basın.";
                lblModelInfo.ForeColor = RedColor;
                txtReport.Text = txtReport.Text.Length == 0 ? "Henüz eğitim raporu yok." : txtReport.Text;
                return;
            }

            string source = _classifier.ModelPath == UserModelPath ? "Bu bilgisayarda eğitilen model" : "Projeyle gelen hazır model";
            TrainingReport? report = _classifier.Report;
            lblModelInfo.ForeColor = Color.FromArgb(40, 48, 60);
            lblModelInfo.Text =
                $"Kaynak: {source}\n" +
                $"Kategoriler ({_classifier.ClassNames.Count}): {string.Join(", ", _classifier.ClassNames)}\n" +
                (report == null
                    ? "Eğitim raporu bulunamadı."
                    : $"Test doğruluğu: %{report.Accuracy * 100:0.0}   ({report.ImageCount} görüntü)\n" +
                      $"Eğitim: {report.TrainedAt:dd.MM.yyyy HH:mm}");
            if (report != null)
            {
                txtReport.Text = report.ToDisplayText().Replace("\n", "\r\n").Replace("\r\r\n", "\r\n");
                txtReport.Select(0, 0); // Metnin tamamı seçili görünmesin
            }
        }

        private void SetBusy(bool busy, string text = "")
        {
            _busy = busy;
            _busyText = text;
            prgBusy.MarqueeAnimationSpeed = busy ? 30 : 0;
            prgBusy.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
            prgBusy.Value = 0;
            UseWaitCursor = busy;
            UpdateUi();
        }

        private void UpdateUi()
        {
            bool ready = _classifier.IsLoaded;
            SetButton(btnSelect, !_busy && ready);
            SetButton(btnBatch, !_busy && ready);
            SetButton(btnTrain, !_busy);
            SetButton(btnModelFolder, !_busy);
            SetButton(btnSaveCsv, !_busy && _results.Count > 0);
            SetButton(btnClear, !_busy && _results.Count > 0);

            lblResultCount.Text = _results.Count == 0 ? "Henüz tahmin yapılmadı." : $"{_results.Count} tahmin sonucu listede.";

            if (_busy)
            {
                lblState.Text = "● " + _busyText;
                lblState.ForeColor = Color.FromArgb(243, 156, 18);
            }
            else if (ready)
            {
                lblState.Text = "● MODEL HAZIR";
                lblState.ForeColor = Color.FromArgb(46, 204, 113);
            }
            else
            {
                lblState.Text = "● MODEL YOK";
                lblState.ForeColor = Color.FromArgb(231, 76, 60);
            }
        }

        private static void SetButton(Button button, bool enabled)
        {
            button.Enabled = enabled;
            button.BackColor = enabled && button.Tag is Color color ? color : DisabledColor;
        }

        private void SetStatus(string message) => lblStatus.Text = message;

        private void ShowError(string message, string title) =>
            MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

        private void ShowWarning(string message, string title) =>
            MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private void OpenWithShell(string target)
        {
            try
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
            {
                ShowError("Açılamadı:\n" + target + "\n\n" + ex.Message, "Hata");
            }
        }
    }
}