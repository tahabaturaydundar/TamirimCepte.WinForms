# ASMX Login metodu entegrasyonu

Windows Forms istemcisi `POST Service.asmx` ile SOAP 1.1 çağrısı yapar:

- SOAPAction: `http://tempuri.org/Login`
- Metot: `Login(string userName, string password)`
- Beklenen cevap: `LoginResult` nesnesi

`LoginResult` alanları: `Success`, `UserId`, `UserName`, `FullName`, `RoleName`, `Message`.

Servis, kullanıcı adına göre hesabı bulmalı, `IsActive` kontrolü yapmalı, gönderilen parolayı `PasswordHash` ile güvenli biçimde doğrulamalı ve hatalı kullanıcı/parola durumunda ayrıntı sızdırmayan genel hata dönmelidir. Parolayı SQL sorgusuna düz metin olarak göndermeyin veya veritabanında düz metin saklamayın.

Bu sözleşme istemcinin beklediği formattır; var olan WebService'e kendiliğinden metot eklemez.
