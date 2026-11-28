# YMH219 - Notepad App

Nesne Tabanlı Programlama (YMH219) dersi kapsamında geliştirilmiş bir **not defteri** uygulamasıdır. Kullanıcı başlık ve içerikten oluşan notlar ekleyebilir, düzenleyebilir, silebilir ve arayabilir. Notlar **JSON** biçiminde bir dosyaya serileştirilerek kaydedilir ve uygulama açıldığında otomatik olarak geri yüklenir; uygulama kapatılıp açılsa bile notlar korunur.

## Kullanılan Teknolojiler

- C# / .NET 10
- Windows Forms (`MenuStrip`, `ListBox`, `RichTextBox`, `ComboBox`, `Timer`)
- `System.IO` (`File`, `Directory`, `Path`) ile dosya işlemleri
- `System.Text.Json` ile serileştirme
- LINQ ile arama, filtreleme ve sıralama
- Ek NuGet paketi kullanılmamıştır

## Kurulum ve Çalıştırma

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/Sumeyraadiyaman/YMH219-NotepadApp.git
   ```
2. `YMH219-NotepadApp.slnx` dosyasını Visual Studio ile açın.
3. `F5` ile çalıştırın.

Notlar şu dosyada saklanır: `Belgeler\YMH219-NotepadApp\notlar.json`
(**Dosya → Not Klasörünü Aç** menüsüyle bu klasöre ulaşılabilir.)

## Özellikler

**Temel işlevler**
- Not **ekleme, listeleme, düzenleme ve silme** (silmeden önce onay istenir)
- Her not için **oluşturma ve son düzenleme tarihi** tutulur ve gösterilir.
- Notlar **JSON** dosyasına kaydedilir, açılışta otomatik yüklenir.
- Seçili notu **.txt olarak dışa aktarma** (başlık, kategori ve tarihlerle birlikte)
- Kaydedilmemiş değişiklik varsa başka nota geçerken veya uygulamayı kapatırken kullanıcıya sorulur.

**Ek özellikler**
- **Arama:** Başlıkta veya içerikte arama (büyük/küçük harf duyarsız)
- **Kategori desteği:** Her nota kategori verilebilir, listede kategoriye göre filtrelenebilir.
- **Otomatik kaydetme:** Açıksa, yazmayı bıraktıktan 1,5 saniye sonra not kendiliğinden kaydedilir.
- **Zengin metin:** Kalın / İtalik / Altı çizili biçimlendirme (biçim RTF olarak saklanır)
- **Desenli arka plan:** Pembe zemin, kurdeleler ve çiçekler resim dosyası kullanılmadan GDI+ ile kodla çizilir (`PinkBackground`).
- **Kısayollar:** Ctrl+N (yeni), Ctrl+S (kaydet), Ctrl+E (dışa aktar), F5 (yeniden yükle), Ctrl+B / Ctrl+I / Ctrl+U (biçim)

**Hata yönetimi**
- Not dosyası yoksa (ilk açılış) uygulama boş listeyle açılır ve kullanıcıya bilgi verir.
- Dosya **bozuksa** uygulama kapanmaz: bozuk dosyanın yedeği `notlar.bozuk_<tarih>.json` adıyla alınır ve kullanıcı uyarılır.
- Okuma/yazma hatalarında (izin yok, dosya kilitli vb.) anlaşılır hata mesajı gösterilir.
- Kayıt önce geçici dosyaya yazılıp sonra asıl dosyanın yerine konur; yazma yarıda kesilse bile eski notlar bozulmaz.

## Sınıf Yapısı

| Sınıf | Sorumluluğu |
|---|---|
| `Note` | Tek bir not: kimlik (`Guid`), başlık, düz ve biçimli içerik, kategori, oluşturma/düzenleme tarihi; arama eşleşmesi ve düz metin çıktısı |
| `NoteRepository` | Notları `List<Note>` içinde yönetir; ekleme, güncelleme, silme, filtreleme; JSON kaydetme/yükleme; `.txt` dışa aktarma |
| `LoadResult` | Yükleme sonucunu belirten enum (`Success`, `FileNotFound`, `Corrupted`) |
| `PinkBackground` | Pencerenin desenli arka planını (pembe geçiş, kurdele, çiçek, parıltı) kodla çizer |
| `MainForm` | Arayüz ve kullanıcı etkileşimi |

Dosya ve serileştirme işlemleri `NoteRepository` içindedir; arayüz yalnızca bu sınıfın metotlarını çağırır. Dışarıya notlar `IReadOnlyList<Note>` olarak verilir, böylece liste yalnızca sınıfın kendi metotlarıyla değiştirilebilir.

## Örnek JSON

```json
[
  {
    "Id": "3f2b8c1e-5a7d-4e2b-9c11-8d6f0a2b4c3e",
    "Title": "Alışveriş",
    "Content": "Süt, ekmek, yumurta",
    "RichContent": "{\\rtf1 ...}",
    "Category": "Kişisel",
    "CreatedAt": "2026-11-28T17:30:00",
    "ModifiedAt": "2026-11-28T17:45:12"
  }
]
```

## Ekran Görüntüleri

**Not listesi ve düzenleme**

![Ana ekran](screenshots/ana-ekran.png)

**Arama / kategori filtresi ve .txt dışa aktarma**

![Arama ve dışa aktarma](screenshots/arama-disa-aktarma.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- Tüm notlar tek bir JSON dosyasında tutulur; çok sayıda notta dosya büyür.
- Dışa aktarma yalnızca düz metin (.txt) olarak yapılır; biçimlendirme aktarılmaz.
- Aynı anda iki uygulama penceresi açılırsa son kaydeden diğerinin değişikliklerinin üzerine yazar.
- Geliştirme fikirleri: notları sabitleme, renk etiketleri, PDF olarak dışa aktarma.

## Öğrenci

- **Ad Soyad:** Sümeyra Adıyaman
- **Öğrenci No:** 250541012
