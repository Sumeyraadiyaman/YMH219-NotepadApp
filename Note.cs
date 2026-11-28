namespace YMH219_NotepadApp
{
    // Tek bir not. JSON'a bu sınıfın özellikleri yazılır.
    public class Note
    {
        // Her notun benzersiz kimliği (aynı başlıklı iki not karışmasın diye)
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Title { get; set; } = "";

        // Düz metin içerik: arama ve .txt dışa aktarma için
        public string Content { get; set; } = "";

        // Biçimli içerik (kalın, italik, renk...) RTF olarak saklanır
        public string RichContent { get; set; } = "";

        public string Category { get; set; } = "Genel";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime ModifiedAt { get; set; } = DateTime.Now;

        // Notun başlığında veya içeriğinde aranan kelime geçiyor mu? (büyük/küçük harf fark etmez)
        public bool Matches(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
                return true;

            return Title.Contains(searchText, StringComparison.CurrentCultureIgnoreCase)
                || Content.Contains(searchText, StringComparison.CurrentCultureIgnoreCase);
        }

        // .txt dışa aktarma için düz metin hali
        public string ToPlainText()
        {
            return $"{Title}{Environment.NewLine}" +
                   $"Kategori: {Category}{Environment.NewLine}" +
                   $"Oluşturulma: {CreatedAt:dd.MM.yyyy HH:mm}{Environment.NewLine}" +
                   $"Son düzenleme: {ModifiedAt:dd.MM.yyyy HH:mm}{Environment.NewLine}" +
                   $"{new string('-', 40)}{Environment.NewLine}" +
                   Content;
        }

        // Not listesinde görünen hali
        public override string ToString()
        {
            string title = string.IsNullOrWhiteSpace(Title) ? "(Başlıksız)" : Title;
            return $"{title}   [{Category}]";
        }
    }
}
