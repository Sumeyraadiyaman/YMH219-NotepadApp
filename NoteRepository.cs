using System.Text;
using System.Text.Json;

namespace YMH219_NotepadApp
{
    // Notları bir List<Note> içinde tutan ve JSON dosyasına kaydedip yükleyen sınıf
    public class NoteRepository
    {
        private readonly List<Note> notes = new List<Note>();

        // JSON çıktısı okunabilir (girintili) olsun
        private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public string FilePath { get; }

        // Dışarıya sadece okunabilir liste veriyoruz; ekleme/silme bu sınıfın metotlarıyla yapılır
        public IReadOnlyList<Note> Notes => notes;

        public NoteRepository(string filePath)
        {
            FilePath = filePath;
        }

        // Varsayılan konum: Belgeler\YMH219-NotepadApp\notlar.json
        public static string DefaultFilePath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YMH219-NotepadApp", "notlar.json");

        public Note Add(string title, string content, string richContent, string category)
        {
            Note note = new Note
            {
                Title = title.Trim(),
                Content = content,
                RichContent = richContent,
                Category = NormalizeCategory(category)
            };

            notes.Add(note);
            return note;
        }

        public void Update(Note note, string title, string content, string richContent, string category)
        {
            note.Title = title.Trim();
            note.Content = content;
            note.RichContent = richContent;
            note.Category = NormalizeCategory(category);
            note.ModifiedAt = DateTime.Now; // Düzenleme tarihi güncellenir
        }

        public bool Remove(Note note)
        {
            return notes.Remove(note);
        }

        // Arama ve kategori filtresine uyan notlar, en son düzenlenen en üstte
        public List<Note> Filter(string searchText, string? category)
        {
            return notes
                .Where(n => n.Matches(searchText))
                .Where(n => category == null || n.Category == category)
                .OrderByDescending(n => n.ModifiedAt)
                .ToList();
        }

        // Kullanılan bütün kategoriler (alfabetik)
        public List<string> GetCategories()
        {
            return notes.Select(n => n.Category).Distinct().OrderBy(c => c).ToList();
        }

        // Notları JSON olarak kaydeder.
        // Önce geçici dosyaya yazılır, sonra asıl dosyanın yerine konur;
        // böylece yazma yarıda kesilse bile eski notlar bozulmaz.
        public void Save()
        {
            string? folder = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            string json = JsonSerializer.Serialize(notes, jsonOptions);
            string tempPath = FilePath + ".tmp";

            File.WriteAllText(tempPath, json, Encoding.UTF8);
            File.Move(tempPath, FilePath, overwrite: true);
        }

        // Notları JSON dosyasından yükler. Sonuç kullanıcıya gösterilecek bilgiyi içerir.
        public LoadResult Load()
        {
            notes.Clear();

            if (!File.Exists(FilePath))
                return LoadResult.FileNotFound; // İlk açılış: henüz kayıt yok

            try
            {
                string json = File.ReadAllText(FilePath, Encoding.UTF8);

                if (string.IsNullOrWhiteSpace(json))
                    return LoadResult.Success;

                List<Note>? loaded = JsonSerializer.Deserialize<List<Note>>(json, jsonOptions);
                if (loaded != null)
                    notes.AddRange(loaded.Where(n => n != null));

                return LoadResult.Success;
            }
            catch (JsonException)
            {
                // Dosya bozuk: üzerine yazıp kaybetmemek için yedeğini al
                BackupCorruptFile();
                return LoadResult.Corrupted;
            }
        }

        // Bozuk dosyayı notlar.bozuk_YYYYMMDD_HHMMSS.json adıyla saklar
        private void BackupCorruptFile()
        {
            try
            {
                string backup = Path.Combine(
                    Path.GetDirectoryName(FilePath) ?? "",
                    $"notlar.bozuk_{DateTime.Now:yyyyMMdd_HHmmss}.json");
                File.Copy(FilePath, backup, overwrite: true);
            }
            catch (IOException)
            {
                // Yedek alınamazsa da uygulama çalışmaya devam etsin
            }
        }

        // Tek bir notu .txt olarak dışa aktarır
        public static void ExportToText(Note note, string path)
        {
            File.WriteAllText(path, note.ToPlainText(), Encoding.UTF8);
        }

        private static string NormalizeCategory(string category)
        {
            return string.IsNullOrWhiteSpace(category) ? "Genel" : category.Trim();
        }
    }

    // Yükleme işleminin sonucu
    public enum LoadResult
    {
        Success,       // Notlar yüklendi
        FileNotFound,  // Dosya yok (ilk açılış)
        Corrupted      // Dosya bozuk, yedeği alındı
    }
}
