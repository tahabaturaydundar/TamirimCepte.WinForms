# Tamirim Cepte Yönetimi - Windows Forms

Modern görünümlü Windows Forms istemcisi. Visual Studio 2022 ve .NET Framework 4.8 hedefler. Harici NuGet paketi gerektirmez.

## Açma
1. `TamirimCepte.WinForms.sln` dosyasını Visual Studio'da açın.
2. `App.config` içindeki `ServiceUrl` değerini kendi ASMX adresinizle değiştirin. Örnek: `http://localhost:51432/Service.asmx`.
3. WebService projesini IIS Express ile başlatın, ardından WinForms projesini çalıştırın.

## Önemli entegrasyon notu
Bu arşivde bulunan önceki WebService kaynak kodunda `Ping`, `GetUserByEmail`, `GetCustomerTickets`, `GetTechnicianTickets` ve `InsertUser` metodları bulunuyor; `Login` metodu bulunmuyor. Bu nedenle arayüz ve istemci, aşağıdaki SOAP sözleşmesine göre hazırlanmıştır fakat gerçek kullanıcı girişi için ASMX servisine `Login(string userName, string password)` metodu eklenmelidir. Servis tarafı hazır olmadan giriş ekranının gerçek kimlik doğrulaması başarılı olamaz. Uygulama bu durumda hata mesajını gösterir, yerel/demo giriş yapmaz.

Beklenen `Login` dönüş tipi `LoginResult` benzeri bir sınıftır ve şu alanları içerir:
- `Success` (bool)
- `UserId` (int)
- `UserName` (string)
- `FullName` (string)
- `RoleName` (string)
- `Message` (string)

SOAP namespace varsayımı `http://tempuri.org/` şeklindedir. Servisiniz farklı namespace kullanıyorsa `Services/ServiceClient.cs` içindeki SOAPAction ve XML namespace güncellenmelidir.

## Güvenlik
- Parolalar düz metin olarak veritabanında saklanmamalı; `PBKDF2` gibi uygun bir yöntemle doğrulanmalıdır.
- Üretim ortamında HTTPS kullanın.
- Gerçek parola veya gizli anahtarları kaynak koda eklemeyin.
- Giriş sonrası yetki kontrolünü yalnızca arayüzde değil, servis tarafında her korunan işlemde uygulayın.

## Ekranlar
- Giriş ekranı
- Kontrol merkezi / gösterge paneli
- Servis kayıtları, cihazlar, kullanıcılar ve ayarlar için gezinme öğeleri

Gösterge panelindeki istatistikler şu aşamada yer tutucudur; canlı değerler için servis metodlarının bağlanması gerekir.
