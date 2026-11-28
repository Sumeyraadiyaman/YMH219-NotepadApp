namespace YMH219_NotepadApp
{
    // Ana pencere: not listesi, arama/filtre, not düzenleme alanı, menü ve butonlar.
    // Arayüz kodla oluşturulmuştur (BuildUi metodu).
    public class MainForm : Form
    {
        // Pembe - mint renk paleti
        private static readonly Color BackgroundColor = Color.FromArgb(253, 246, 249);
        private static readonly Color PinkColor = Color.FromArgb(236, 64, 122);
        private static readonly Color MintColor = Color.FromArgb(38, 166, 154);
        private static readonly Color RedColor = Color.FromArgb(239, 83, 80);
        private static readonly Color LavenderColor = Color.FromArgb(171, 130, 220);
        private static readonly Color DisabledColor = Color.FromArgb(215, 215, 215);
        private static readonly Color TextColor = Color.FromArgb(55, 45, 50);

        private const string AllCategories = "Tüm kategoriler";

        private readonly NoteRepository repository = new NoteRepository(NoteRepository.DefaultFilePath);

        // Otomatik kaydetme: yazmayı bıraktıktan 1,5 saniye sonra kaydeder
        private readonly System.Windows.Forms.Timer autoSaveTimer = new System.Windows.Forms.Timer { Interval = 1500 };

        private Note? currentNote;        // Düzenlenen not (null = henüz kaydedilmemiş yeni not)
        private bool isDirty = false;     // Kaydedilmemiş değişiklik var mı?
        private bool isLoadingEditor = false; // Not editöre yüklenirken "değişti" sayılmasın
        private bool isRefreshingList = false; // Liste yenilenirken seçim olayı çalışmasın

        private TextBox txtSearch = null!;
        private ComboBox cmbFilter = null!;
        private ListBox lstNotes = null!;
        private Label lblCount = null!;
        private TextBox txtTitle = null!;
        private ComboBox cmbCategory = null!;
        private Button btnBold = null!;
        private Button btnItalic = null!;
        private Button btnUnderline = null!;
        private Label lblDates = null!;
        private RichTextBox rtbContent = null!;
        private Button btnNew = null!;
        private Button btnSave = null!;
        private Button btnDelete = null!;
        private Button btnExport = null!;
        private CheckBox chkAutoSave = null!;
        private Label lblStatus = null!;

        public MainForm()
        {
            BuildUi();

            // Buton olayları
            btnNew.Click += (s, e) => NewNote();
            btnSave.Click += (s, e) => SaveCurrentNote(showMessage: true);
            btnDelete.Click += (s, e) => DeleteCurrentNote();
            btnExport.Click += (s, e) => ExportCurrentNote();
            btnBold.Click += (s, e) => ToggleStyle(FontStyle.Bold);
            btnItalic.Click += (s, e) => ToggleStyle(FontStyle.Italic);
            btnUnderline.Click += (s, e) => ToggleStyle(FontStyle.Underline);

            // Liste, arama ve filtre
            lstNotes.SelectedIndexChanged += LstNotes_SelectedIndexChanged;
            txtSearch.TextChanged += (s, e) => RefreshList();
            cmbFilter.SelectedIndexChanged += (s, e) => RefreshList();

            // Düzenleme alanındaki her değişiklik notu "kaydedilmedi" yapar
            txtTitle.TextChanged += (s, e) => MarkDirty();
            cmbCategory.TextChanged += (s, e) => MarkDirty();
            rtbContent.TextChanged += (s, e) => MarkDirty();

            autoSaveTimer.Tick += AutoSaveTimer_Tick;
            Load += (s, e) => CreateBackground(); // Kontroller son boyutlarını aldıktan sonra çizilir
            Shown += (s, e) => LoadNotes();
            FormClosing += MainForm_FormClosing;
        }

        #region Dosyadan yükleme

        // Notları JSON dosyasından yükler (açılışta ve "Yeniden Yükle" menüsünde)
        private void LoadNotes()
        {
            LoadResult result;
            try
            {
                result = repository.Load();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                SetStatus("Notlar yüklenemedi", RedColor);
                MessageBox.Show($"Not dosyası okunamadı.\n\n{repository.FilePath}\n\nAyrıntı: {ex.Message}",
                    "Yükleme hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ClearEditor();
                RefreshAll();
                return;
            }

            ClearEditor();
            RefreshAll();

            switch (result)
            {
                case LoadResult.Success:
                    SetStatus($"{repository.Notes.Count} not yüklendi: {repository.FilePath}", MintColor);
                    break;

                case LoadResult.FileNotFound:
                    SetStatus("Henüz kayıtlı not yok. \"Yeni Not\" ile başlayabilirsiniz.", TextColor);
                    break;

                case LoadResult.Corrupted:
                    SetStatus("Not dosyası bozuktu; yedeği alındı ve boş listeyle başlandı.", RedColor);
                    MessageBox.Show(
                        "Not dosyası bozuk olduğu için okunamadı.\n\n" +
                        "Dosyanın bir yedeği \"notlar.bozuk_...json\" adıyla aynı klasöre kaydedildi. " +
                        "Uygulama boş bir not listesiyle açıldı.",
                        "Bozuk dosya", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    break;
            }
        }

        #endregion

        #region Not işlemleri

        // Editörü temizleyip yeni not yazmaya hazırlar
        private void NewNote()
        {
            if (!ConfirmDiscardChanges())
                return;

            ClearEditor();
            SelectInList(null);
            txtTitle.Focus();
            SetStatus("Yeni not. Başlık ve içerik yazıp \"Kaydet\"e basın.", TextColor);
        }

        // Editördeki notu listeye ekler veya günceller, sonra dosyaya kaydeder
        private bool SaveCurrentNote(bool showMessage)
        {
            string title = txtTitle.Text.Trim();
            if (title.Length == 0)
            {
                if (showMessage)
                {
                    MessageBox.Show("Lütfen notun başlığını yazın.", "Başlık eksik",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtTitle.Focus();
                }
                return false;
            }

            if (currentNote == null)
                currentNote = repository.Add(title, rtbContent.Text, rtbContent.Rtf ?? "", cmbCategory.Text);
            else
                repository.Update(currentNote, title, rtbContent.Text, rtbContent.Rtf ?? "", cmbCategory.Text);

            if (!SaveToFile())
                return false;

            isDirty = false;
            autoSaveTimer.Stop();
            RefreshAll();
            ShowDates();
            UpdateControls();
            SetStatus($"\"{currentNote.Title}\" kaydedildi ({DateTime.Now:HH:mm:ss}).", MintColor);
            return true;
        }

        private void DeleteCurrentNote()
        {
            if (currentNote == null)
                return;

            DialogResult answer = MessageBox.Show(
                $"\"{currentNote.Title}\" notu silinecek. Emin misiniz?",
                "Notu sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            string title = currentNote.Title;
            repository.Remove(currentNote);
            SaveToFile();

            ClearEditor();
            RefreshAll();
            SetStatus($"\"{title}\" silindi.", TextColor);
        }

        // Seçili notu .txt dosyası olarak dışa aktarır
        private void ExportCurrentNote()
        {
            // Kaydedilmemiş değişiklik varsa önce kaydet ki dışa aktarılan hali güncel olsun
            if ((currentNote == null || isDirty) && !SaveCurrentNote(showMessage: true))
                return;

            if (currentNote == null)
                return;

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Notu .txt olarak dışa aktar",
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = MakeSafeFileName(currentNote.Title) + ".txt"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                NoteRepository.ExportToText(currentNote, dialog.FileName);
                SetStatus("Dışa aktarıldı: " + dialog.FileName, MintColor);
                MessageBox.Show("Not dışa aktarıldı:\n" + dialog.FileName, "Başarılı",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Dosya yazılamadı.\n\nAyrıntı: " + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Bütün notları JSON dosyasına yazar; başarısız olursa kullanıcıya bildirir
        private bool SaveToFile()
        {
            try
            {
                repository.Save();
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                SetStatus("Notlar dosyaya kaydedilemedi!", RedColor);
                MessageBox.Show($"Notlar dosyaya kaydedilemedi.\n\n{repository.FilePath}\n\nAyrıntı: {ex.Message}",
                    "Kaydetme hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Listeden bir not seçildiğinde editöre yükle
        private void LstNotes_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (isRefreshingList)
                return;

            if (lstNotes.SelectedItem is not Note selected || selected == currentNote)
                return;

            if (!ConfirmDiscardChanges())
            {
                SelectInList(currentNote); // Vazgeçildiyse eski seçime dön
                return;
            }

            ShowNote(selected);
        }

        // Kaydedilmemiş değişiklik varsa sorar. true = devam edilebilir.
        private bool ConfirmDiscardChanges()
        {
            if (!isDirty)
                return true;

            DialogResult answer = MessageBox.Show(
                "Kaydedilmemiş değişiklikler var. Kaydedilsin mi?",
                "Kaydedilmemiş değişiklik", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

            if (answer == DialogResult.Cancel)
                return false;

            if (answer == DialogResult.Yes)
                return SaveCurrentNote(showMessage: true);

            isDirty = false; // "Hayır": değişiklikler bırakılır
            return true;
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (!ConfirmDiscardChanges())
                e.Cancel = true; // Kullanıcı vazgeçti, pencere kapanmasın
            else
                autoSaveTimer.Stop();
        }

        #endregion

        #region Otomatik kaydetme ve biçimlendirme

        // Düzenleme alanında bir şey değişti
        private void MarkDirty()
        {
            if (isLoadingEditor)
                return;

            isDirty = true;
            UpdateControls();

            if (chkAutoSave.Checked)
            {
                // Her tuşta zamanlayıcıyı baştan başlat: yazmayı bırakınca kaydedilir
                autoSaveTimer.Stop();
                autoSaveTimer.Start();
                SetStatus("Değişiklikler birazdan otomatik kaydedilecek...", Color.DimGray);
            }
            else
            {
                SetStatus("Kaydedilmemiş değişiklikler var.", Color.DarkOrange);
            }
        }

        private void AutoSaveTimer_Tick(object? sender, EventArgs e)
        {
            autoSaveTimer.Stop();

            if (isDirty && txtTitle.Text.Trim().Length > 0)
                SaveCurrentNote(showMessage: false);
            else if (isDirty)
                SetStatus("Otomatik kaydetme için başlık gerekli.", Color.DarkOrange);
        }

        // Seçili yazıyı kalın / italik / altı çizili yapar veya geri alır
        private void ToggleStyle(FontStyle style)
        {
            Font current = rtbContent.SelectionFont ?? rtbContent.Font; // Karışık seçimde null gelebilir
            rtbContent.SelectionFont = new Font(current, current.Style ^ style); // ^ : varsa kaldır, yoksa ekle
            rtbContent.Focus();
            MarkDirty();
        }

        #endregion

        #region Liste ve editör

        private void RefreshAll()
        {
            RefreshCategories();
            RefreshList();
        }

        // Arama ve kategori filtresine göre listeyi yeniler
        private void RefreshList()
        {
            string? category = cmbFilter.SelectedItem as string;
            if (category == AllCategories)
                category = null;

            List<Note> filtered = repository.Filter(txtSearch.Text.Trim(), category);

            isRefreshingList = true;
            lstNotes.BeginUpdate();
            lstNotes.Items.Clear();
            foreach (Note note in filtered)
                lstNotes.Items.Add(note);
            lstNotes.EndUpdate();
            isRefreshingList = false;

            SelectInList(currentNote);
            lblCount.Text = $"{filtered.Count} / {repository.Notes.Count} not gösteriliyor";
        }

        // Kategori listelerini (filtre ve not kategorisi) günceller
        private void RefreshCategories()
        {
            string? selectedFilter = cmbFilter.SelectedItem as string;
            List<string> categories = repository.GetCategories();

            cmbFilter.Items.Clear();
            cmbFilter.Items.Add(AllCategories);
            foreach (string c in categories)
                cmbFilter.Items.Add(c);

            int index = selectedFilter == null ? 0 : cmbFilter.Items.IndexOf(selectedFilter);
            cmbFilter.SelectedIndex = index >= 0 ? index : 0;

            // Not kategorisi kutusu: yazılan metin korunsun
            bool wasLoading = isLoadingEditor;
            isLoadingEditor = true;
            string text = cmbCategory.Text;
            cmbCategory.Items.Clear();
            foreach (string c in categories.Union(new[] { "Genel", "Ders", "Kişisel", "Yapılacaklar" }).OrderBy(c => c))
                cmbCategory.Items.Add(c);
            if (cmbCategory.Text != text)
                cmbCategory.Text = text; // Sadece değiştiyse yaz (imleç yerinden oynamasın)
            isLoadingEditor = wasLoading;
        }

        // Listede notu seçili gösterir (seçim olayını tetiklemeden)
        private void SelectInList(Note? note)
        {
            isRefreshingList = true;
            if (note == null)
                lstNotes.ClearSelected();
            else
                lstNotes.SelectedItem = note;
            isRefreshingList = false;
        }

        // Notu editöre yükler
        private void ShowNote(Note note)
        {
            autoSaveTimer.Stop();
            isLoadingEditor = true;

            currentNote = note;
            txtTitle.Text = note.Title;
            cmbCategory.Text = note.Category;

            // Biçimli içerik varsa onu, yoksa (veya bozuksa) düz metni göster
            try
            {
                if (!string.IsNullOrEmpty(note.RichContent))
                    rtbContent.Rtf = note.RichContent;
                else
                    rtbContent.Text = note.Content;
            }
            catch (ArgumentException)
            {
                rtbContent.Text = note.Content;
            }

            isLoadingEditor = false;
            isDirty = false;
            ShowDates();
            UpdateControls();
            SetStatus($"\"{note.Title}\" açıldı.", TextColor);
        }

        private void ClearEditor()
        {
            autoSaveTimer.Stop();
            isLoadingEditor = true;

            currentNote = null;
            txtTitle.Clear();
            cmbCategory.Text = "Genel";
            rtbContent.Clear();

            isLoadingEditor = false;
            isDirty = false;
            ShowDates();
            UpdateControls();
        }

        // Oluşturma / düzenleme tarihlerini gösterir
        private void ShowDates()
        {
            lblDates.Text = currentNote == null
                ? "Yeni not (henüz kaydedilmedi)"
                : $"Oluşturma: {currentNote.CreatedAt:dd.MM.yyyy HH:mm}   ·   Son düzenleme: {currentNote.ModifiedAt:dd.MM.yyyy HH:mm}";
        }

        private void UpdateControls()
        {
            btnDelete.Enabled = currentNote != null;
            btnExport.Enabled = currentNote != null || txtTitle.Text.Trim().Length > 0;
            btnSave.Text = isDirty ? "Kaydet *" : "Kaydet";
        }

        private void SetStatus(string text, Color color)
        {
            lblStatus.Text = "Durum: " + text;
            lblStatus.ForeColor = color;
        }

        // Dosya adında kullanılamayan karakterleri temizler
        private static string MakeSafeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string safe = new string(name.Where(c => !invalid.Contains(c)).ToArray()).Trim();
            return safe.Length > 0 ? safe : "not";
        }

        #endregion

        #region Arayüz

        private void BuildUi()
        {
            Text = "Not Defteri";
            ClientSize = new Size(1000, 600);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BackgroundColor;
            Font = new Font("Segoe UI", 9.5F);
            DoubleBuffered = true;


            MenuStrip menu = BuildMenu();

            // Sol taraf: arama, filtre, liste
            Label lblSearch = new Label { Text = "Ara:", Location = new Point(15, 42), AutoSize = true };
            txtSearch = new TextBox { Location = new Point(55, 38), Width = 260, PlaceholderText = "Başlık veya içerikte ara..." };
            cmbFilter = new ComboBox { Location = new Point(15, 72), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };

            lstNotes = new ListBox
            {
                Location = new Point(15, 105),
                Size = new Size(300, 420),
                BorderStyle = BorderStyle.FixedSingle,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 10F),
                IntegralHeight = false
            };
            lblCount = new Label { Location = new Point(15, 532), AutoSize = true, ForeColor = Color.DimGray };

            // Sağ taraf: başlık, kategori, biçim, içerik
            Label lblTitle = new Label { Text = "Başlık:", Location = new Point(330, 42), AutoSize = true, ForeColor = PinkColor, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            txtTitle = new TextBox { Location = new Point(390, 38), Width = 330, MaxLength = 100 };
            Label lblCategory = new Label { Text = "Kategori:", Location = new Point(735, 42), AutoSize = true, ForeColor = MintColor, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) };
            cmbCategory = new ComboBox { Location = new Point(810, 38), Width = 175, DropDownStyle = ComboBoxStyle.DropDown };

            btnBold = CreateFormatButton("K", FontStyle.Bold, new Point(330, 70), "Kalın (Ctrl+B)");
            btnItalic = CreateFormatButton("İ", FontStyle.Italic, new Point(368, 70), "İtalik (Ctrl+I)");
            btnUnderline = CreateFormatButton("A", FontStyle.Underline, new Point(406, 70), "Altı çizili (Ctrl+U)");
            lblDates = new Label { Location = new Point(455, 77), AutoSize = true, ForeColor = Color.DimGray };

            rtbContent = new RichTextBox
            {
                Location = new Point(330, 105),
                Size = new Size(655, 380),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 11F),
                AcceptsTab = true
            };

            btnNew = CreateButton("+ Yeni Not", PinkColor, new Point(330, 495));
            btnSave = CreateButton("Kaydet", MintColor, new Point(495, 495));
            btnDelete = CreateButton("Sil", RedColor, new Point(660, 495));
            btnExport = CreateButton(".txt Dışa Aktar", LavenderColor, new Point(825, 495));

            chkAutoSave = new CheckBox
            {
                Text = "Otomatik kaydet (yazmayı bırakınca)",
                Location = new Point(330, 538),
                AutoSize = true,
                Checked = true,
                ForeColor = PinkColor,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            lblStatus = new Label
            {
                Location = new Point(15, 568),
                Size = new Size(970, 25),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = TextColor,
                Text = "Durum: Başlatılıyor..."
            };

            Controls.AddRange(new Control[]
            {
                lblSearch, txtSearch, cmbFilter, lstNotes, lblCount,
                lblTitle, txtTitle, lblCategory, cmbCategory,
                btnBold, btnItalic, btnUnderline, lblDates, rtbContent,
                btnNew, btnSave, btnDelete, btnExport, chkAutoSave, lblStatus
            });

            // Yazıların arkasında düz renk kutu kalmasın, desen görünsün
            foreach (Control control in Controls)
            {
                if (control is Label || control is CheckBox)
                    control.BackColor = Color.Transparent;
            }

            // Menü en son eklenir ki pencerenin en üstüne yerleşsin
            Controls.Add(menu);
            MainMenuStrip = menu;
        }

        // Dosya ve Biçim menüleri (kısayol tuşlarıyla)
        private MenuStrip BuildMenu()
        {
            MenuStrip menu = new MenuStrip { BackColor = Color.FromArgb(252, 236, 242) };

            ToolStripMenuItem fileMenu = new ToolStripMenuItem("Dosya");
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("Yeni Not", null, (s, e) => NewNote(), Keys.Control | Keys.N));
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("Kaydet", null, (s, e) => SaveCurrentNote(showMessage: true), Keys.Control | Keys.S));
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("Notları Yeniden Yükle", null, (s, e) =>
            {
                if (ConfirmDiscardChanges())
                    LoadNotes();
            }, Keys.F5));
            fileMenu.DropDownItems.Add(new ToolStripMenuItem(".txt Olarak Dışa Aktar", null, (s, e) => ExportCurrentNote(), Keys.Control | Keys.E));
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("Not Klasörünü Aç", null, (s, e) => OpenNotesFolder()));
            fileMenu.DropDownItems.Add(new ToolStripMenuItem("Çıkış", null, (s, e) => Close()));

            ToolStripMenuItem formatMenu = new ToolStripMenuItem("Biçim");
            formatMenu.DropDownItems.Add(new ToolStripMenuItem("Kalın", null, (s, e) => ToggleStyle(FontStyle.Bold), Keys.Control | Keys.B));
            formatMenu.DropDownItems.Add(new ToolStripMenuItem("İtalik", null, (s, e) => ToggleStyle(FontStyle.Italic), Keys.Control | Keys.I));
            formatMenu.DropDownItems.Add(new ToolStripMenuItem("Altı Çizili", null, (s, e) => ToggleStyle(FontStyle.Underline), Keys.Control | Keys.U));

            menu.Items.Add(fileMenu);
            menu.Items.Add(formatMenu);
            return menu;
        }

        // Desenli arka planı bir kez çizer; yazıların ve kutuların arkası boş bırakılır
        private void CreateBackground()
        {
            List<Rectangle> avoidAreas = Controls.Cast<Control>()
                .Where(c => c is not MenuStrip)
                .Select(c => Rectangle.Inflate(c.Bounds, 4, 4))
                .ToList();

            Image? old = BackgroundImage;
            BackgroundImage = PinkBackground.Create(ClientSize, avoidAreas);
            BackgroundImageLayout = ImageLayout.None;
            old?.Dispose();
        }

        private void OpenNotesFolder()
        {
            try
            {
                string folder = Path.GetDirectoryName(repository.FilePath) ?? "";
                Directory.CreateDirectory(folder);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Klasör açılamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Düz, renkli bir buton oluşturur; pasifken otomatik griye döner
        private static Button CreateButton(string text, Color color, Point location)
        {
            Button button = new Button
            {
                Text = text,
                Location = location,
                Size = new Size(155, 36),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = color,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.EnabledChanged += (s, e) => button.BackColor = button.Enabled ? color : DisabledColor;
            return button;
        }

        // Küçük biçim butonu (K / İ / A)
        private Button CreateFormatButton(string text, FontStyle style, Point location, string tooltip)
        {
            Button button = new Button
            {
                Text = text,
                Location = location,
                Size = new Size(32, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 10F, style),
                Cursor = Cursors.Hand,
                TabStop = false // Tıklanınca odak metin kutusundan kaçmasın
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(230, 200, 215);

            ToolTip tip = new ToolTip();
            tip.SetToolTip(button, tooltip);
            return button;
        }

        #endregion
    }
}
