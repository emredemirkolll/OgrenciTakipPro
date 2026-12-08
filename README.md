\# Öğrenci Takip ve Koçluk Sistemi (v1.0)



Sınav hazırlık süreçleri için geliştirilmiş; çalışma planı, deneme analizi, yerel eğitim materyali yönetimi ve yapay zekâ destekli soru üretimi sunan C# Windows Forms masaüstü uygulaması.



\## Mimari ve Teknoloji Yığını

\- \*\*Dil \& Çerçeve:\*\* C# / .NET 10 Windows Forms + DevExpress WinForms

\- \*\*Mimari:\*\* 3 Katmanlı Mimari (`UI`, `Business`, `Data`)

\- \*\*Veritabanı:\*\* SQLite + Entity Framework Core

\- \*\*Yapay Zekâ:\*\* HttpClient tabanlı yapılandırılmış JSON soru üretim motoru



\## Kurulum ve Yapılandırma

1\. `appsettings.example.json` dosyasını kopyalayarak adını `appsettings.json` yapın ve kendi AI API anahtarınızı ekleyin.

2\. İlk çalıştırmada EF Core migration ile yerel `.db` veritabanı otomatik oluşturulur.

3\. Yedekleme için `.db` dosyası ile `ContentStorage/` klasörü birlikte yedeklenmelidir.

