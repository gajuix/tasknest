# TaskNest Phase 1 — Öğrenme Rehberi

> Her şeyi neden böyle yaptığını anlaman için yazıldı. Mülakatta "AI yazdı" değil, "Ben yazdım, şunu düşünerek tasarladım" diyebilmek için.

---

## İçindekiler

1. [Solution Yapısı (5 Proje)](#1-solution-yapısı-5-proje--clean-architecture)
2. [Controller → Service → Repository Pattern](#2-controller--service--repository-pattern)
3. [Generic Repository + Unit of Work Pattern](#3-generic-repository--unit-of-work-pattern)
4. [Multi-Tenancy (Shared Database, Shared Schema)](#4-multi-tenancy-shared-database-shared-schema)
5. [Global Query Filter & HasQueryFilter Tek-Çağrı Kuralı](#5-global-query-filter--hasqueryfilter-tek-çağrı-kuralı)
6. [JWT Authentication (Access + Refresh Token)](#6-jwt-authentication-access--refresh-token)
7. [BCrypt Password Hashing](#7-bcrypt-password-hashing)
8. [Soft Delete + HardRemove Marker Pattern](#8-soft-delete--hardremove-marker-pattern)
9. [TenantProvider + TenantResolutionMiddleware](#9-tenantprovider--tenantresolutionmiddleware)
10. [FluentValidation + CascadeMode.Stop](#10-fluentvalidation--cascademodestop)
11. [AutoMapper + Profile Pattern](#11-automapper--profile-pattern)
12. [Global Exception Middleware + Domain Exceptions](#12-global-exception-middleware--domain-exceptions)
13. [Dependency Injection Lifetime'ları](#13-dependency-injection-lifetimeları)
14. [Unit Test vs Integration Test](#14-unit-test-vs-integration-test)
15. [Conventional Commits + Git Workflow](#15-conventional-commits--git-workflow)
16. [Mülakat Cheat Sheet](#-mülakat-cheat-sheet)

---

## 1. Solution Yapısı (5 Proje) — Clean Architecture

### 🎯 Ne yaptık?
Projeyi tek bir `.csproj`'a koymak yerine 5 ayrı projeye böldük: `Core`, `Application`, `Infrastructure`, `Api`, `Tests`. Bu yapıya **Clean Architecture** (ya da Onion Architecture) deniyor.

### 🤔 Neden böyle yaptık?

**Bağımlılık yönü şöyle:** `Api → Application → Core` ve `Infrastructure → Core`. Hiçbir ok tersine gitmiyor. `Core` hiç kimseye bağımlı değil.

Neden bu sıra önemli? Çünkü **değişim hızı katmana göre farklı.** Database'i SQL Server'dan PostgreSQL'e geçirirsen sadece `Infrastructure` değişir, `Core`'daki entity'lerin tek satırı değişmez. Frontend'den REST'e geçmek istersen sadece `Api` değişir. İş kuralları `Application`'da kaldığı için izole test edilebilir.

**Alternatiflere bakalım:**
- **Monolith (tek proje):** Hızlı başlar ama büyüyünce her değişiklik her şeyi etkiler. Test yazmak zorlaşır.
- **Microservice:** Ölçeklenebilir ama 5 kişilik bir ekip için overkill. Distributed system karmaşıklığı getirir.
- **Vertical Slice:** Her feature kendi klasöründe. Modern yaklaşım, bazı projeler için daha temiz. Ama Clean Architecture mülakatı kazandırmada daha tanınan standart.

**Core'un zero-dependency olması:** `Core`'a hiç NuGet paketi koymadık. Neden kritik? Çünkü domain mantığı (entity'ler, interface'ler, exception'lar) dış dünyadan — EF Core'dan, ASP.NET'ten, BCrypt'ten — bağımsız olmalı. Eğer `Core`'a EF Core bağımlılığı eklersen, artık test için database mock'lamak zorunda kalırsın. Bağımsız olduğunda `User` entity'sini saf C# objesi olarak test edebilirsin.

### 💡 Mülakat soruları

> **"Clean Architecture nedir, neden kullandınız?"**

**Cevap kalıbı:** "Her katmanın tek bir sorumluluğu var ve bağımlılıklar hep içe doğru akıyor — dış katmanlar içteki katmanları bilir ama iç katmanlar dışı bilmez. Core'um sıfır bağımlılıkla domain modelini tanımlıyor, Application iş kurallarını orkestre ediyor, Infrastructure database ve external servis detaylarını kapsüllüyor, Api ise HTTP interface'ini oluşturuyor. Bu sayede infrastructure'ı değiştirebilirim ama iş mantığım etkilenmiyor."

> **"Neden Core'a EF Core koymamalısınız?"**

**Cevap:** "Core entity'leri domain modelini temsil eder, persistence mekanizmasını değil. EF Core'u Core'a koyarsam entity'lerim database şemasına bağımlı hale gelir. Ayrıca unit test'lerde DbContext mock'lamak zorunda kalırım — bu hem zor hem de test izolasyonunu bozar."

### ⚠️ Sık yapılan hatalar
- `Infrastructure`'ı `Api`'ye reference vermek (bağımlılık yönünü bozmak)
- Controller'dan direkt `DbContext` inject etmek
- `Core`'a `Microsoft.EntityFrameworkCore` eklemek

### 📂 İlgili dosyalar
- [`TaskNest.sln`](../TaskNest.sln)
- Tüm `*.csproj` dosyaları (bağımlılık yönlerini gör)

---

## 2. Controller → Service → Repository Pattern

### 🎯 Ne yaptık?
Her HTTP isteği `AuthController`'a düşüyor, controller `IAuthService`'i çağırıyor, service `IUnitOfWork` üzerinden repository'leri kullanıyor.

### 🤔 Neden böyle yaptık?

Her katmanın **tek bir sorumluluğu** var:

**Controller:** HTTP isteğini al, kim çağırıyor (JWT'den kullanıcıyı çıkar), service'i çağır, sonucu HTTP response'a çevir. Başka bir şey yapmamalı. Controller iş mantığı bilmez.

**Service:** İş kurallarını uygula. "Bu slug daha önce alınmış mı?", "Bu kullanıcı aktif mi?", "Bu transaction başarısız olursa rollback yap" gibi sorular burada cevap bulur. Service entity döndürmez — **DTO döndürür.** Neden? Çünkü API response'unda hiçbir zaman tüm `User` entity'sini göndermek istemezsin (`PasswordHash` field'ı da gider). DTO, dışarıya göstermek istediğin kontrollü bir veri sözleşmesidir.

**Repository:** Database operasyonlarını kapsüller. Sadece CRUD ve query mantığı. İş kuralı bilmez. "Bana TenantId=X olan ve silinmemiş kullanıcıları getir" gibi sorular burada.

### 💡 Mülakat soruları

> **"Neden controller'da iş mantığı olmamalı?"**

**Cevap kalıbı:** "Controller'ı fat yaparsam test etmek zorlaşır — her test için HTTP context mock'lamam gerekir. Ayrıca aynı iş mantığını farklı bir yerden (Hangfire job, SignalR hub) çağırmak istediğimde duplicate code yazarım. Service'e koyunca hem test edilmesi kolaylaşır hem de yeniden kullanılabilir."

> **"Neden service entity yerine DTO döndürür?"**

**Cevap:** "Entity'ler domain modelini temsil eder ve database şemasıyla birebir ilişkilidir. Eğer entity'yi direkt döndürürsem, iç yapıyı dışarıya sızdırırım. Örneğin User entity'sinde PasswordHash var — bunu API response'unda göndermek istemem. DTO sadece client'ın ihtiyacı olan alanları içerir. Ayrıca entity'nin bir alanını değiştirince API contract'ı kırılmaz, çünkü DTO ayrı."

### ⚠️ Sık yapılan hatalar
- Controller'da `if/else` iş mantığı yazmak
- `_dbContext.Users.Where(...)` direkt controller'da yazmak
- Service'den entity döndürüp controller'da mapping yapmak

### 📂 İlgili dosyalar
- [`AuthController.cs`](../src/TaskNest.Api/Controllers/AuthController.cs)
- [`AuthService.cs`](../src/TaskNest.Application/Auth/AuthService.cs)
- [`UserRepository.cs`](../src/TaskNest.Infrastructure/Repositories/UserRepository.cs)

---

## 3. Generic Repository + Unit of Work Pattern

### 🎯 Ne yaptık?
`IGenericRepository<T>` ile tüm entity'ler için ortak CRUD metodları tanımladık. `IUnitOfWork` ise tüm repository'leri bir arada tutup transaction yönetimini sağlıyor.

### 🤔 Neden böyle yaptık?

**Generic Repository:** Her entity için aynı `GetByIdAsync`, `AddAsync`, `Remove` metodlarını tekrar tekrar yazmak yerine generic bir base class yaptık. `TaskItem`, `User`, `Board` için ayrı ayrı aynı kodu kopyalamamak için.

**Spesifik repository'ler ne zaman?** `IUserRepository : IGenericRepository<User>` şeklinde extend ediyoruz. Neden? Çünkü bazı entity'lerin özel sorgu ihtiyacı var. `GetByEmailAsync` sadece User'a özgü — bunu generic'e koyamazsın. `GetWithListsAndTasksAsync` Board'a özgü eager loading — generic'te olmaz.

**Unit of Work:** Tek `SaveChangesAsync` çağrısıyla birden fazla repository değişikliğini atomik kaydeder. `RegisterTenantAsync`'te Tenant, User, Workspace, Project, Board, List, TaskItem hepsini ekliyoruz — ya hepsi kaydedilir ya hiçbiri. İşte bu transaction sağlar.

**Bu pattern'in eleştirileri:**

`IQueryable` leak problemi: `Query()` metodumuz `IQueryable<T>` döndürüyor. Service bu IQueryable'ı alıp `.Where().Include().Select()` yapabilir. Bu, service'in repository'nin implementasyon detaylarını (EF Core sorguları) bilmesi anlamına gelir. Repository'yi başka bir ORM'e geçirirsen service kodu bozulabilir.

Bazıları "Repository pattern EF Core üzerinde gereksiz bir soyutlama katmanı" der çünkü EF Core'un `DbContext`'i zaten bir Unit of Work ve `DbSet`'i de bir Repository'dir. Doğru bir eleştiri — ama projelerimizde test edilebilirlik ve bağımlılık tersine çevirme için yine de kullanıyoruz.

### 💡 Mülakat soruları

> **"Unit of Work nedir, neden gerekli?"**

**Cevap kalıbı:** "Unit of Work, bir işlem içindeki tüm değişiklikleri tek bir transaction olarak yönetir. Birden fazla repository üzerinde değişiklik yapıp tek `SaveChanges` çağrısıyla hepsini atomik olarak kaydeder. Başarısız olursa `RollbackAsync` ile hepsini geri alırsın. Tenant register işlemimde 8 farklı entity yaratıyorum — bunların ya hepsinin kaydedilmesi ya da hiçbirinin kaydedilmemesi gerekiyor."

> **"Generic Repository pattern'ine alternatif nedir?"**

**Cevap:** "CQRS (Command Query Responsibility Segregation) ile MediatR, her use case için ayrı handler yazar. Daha granüler kontrol sağlar, repository soyutlaması gerekmez. Ya da direkt DbContext'i service'e inject edip query'leri orada yazmak — daha basit ama test etmek zorlaşır. Tercih ekibe ve projenin karmaşıklığına göre değişir."

### ⚠️ Sık yapılan hatalar
- Her repository için ayrı `SaveChanges` çağırmak (atomik olmayan işlemler)
- Generic repository'ye iş mantığı koymak

### 📂 İlgili dosyalar
- [`IGenericRepository.cs`](../src/TaskNest.Core/Interfaces/IGenericRepository.cs)
- [`GenericRepository.cs`](../src/TaskNest.Infrastructure/Repositories/GenericRepository.cs)
- [`UnitOfWork.cs`](../src/TaskNest.Infrastructure/Repositories/UnitOfWork.cs)

---

## 4. Multi-Tenancy (Shared Database, Shared Schema)

### 🎯 Ne yaptık?
Tek bir SQL Server database'i ve tek bir şema kullanarak birden fazla şirketin (tenant) verilerini ayırdık. Her tenant'a ait tablolarda `TenantId` kolonu var.

### 🤔 Neden böyle yaptık?

**3 multi-tenancy stratejisi:**

| Strateji | Açıklama | Avantaj | Dezavantaj |
|---|---|---|---|
| **Separate Database** | Her tenant için ayrı DB | Maksimum izolasyon | Yüzlerce DB yönetmek zor |
| **Separate Schema** | Tek DB, ayrı şema | Orta yol | Şema yönetimi karmaşık |
| **Shared Schema** | Tek DB, `TenantId` kolonu | En ucuz, kolay yönetim | Hatalı query riski |

**Biz neden shared seçtik?** MVP için en pratik yaklaşım bu. 50 kişilik ekiplere hizmet eden bir startup için ayrı database'in operasyonel maliyeti gereksiz. Yeterli izolasyon global query filter + service layer defence-in-depth ile sağlanıyor.

**`ITenantScoped` interface'i neden var?** Hangi entity'lerin tenant'a ait olduğunu işaretlemek için. `TaskNestDbContext.OnModelCreating`'de bu interface'i implement edenlere combined filter (`!IsDeleted && TenantId == provider.TenantId`) uyguluyor, etmeyenlere sadece soft-delete filter. `Tenant` ve `InvitationToken` entity'leri scoped değil çünkü tenant oluşturulurken veya davet akışında tenant context henüz yok.

**Cross-tenant attack önleme:** Kullanıcı A başkasının task ID'sini bilip `GET /api/tasks/{id}` istese ne olur? Global query filter devreye girer, o task'ın `TenantId`'si ile request'in `TenantId`'si farklı olduğu için EF Core sorguya `WHERE TenantId = X` ekler, kayıt bulunamaz, `EntityNotFoundException` fırlatılır ve **404** döner — **403 değil.** 403 dönseydin "bu kayıt var ama senin erişimin yok" mesajı vermiş olurdun, bu da bilgi sızıntısıdır.

### 💡 Mülakat soruları

> **"Multi-tenancy nedir, hangi stratejileri biliyorsunuz?"**

**Cevap kalıbı:** "Birden fazla müşterinin (tenant) aynı uygulamayı kullandığı SaaS mimarisi. Üç strateji: ayrı database (maksimum izolasyon, yüksek maliyet), ayrı şema (orta yol), paylaşımlı şema (tek TenantId kolonu ile ayrım, düşük maliyet). Projemizde startup MVP için paylaşımlı şema kullandık, EF Core global query filter ile otomatik izolasyon sağladık."

> **"Cross-tenant erişimde neden 404 döndürdünüz, 403 değil?"**

**Cevap:** "403 'forbidden' demek 'bu kayıt var ama senin erişimin yok' anlamına gelir. Saldırgan farklı ID'ler deneyerek hangi kayıtların var olduğunu anlayabilir. 404 ise 'böyle bir şey yok' der — başka tenant'ın verisinin varlığını sızdırmamış oluruz. Buna **information disclosure prevention** deniyor."

### ⚠️ Sık yapılan hatalar
- Global filter uygulamayı unutmak ve `TenantId` filtresini her query'ye elle eklemek
- `Tenant` entity'sine de combined filter uygulamak (tenant bilgisi login sırasında gerekli)

### 📂 İlgili dosyalar
- [`ITenantScoped.cs`](../src/TaskNest.Core/Interfaces/ITenantScoped.cs)
- [`TaskNestDbContext.cs`](../src/TaskNest.Infrastructure/Data/TaskNestDbContext.cs) — `ApplyGlobalQueryFilters` metodu

---

## 5. Global Query Filter & HasQueryFilter Tek-Çağrı Kuralı

### 🎯 Ne yaptık?
EF Core'un `HasQueryFilter` özelliğiyle her tenant-scoped entity'ye otomatik bir WHERE koşulu ekledik. Artık her query'ye elle `Where(e => !e.IsDeleted && e.TenantId == currentTenant)` yazmıyoruz.

### 🤔 Neden böyle yaptık?

**Global query filter nasıl çalışır?** `OnModelCreating`'de bir kere tanımlarsın, EF Core o entity için ürettiği her SQL sorgusuna bu koşulu otomatik ekler. Uygulama geliştiricisinin unutması mümkün değil çünkü altyapıya gömülü.

**HasQueryFilter tek-çağrı kuralı:** EF Core bir entity üzerinde `HasQueryFilter` yalnızca bir kez çağrılabilir. İkinci çağrı birincinin üzerine yazar — birleşmez. Bu yüzden soft-delete filtresi ile tenant filtresi ayrı ayrı çağrılamaz; ikisini **combined filter** olarak tek lambda'da yazman gerekir:

```csharp
entity.HasQueryFilter(e =>
    !e.IsDeleted &&
    (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));
```

Bu lambda EF Core tarafından her sorgu çalıştırıldığında evaluate edilir. `_tenantProvider.TenantId` o anki HTTP isteğinin tenant'ını döndürür.

**`TenantId == null` koşulu neden var?** Anonim endpoint'lerde (login, register, davet token lookup) `TenantProvider.TenantId` null olur. Bu durumda tenant filtresini bypass etmek istiyoruz çünkü henüz bir tenant bağlamı yok.

**`IgnoreQueryFilters()` ne zaman kullanılır?** `UserRepository.GetByEmailAsync`'te global filter'ı bypass ediyoruz çünkü e-posta adresi **globally unique** — birden fazla tenant'ta aynı e-posta olamaz. Eğer filter'ı bypass etmezsek ve `TenantId` set edilmişse, sadece o tenant içinde arama yapar, başka tenant'taki aynı e-postayı göremezdik.

### 💡 Mülakat soruları

> **"EF Core global query filter'ı nasıl kullandınız, neden?"**

**Cevap kalıbı:** "Her tenant-scoped entity için `HasQueryFilter`'ı `OnModelCreating`'de bir kere tanımladım. Bu sayede her sorguya elle WHERE koşulu eklemek zorunda kalmıyorum — EF Core bunu otomatik yapıyor. Soft-delete ve tenant izolasyonunu combined filter olarak tek lambda'da birleştirdim çünkü EF Core iki ayrı filter çağrısını desteklemiyor."

> **"`IgnoreQueryFilters()` ne zaman kullandınız?"**

**Cevap:** "E-posta globally unique olması gerektiği için `GetByEmailAsync`'te kullandım. Eğer filter aktifse sorgu sadece o tenant'ın kullanıcılarına bakardı. Başka bir tenant'taki aynı e-postayı göremezdik ve duplicate e-posta ile kayıt olunabilirdi."

### ⚠️ Sık yapılan hatalar
- `HasQueryFilter`'ı hem configuration sınıfında hem de `OnModelCreating`'de çağırmak (ikinci çağrı birincinin üzerine yazar)
- Tenant filter ve soft-delete filtresini ayrı ayrı yazmaya çalışmak

### 📂 İlgili dosyalar
- [`TaskNestDbContext.cs`](../src/TaskNest.Infrastructure/Data/TaskNestDbContext.cs) — `ApplyGlobalQueryFilters`
- [`UserRepository.cs`](../src/TaskNest.Infrastructure/Repositories/UserRepository.cs) — `IgnoreQueryFilters` kullanımı

---

## 6. JWT Authentication (Access + Refresh Token)

### 🎯 Ne yaptık?
Login'de iki token üretiyoruz: kısa ömürlü **access token** (1 saat) ve uzun ömürlü **refresh token** (14 gün). Access token her API isteğinde header'da gönderilir. Refresh token süresi dolmuş access token'ı yenilemek için kullanılır.

### 🤔 Neden böyle yaptık?

**Neden iki ayrı token?** Access token'ı çok uzun yapsan, çalınırsa saldırgan uzun süre erişebilir. Çok kısa yaparsan kullanıcı sürekli login olmak zorunda kalır. Çözüm: kısa access + uzun refresh. Refresh token database'de saklandığı için revoke edilebilir (logout, şüpheli aktivite).

**JWT Claims ne işe yarar?**

| Claim | İçerik | Kullanım yeri |
|---|---|---|
| `sub` | Kullanıcı ID | Her istekte "ben kimim?" |
| `email` | E-posta | Loglama, UI |
| `tenant_id` | Tenant ID | `TenantResolutionMiddleware` okur |
| `role` | Owner/Admin/Member | `[Authorize(Roles = "Owner")]` |
| `jti` | Benzersiz token ID | Token blacklisting |
| `iat` | Üretim zamanı | Audit |
| `exp` | Son kullanım | JWT kütüphanesi otomatik kontrol eder |

**Refresh token rotation nedir?** Refresh token kullanıldığında eski token invalidate edilir, yeni bir çift üretilir. Neden? Eğer bir refresh token çalınırsa ve saldırgan onu kullanırsa, gerçek kullanıcı bir sonraki yenileme isteğinde "bu token zaten kullanılmış" hatası alır ve şüphelenebilir. Ayrıca `ReplacedByTokenHash` field'ı ile hangi token'ın hangi token'ı değiştirdiği takip edilebilir.

**Refresh token neden hash'li saklanır?** Database'in ele geçirilmesi durumunda saldırgan raw token'ları alamasın diye. Token'ı SHA256 ile hashleyip saklıyoruz, kullanıcıya raw token gönderiyoruz.

**`MapInboundClaims = false` ve `DefaultInboundClaimTypeMap.Clear()` neden kritik?** .NET JWT middleware varsayılan olarak JWT claim isimlerini uzun Microsoft URL'lerine dönüştürür:

```
"sub"  → http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier
"role" → http://schemas.microsoft.com/ws/2008/06/identity/claims/role
```

Eğer bunu kapatmazsak `User.FindFirstValue("sub")` null döner, `CurrentUser.UserId` `Guid.Empty` olur ve tüm authenticated istekler 404 verir. **Bu bug'ı biz de yaşadık** — tenant isolation testinde UserId sürekli 0 geliyordu.

**"role" kısa adı neden?** JWT payload daha küçük olur. Her istekte bu token gönderildiği için boyut önemli. Ayrıca standart OAuth/OIDC ekosistemi kısa claim adlarını kullanır.

### 💡 Mülakat soruları

> **"JWT nedir, access/refresh token ayrımını anlatın."**

**Cevap kalıbı:** "JWT, base64 encode edilmiş claims ve dijital imza içeren bir token formatı. Access token kısa ömürlü (bizde 1 saat) ve her API isteğinde header'da gönderilir. Refresh token uzun ömürlü (14 gün), database'de hashli saklanır ve access token süresi dolduğunda yenileme için kullanılır. Refresh token rotation ile her kullanımda token rotasyonu yapılır, çalınma durumunda tespit kolaylaşır."

> **"`DefaultInboundClaimTypeMap.Clear()` neden kullandınız?"**

**Cevap:** ".NET JWT middleware varsayılan olarak 'sub' claim'ini uzun bir URL'e map eder. Bu mapping aktifken `User.FindFirstValue('sub')` null döner ve kullanıcı ID'sini okuyamam. Mapping'i kapatarak JWT'deki claim isimleri olduğu gibi kalır."

### ⚠️ Sık yapılan hatalar
- Refresh token'ı database'de plain text saklamak
- `MapInboundClaims = false` unutmak → tüm claim okumaları bozulur
- Access token'ı çok uzun yapmak (güvenlik riski)

### 📂 İlgili dosyalar
- [`JwtTokenGenerator.cs`](../src/TaskNest.Infrastructure/Security/JwtTokenGenerator.cs)
- [`Program.cs`](../src/TaskNest.Api/Program.cs) — JWT Bearer yapılandırması
- [`AuthService.cs`](../src/TaskNest.Application/Auth/AuthService.cs) — `GenerateAndSaveTokensAsync`
- [`CurrentUser.cs`](../src/TaskNest.Api/Services/CurrentUser.cs)

---

## 7. BCrypt Password Hashing

### 🎯 Ne yaptık?
Kullanıcı şifrelerini düz metin veya basit hash yerine BCrypt ile sakladık. Work factor 11, her hash için otomatik random salt üretilir.

### 🤔 Neden böyle yaptık?

**Neden hash, neden encrypt değil?** Encrypt edilebilir demek, şifresi çözülebilir demek. Şifreyi bilmene gerek yok, sadece "bu şifre doğru mu?" sorusunu yanıtlaman gerekiyor. Hash tek yönlü — geri döndürülemez. Database çalınsa bile şifreler okunamaz.

**BCrypt vs SHA256:** SHA256 çok hızlı — GPU ile saniyede milyarlarca hash denenebilir (rainbow table, brute force). BCrypt kasıtlı olarak yavaş tasarlanmış. Her doğrulama ~100-300ms sürer. Bu, kullanıcı için fark edilmez ama saldırgan için brute force'u pratik olmaktan çıkarır.

**Salt nedir?** Her şifre hash'lenmeden önce rastgele bir string (salt) eklenir. Aynı şifreden farklı hash'ler üretilir. Neden? Rainbow table saldırılarına karşı. Eğer salt olmasaydı "password123" her kullanıcıda aynı hash'e üretirdi — biri çözülünce hepsi çözülürdü. BCrypt salt'ı otomatik üretir ve hash'in içine gömer.

**Work factor 11 ne demek?** BCrypt `2^11 = 2048` iterasyon yapıyor. Sayıyı artırırsan daha güvenli ama daha yavaş. 12+ production standartı, 11 kabul edilebilir. Donanım güçlendikçe bu sayıyı artırmak gerekir.

**Timing-safe login neden?**

```csharp
if (user is null || !_hasher.Verify(dto.Password, user.PasswordHash))
    throw new UnauthorizedException("INVALID_CREDENTIALS", "...");
```

`user is null` durumunda da aynı genel hata kodu dönüyoruz. Eğer "kullanıcı bulunamadı" vs "şifre hatalı" ayrımı yapsaydık, saldırgan hangi e-postaların kayıtlı olduğunu anlayabilirdi. Buna **user enumeration** saldırısı deniyor.

### 💡 Mülakat soruları

> **"Şifreleri nasıl sakladınız, neden BCrypt?"**

**Cevap kalıbı:** "BCrypt ile hash'leyip sakladık. Hash tek yönlü — geri döndürülemez. BCrypt kasıtlı yavaş olduğu için brute force saldırılarına karşı dayanıklı. SHA256 gibi hızlı algoritmalar GPU ile saniyede milyarlarca deneme yapılmasına izin verir. BCrypt'te salt otomatik üretilir ve hash'e gömülür, bu rainbow table saldırılarını engeller."

> **"User enumeration saldırısı nedir?"**

**Cevap:** "Saldırgan, 'bu e-posta kayıtlı değil' vs 'şifre hatalı' mesajları arasındaki farkı kullanarak hangi e-postaların sistemde kayıtlı olduğunu öğrenebilir. Bunu önlemek için her iki durumda da aynı genel hata mesajını döneriz."

### ⚠️ Sık yapılan hatalar
- Şifreyi MD5 veya SHA1 ile hashlemek (kırılmış algoritmalar)
- Salt'ı ayrı bir kolonda tutmak (BCrypt bunu otomatik yapar)
- Work factor'ü çok düşük tutmak (6-7 modern donanımda yeterince yavaş değil)

### 📂 İlgili dosyalar
- [`BCryptPasswordHasher.cs`](../src/TaskNest.Infrastructure/Security/BCryptPasswordHasher.cs)
- [`AuthService.cs`](../src/TaskNest.Application/Auth/AuthService.cs) — `LoginAsync` metodu

---

## 8. Soft Delete + HardRemove Marker Pattern

### 🎯 Ne yaptık?
Kayıtları database'den fiziksel olarak silmiyoruz. Bunun yerine `IsDeleted = true` ve `DeletedAt = DateTime.UtcNow` set ediyoruz. `SaveChangesAsync` override'ı `EntityState.Deleted` olan entity'leri otomatik olarak soft-delete'e çeviriyor.

### 🤔 Neden böyle yaptık?

**Soft delete neden tercih edilir?**
1. **Audit trail:** "Kim ne zaman sildi?" sorusunu yanıtlayabilirsin
2. **Kurtarma:** Yanlışlıkla silinen veri geri getirilebilir
3. **Referential integrity:** Başka tablolar bu ID'ye foreign key ile bağlıysa fiziksel silme kaskad sorunlara yol açar
4. **Compliance:** GDPR bazı durumlarda veri geçmişini tutmayı gerektirebilir

**SaveChangesAsync override nasıl çalışır?**

```csharp
case EntityState.Deleted:
    if (HardDeleteIds.Contains(entry.Entity.Id))
        HardDeleteIds.Remove(entry.Entity.Id); // Gerçek silme
    else
    {
        entry.State = EntityState.Modified;    // Silme → güncelleme
        entry.Entity.IsDeleted = true;
        entry.Entity.DeletedAt = DateTime.UtcNow;
    }
```

`context.Remove(entity)` çağrıldığında entity `Deleted` state'ine girer. `SaveChangesAsync` bunu yakalar, state'i `Modified`'a çevirir ve `IsDeleted = true` set eder. Bu sayede tüm `Remove` çağrıları otomatik olarak soft-delete olur — geliştirici unutamaz.

**HardDeleteIds neden gerekli?** Bazen gerçekten fiziksel silme gerekir:
- **RefreshToken:** Logout'ta veya cleanup'ta eski token'lar gerçekten silinmeli
- **Hangfire job'ları:** Blob storage'daki eski attachment'ları clean-up yaparken hem blob hem DB kaydı fiziksel silinmeli
- **Test ortamında:** Test verilerini temizlemek için

`HardRemove` çağrıldığında entity ID'si `HardDeleteIds` HashSet'ine eklenir, `SaveChangesAsync`'te bu ID görülünce gerçek silme yapılır.

### 💡 Mülakat soruları

> **"Soft delete nedir, nasıl implemente ettiniz?"**

**Cevap kalıbı:** "Kayıtları fiziksel silmek yerine `IsDeleted = true` ve `DeletedAt` set ediyorum. `SaveChangesAsync`'i override ettim, `EntityState.Deleted` olan kayıtları yakalayıp state'i `Modified`'a çeviriyorum. Global query filter ile soft-delete edilmiş kayıtlar tüm sorgulardan otomatik filtreleniyor. Bazen gerçek silme gerektiği için `HardDeleteIds` marker pattern kullandım."

### ⚠️ Sık yapılan hatalar
- Soft-delete'i global filter olmadan yapmak (sorgulara elle filtre eklemek)
- `UpdatedAt`'ı soft-delete sırasında güncellememeyi unutmak
- `HardRemove` olmadan bazı cleanup job'larını implemente etmeye çalışmak

### 📂 İlgili dosyalar
- [`TaskNestDbContext.cs`](../src/TaskNest.Infrastructure/Data/TaskNestDbContext.cs) — `SaveChangesAsync`
- [`GenericRepository.cs`](../src/TaskNest.Infrastructure/Repositories/GenericRepository.cs) — `Remove` ve `HardRemove`

---

## 9. TenantProvider + TenantResolutionMiddleware

### 🎯 Ne yaptık?
Her HTTP isteğinde JWT'den `tenant_id` claim'ini okuyup `ITenantProvider`'a set ediyoruz. `DbContext` bu provider'ı inject edip global query filter'da kullanıyor.

### 🤔 Neden böyle yaptık?

**Scoped lifetime neden şart?**

| Lifetime | Sonuç |
|---|---|
| **Singleton** | İstek A `TenantId=X` set eder, İstek B hâlâ X görür → **güvenlik açığı** |
| **Transient** | Middleware ve DbContext farklı instance'lar görür → tenant state tutarsız |
| **Scoped ✓** | Aynı istek içinde herkes aynı instance'ı görür, istekler arası izolasyon var |

**Middleware sırası neden `Authentication → TenantResolution → Authorization`?**

Sıra önemli çünkü her middleware bir öncekinin sonucuna ihtiyaç duyar:

1. **Authentication:** JWT'yi doğrular, `HttpContext.User` claims'ini doldurur
2. **TenantResolution:** `HttpContext.User` hazır olduğu için `tenant_id` claim'ini okuyabilir, `TenantProvider`'a set eder
3. **Authorization:** Hem kullanıcı kimliği hem tenant bilgisi hazır, yetki kontrolü yapılabilir

Eğer `TenantResolution`, `Authentication`'dan önce çalışsaydı `HttpContext.User` henüz dolu olmadığı için claim okunamazdı.

**Anonim istekler ne olur?** `context.User.Identity?.IsAuthenticated == false` durumunda middleware hiçbir şey yapmaz, `TenantProvider.TenantId` null kalır. Global query filter'ın `TenantId == null` koşulu devreye girer ve tenant filtresi bypass edilir.

### 💡 Mülakat soruları

> **"TenantProvider'ı neden Scoped olarak register ettiniz?"**

**Cevap kalıbı:** "Singleton olsaydı tüm istekler aynı instance'ı paylaşırdı — bir isteğin tenant'ı başka isteğe sızardı, büyük güvenlik açığı. Scoped, her HTTP isteği için yeni instance oluşturur, aynı istek içinde DbContext ve middleware aynı instance'ı görür."

### ⚠️ Sık yapılan hatalar
- Middleware sırası yanlışlığı (TenantResolution'ı Authentication'dan önce koymak)
- TenantProvider'ı Singleton yapmak

### 📂 İlgili dosyalar
- [`TenantProvider.cs`](../src/TaskNest.Infrastructure/MultiTenancy/TenantProvider.cs)
- [`TenantResolutionMiddleware.cs`](../src/TaskNest.Infrastructure/MultiTenancy/TenantResolutionMiddleware.cs)
- [`Program.cs`](../src/TaskNest.Api/Program.cs) — middleware pipeline sırası

---

## 10. FluentValidation + CascadeMode.Stop

### 🎯 Ne yaptık?
Input validation için FluentValidation kullandık. Validator sınıfları `AbstractValidator<T>`'dan türüyor ve `RuleLevelCascadeMode = CascadeMode.Stop` ile her alan için ilk hata bulununca duruyoruz.

### 🤔 Neden böyle yaptık?

**FluentValidation vs Data Annotations:**

Data Annotations (`[Required]`, `[MaxLength(200)]`) POCO sınıflarına attribute olarak eklenir. Sorunları:
- Tek bir attribute'e birden fazla kural koymak zor
- Conditional validation (şart A ise kural B) yazmak çirkin
- Test etmek için model binding gerekir
- İş mantığı entity'ye karışır

FluentValidation ayrı bir sınıfta, kod olarak yazılır. Test edilebilir, okunabilir, koşullu kurallar temiz yazılabilir.

**`RuleLevelCascadeMode = CascadeMode.Stop` ne yapar?**

```csharp
RuleFor(x => x.Password)
    .NotEmpty()         // Boşsa burada DUR
    .Length(8, 100)     // Kısa ise burada DUR
    .Matches(@"[A-Z]"); // Büyük harf yoksa burada DUR
```

`Stop` olmadan kullanıcı "boş şifre" girerse 3 hata birden alır: "boş olamaz", "8 karakterden kısa", "büyük harf yok". UX açısından berbat. `Stop` ile sadece "boş olamaz" gösterilir.

**Şifre regex'i neden 3 ayrı `Matches`?** Tek regex ile de yazılabilirdi ama her kuralın ayrı hata mesajı olsun diye böldük. Kullanıcıya "büyük harf ekleyin" yerine genel "geçersiz şifre" demek daha kullanışlı.

**Otomatik kayıt:** `services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly())` ile Assembly scan yapılır, tüm `AbstractValidator<T>` sınıfları otomatik DI'a eklenir. Yeni validator yazdıkça kayıt yapmana gerek kalmaz.

### 💡 Mülakat soruları

> **"Validation nerede ve nasıl yapıyorsunuz?"**

**Cevap kalıbı:** "FluentValidation kullandım, her DTO için ayrı validator sınıfı var. Data Annotations'a göre daha esnek — conditional validation, cross-field validation gibi senaryolar temiz yazılıyor. `AddValidatorsFromAssembly` ile otomatik register ediliyor. `CascadeMode.Stop` ile her field için ilk hata bulununca duruyor, kullanıcıya fazla hata gösterilmiyor."

### ⚠️ Sık yapılan hatalar
- Validation'ı controller'da `if/else` ile yapmak
- `CascadeMode.Stop` unutmak → aynı alan için onlarca hata gönderilir

### 📂 İlgili dosyalar
- [`RegisterTenantValidator.cs`](../src/TaskNest.Application/Auth/Validators/RegisterTenantValidator.cs)
- [`LoginValidator.cs`](../src/TaskNest.Application/Auth/Validators/LoginValidator.cs)

---

## 11. AutoMapper + Profile Pattern

### 🎯 Ne yaptık?
Entity → DTO dönüşümlerini AutoMapper ile yaptık. Her domain için ayrı `Profile` sınıfı var (`AuthMappingProfile`). Nested mapping ve Gravatar hesaplaması gibi özel dönüşümler bu profile'larda tanımlı.

### 🤔 Neden böyle yaptık?

**Manuel mapping vs AutoMapper:** Manuel mapping (`var dto = new UserInfoDto { Email = user.Email, ... }`) her alan için elle atama yapmak demek. Sorun: entity'e yeni alan ekleyince her mapping'i güncellemeyi unutabilirsin. AutoMapper convention-based çalışır, aynı isimli property'ler otomatik eşlenir.

**Profile sınıfları neden ayrı?** Tek bir dev God-class yazmak yerine domain'e göre bölünmüş. `AuthMappingProfile`, `TaskMappingProfile` gibi. Okunabilirlik ve bakım kolaylığı.

**Nested mapping örneği:**

```csharp
CreateMap<User, UserInfoDto>()
    .ForMember(d => d.TenantSlug,
               o => o.MapFrom(s => s.Tenant != null ? s.Tenant.Slug : string.Empty))
```

`User.Tenant.Slug` → `UserInfoDto.TenantSlug` — property ismi farklı, nested object. `ForMember` ile nasıl map edileceğini belirtiyoruz.

**Null check neden gerekli?** `User` entity'si `Tenant` navigation property'si olmadan da yüklenebilir (lazy loading kapalı, `Include` yapılmamış). Null olursa `s.Tenant.Slug` NullReferenceException fırlatır. Defensive programlama.

**Entity'lerin neden Application dışına çıkmamalı?** Service'ler entity yerine DTO döndürür. Eğer controller entity alırsa, API response'unda `PasswordHash` gibi hassas alanlar gidebilir. Ayrıca entity değişince API contract'ı kırılır — DTO ayrımı bu kırılganlığı izole eder.

### 💡 Mülakat soruları

> **"AutoMapper neden kullandınız, dezavantajları var mı?"**

**Cevap kalıbı:** "Entity'den DTO'ya dönüşüm boilerplate'ini azaltmak için. Convention-based çalışıyor, aynı isimli property'ler otomatik eşleniyor. Dezavantajı: çalışma zamanında hatalar alabilirsin, compile-time kontrolü yok. `MapperConfiguration` ile başlangıçta doğrulanabilir. Bazı ekipler bu yüzden manuel mapping tercih ediyor."

### ⚠️ Sık yapılan hatalar
- Profile sınıflarını DI'a kaydetmeyi unutmak (`AddAutoMapper(Assembly...)` ile çözülüyor)
- Null navigation property için check yapmamak

### 📂 İlgili dosyalar
- [`AuthMappingProfile.cs`](../src/TaskNest.Application/Auth/Mappings/AuthMappingProfile.cs)

---

## 12. Global Exception Middleware + Domain Exceptions

### 🎯 Ne yaptık?
Her controller metodunu try/catch ile sarmak yerine tek bir `GlobalExceptionMiddleware` yazdık. Domain exception'ları (`EntityNotFoundException`, `ConflictException` vs.) kendi HTTP status kodunu biliyor.

### 🤔 Neden böyle yaptık?

**DomainException hiyerarşisi:**

```
DomainException (abstract)
  ├── EntityNotFoundException   → 404
  ├── UnauthorizedException     → 401
  ├── ForbiddenException        → 403
  ├── ConflictException         → 409
  ├── BusinessRuleException     → 422
  └── ValidationException       → 400 + errors dict
```

Her exception kendi `StatusCode` ve `ErrorCode` property'sini taşıyor. Middleware bu bilgiyi okuyup standart `ErrorResponseDto` üretiyor.

**Neden her controller'a try/catch koymuyoruz?** DRY prensibi — 50 controller metodu olsa 50'sinde aynı error handling yazılır. Middleware'de bir kere yaz, tüm uygulama için geçerli olur.

**Neden throw, neden return?** Service'den `null` veya `(bool success, string error)` döndürmek yerine exception fırlatıyoruz. Exception-based flow'da happy path temiz kalır — sadece başarılı durumu yaz, hata durumları exception ile işleniyor. `null` check zinciri yazmak zorunda kalmıyorsun.

**Cross-tenant erişimde 404:** Bu middleware'de özellikle `EntityNotFoundException`'ın 404 döndürmesi information disclosure prevention prensibini otomatik olarak uyguluyor.

### 💡 Mülakat soruları

> **"Hata yönetimini nasıl implemente ettiniz?"**

**Cevap kalıbı:** "Her controller'a ayrı try/catch koymak yerine tek bir middleware kullandım. Domain exception'larım kendi HTTP status kodunu biliyor — `EntityNotFoundException` 404, `ConflictException` 409. Middleware bu bilgiyi okuyup standart JSON error response üretiyor. Geliştirici sadece doğru exception'ı fırlatmak zorunda, HTTP mapping otomatik."

### ⚠️ Sık yapılan hatalar
- Exception detaylarını (`StackTrace`, iç mesaj) production'da client'a göndermek
- Her yerden `Exception` catch edip generic 500 dönmek (domain exception'ları kaybetmek)

### 📂 İlgili dosyalar
- [`GlobalExceptionMiddleware.cs`](../src/TaskNest.Api/Middleware/GlobalExceptionMiddleware.cs)
- [`DomainException.cs`](../src/TaskNest.Core/Exceptions/DomainException.cs)
- [`EntityNotFoundException.cs`](../src/TaskNest.Core/Exceptions/EntityNotFoundException.cs)

---

## 13. Dependency Injection Lifetime'ları

### 🎯 Ne yaptık?
`AddInfrastructure` ve `AddApplication` extension metodlarıyla servisleri DI container'a kaydettik. Her servis için doğru lifetime seçtik: Scoped, Singleton veya Transient.

### 🤔 Neden böyle yaptık?

**Lifetime'lar:**

| Lifetime | Ne zaman oluşturulur? | Ne zaman yok edilir? | Kullanım |
|---|---|---|---|
| **Singleton** | Uygulama başında | Uygulama kapanınca | Stateless, thread-safe servisler |
| **Scoped** | Her HTTP isteğinde | İstek bitince | DbContext, servisler |
| **Transient** | Her inject noktasında | Inject noktası scope'u bitince | Hafif, stateless |

**Neden DbContext Scoped?** Bir HTTP isteği boyunca aynı DbContext kullanmak istiyoruz — change tracking tutarlı kalsın, transaction tek olsun. Singleton yaparsak thread-safety sorunları çıkar. Transient yaparsak aynı istek içinde farklı context'ler oluşur, transaction birlikteliği bozulur.

**`ITenantProvider` neden Scoped?** Her istek kendi tenant bağlamına sahip olmalı. Singleton olsaydı global state race condition yaratırdı.

**DI extension metodu neden?** `Program.cs`'i temiz tutmak için. 20 satır servis kaydını `Program.cs`'te yazmak yerine `services.AddInfrastructure(config)` tek satıra sığıyor. Her katman kendi kayıtlarından sorumlu.

### 💡 Mülakat soruları

> **"Scoped, Singleton, Transient farkı nedir?"**

**Cevap kalıbı:** "Singleton: uygulama boyunca tek instance, DbContext gibi state tutan şeyler için tehlikeli. Scoped: her HTTP isteği için yeni instance, DbContext için ideal — aynı istek içinde tutarlı. Transient: her inject noktasında yeni, hafif stateless servisler için."

> **"Captive Dependency nedir?"**

**Cevap:** "Singleton bir servis Scoped bir servisi inject ederse Captive Dependency oluşur. Scoped servis, Singleton'ın ömrüne 'hapsedilir' ve tek instance gibi davranır — bu bug'a yol açar. DI container bunu .NET'te hata olarak yakalar."

### ⚠️ Sık yapılan hatalar
- DbContext'i Singleton yapmak (thread-safety felaketi)
- Singleton serviste Scoped servisi inject etmek (Captive Dependency)

### 📂 İlgili dosyalar
- [`Infrastructure/DependencyInjection.cs`](../src/TaskNest.Infrastructure/DependencyInjection.cs)
- [`Application/DependencyInjection.cs`](../src/TaskNest.Application/DependencyInjection.cs)

---

## 14. Unit Test vs Integration Test

### 🎯 Ne yaptık?
`AuthServiceTests` (8 test) ile service katmanını izole test ettik. `AuthControllerTests` (5 test) ile `WebApplicationFactory + InMemory DB` kullanarak gerçek HTTP pipeline'ını test ettik.

### 🤔 Neden böyle yaptık?

**xUnit:** .NET ekosisteminin en yaygın test framework'ü. `[Fact]` tek test, `[Theory]` parametreli test için.

**Moq:** Interface'leri mock'lar. Unit test'te gerçek database kullanmak istemiyoruz — yavaş, flaky, paralel çalışmaz. `IUnitOfWork`'ü mock'layarak service'i database olmadan test ediyoruz.

**FluentAssertions:** `result.Should().Be(200)` gibi okunabilir assertion. `Assert.Equal(200, result)` yerine daha anlaşılır hata mesajları üretiyor.

**Unit test neyi mock'lar?** Service'in bağımlılıklarını: `IUnitOfWork`, `IJwtTokenGenerator`, `IPasswordHasher`, `IMapper`. Service'in kendi mantığını test ediyoruz, başka katmanları değil.

**WebApplicationFactory neden?** Gerçek HTTP stack'ini (middleware'ler dahil) memory'de başlatıyor. Controller'dan response'a kadar tüm pipeline'ı test ediyor. InMemory database ile SQL Server gerekmeden.

**InMemory DB dikkat:** Transaction desteği yok (`TransactionIgnoredWarning`). Bunu `ConfigureWarnings(w => w.Ignore(...))` ile kapattık. Production'da gerçek SQL Server transaction'larının çalıştığından ayrıca emin olunmalı.

**Tenant isolation test neden critical?** Güvenlik açığının tespiti için. Tenant A'nın token'ıyla Tenant B verisi alınabiliyorsa production'da catastrophic bir güvenlik açığıdır. Bu test Phase 1'in "geçti" demeden önce mutlaka yeşil olması gereken test.

### 💡 Mülakat soruları

> **"Unit test ve integration test farkı nedir?"**

**Cevap kalıbı:** "Unit test: bağımlılıkları mock'layarak izole bir sınıfı test eder, hızlı ve deterministik. Integration test: birden fazla katmanın birlikte çalışmasını test eder, gerçek/yakın-gerçek ortam kullanır. Unit test 'bu metodun mantığı doğru mu?' sorusunu, integration test 'bu endpoint'e istek atınca beklenen sonuç geliyor mu?' sorusunu yanıtlar."

> **"Tenant isolation testini neden yazdınız?"**

**Cevap:** "Multi-tenant bir uygulamanın en kritik güvenlik invariant'ı tenant izolasyonu. Tenant A'nın token'ıyla Tenant B verisi alınabiliyorsa tüm güvenlik modeli çöker. Otomatik test olmadan bu tür açıklar code review'da gözden kaçabilir. Her deployment öncesi bu testin geçmesi zorunlu."

### ⚠️ Sık yapılan hatalar
- Integration test'lerde aynı DB'yi paylaşmak (test izolasyonu bozulur, paralel çalışmaz)
- `IClassFixture` ile her test sınıfı için ayrı factory kullanmamak

### 📂 İlgili dosyalar
- [`AuthServiceTests.cs`](../tests/TaskNest.Tests/Auth/AuthServiceTests.cs)
- [`AuthControllerTests.cs`](../tests/TaskNest.Tests/Auth/AuthControllerTests.cs)
- [`CustomWebApplicationFactory.cs`](../tests/TaskNest.Tests/Helpers/CustomWebApplicationFactory.cs)

---

## 15. Conventional Commits + Git Workflow

### 🎯 Ne yaptık?
Her commit mesajı `type(scope): description` formatında. `feat`, `fix`, `chore`, `refactor`, `test`, `docs` prefix'leri kullandık.

### 🤔 Neden böyle yaptık?

**Conventional Commits standartı:**

| Prefix | Ne zaman? | Örnek |
|---|---|---|
| `feat` | Yeni özellik | `feat(core): add domain entities` |
| `fix` | Bug düzeltme | `fix(auth): correct JWT claim mapping` |
| `chore` | Build/tool değişikliği | `chore: switch to .sln format` |
| `refactor` | Davranış değişmeden yeniden düzenleme | `refactor(arch): move BCryptPasswordHasher` |
| `test` | Test ekleme/düzenleme | `test(auth): add tenant isolation test` |
| `docs` | Dokümantasyon | `docs: add learning guide` |

**Neden anlamlı küçük commit'ler?**
- Her commit tek bir mantıksal değişiklik → revert etmek kolaylaşır
- `git log --oneline` ile proje tarihini okuyabilirsin
- Code review'da reviewer'ın commit'leri sırayla inceleyip mantığı anlaması kolaylaşır
- Otomatik changelog üretilebilir (`feat` ve `fix` commit'lerinden)
- CI/CD pipeline'ında hangi değişikliğin hataya yol açtığını `git bisect` ile bulmak kolaylaşır

**PR-friendly commit mesajı:** "what" değil "why" anlat.
- ❌ Zayıf: `"Add User entity"`
- ✅ Güçlü: `"feat(core): add User entity with tenant scoping and gravatar support"`

### 💡 Mülakat soruları

> **"Git workflow'unuz nasıl, commit convention kullanıyor musunuz?"**

**Cevap kalıbı:** "Conventional Commits standardını kullanıyoruz. Her commit `type(scope): description` formatında. Bu sayede changelog otomatik üretilebilir, semantic versioning yapılabilir, hangi commit'in hangi özelliği getirdiği net görülüyor. Feature branch'leri `feature/` prefix'iyle açılıyor, main branch korumalı, PR ile merge ediliyor."

### ⚠️ Sık yapılan hatalar
- Çok büyük commit'ler ("WIP", "all changes", "final final v3")
- Anlamsız mesajlar (`"fix"`, `"update"`, `"asdf"`)
- Main'e direkt push yapmak

---

## 📝 Mülakat Cheat Sheet

> Bunları ezberlemek yetmez — mülakatta "nasıl çalışıyor" kadar "neden bu kararı aldınız, alternatif ne olurdu" sorusu da geliyor. Her başlıkta "neden" kısmını içselleştirirsen, soruyu nasıl sordurlarsa sorsunlar cevabı türetebilirsin.

| Konu | 1-Cümle Tanım | Olası Mülakat Sorusu | Cevap Anahtarı |
|---|---|---|---|
| **Clean Architecture** | Bağımlılıklar içe doğru akar, Core sıfır bağımlılıklı | "Neden 5 proje?" | Değişim hızı farka göre katman, test edilebilirlik, DIP |
| **Controller→Service→Repo** | Her katmanın tek sorumluluğu, entity dışarı çıkmaz | "Neden controller'da iş mantığı olmaz?" | Reuse edilemez, test edilemez, separation of concerns |
| **Generic Repository** | Tekrar eden CRUD'u soyutlar, specific repo'lar özel sorgular ekler | "Repository pattern'in dezavantajları?" | IQueryable leak, EF Core zaten UoW/Repo'dur |
| **Multi-Tenancy** | Shared DB, TenantId kolonuyla ayrım, global filter ile otomatik izolasyon | "3 multi-tenancy stratejisi?" | Separate DB / Schema / Shared Schema; tradeoff'ları |
| **Global Query Filter** | OnModelCreating'de bir kere tanımla, tüm sorguya otomatik eklenir | "HasQueryFilter neden tek çağrılır?" | EF Core second call overwrites first — combined filter |
| **JWT / Access+Refresh** | Access 1h kısa, refresh 14d uzun, rotation ile güvenlik | "Neden iki token?" | Kısa ömür = düşük risk, revoke edilebilir refresh |
| **MapInboundClaims=false** | .NET'in sub→NameIdentifier dönüşümünü kapatır | "Bu olmadan ne olur?" | `User.FindFirstValue("sub")` null döner, UserId=Guid.Empty |
| **BCrypt** | Kasıtlı yavaş, salt'lı, tek yönlü hash | "Neden SHA256 değil?" | GPU ile saniyede milyar hash vs BCrypt'in kasıtlı yavaşlığı |
| **Soft Delete** | IsDeleted=true, fiziksel silme yok, audit trail | "Hard delete ne zaman?" | Cleanup job'ları, RefreshToken, HardDeleteIds pattern |
| **TenantProvider Scoped** | Her istek kendi tenant context'ini alır | "Singleton yapılsa ne olur?" | Race condition, istek A'nın tenant'ı istek B'ye sızar |
| **FluentValidation** | Ayrı sınıf, okunabilir kurallar, conditional destekli | "Data Annotations'tan farkı?" | Test edilebilir, koşullu kural, cross-field validation |
| **CascadeMode.Stop** | İlk kural başarısız olunca sonrakiler kontrol edilmez | "Olmasa ne olur?" | Kullanıcı aynı alan için onlarca hata alır |
| **AutoMapper** | Convention-based entity→DTO dönüşümü, Profile sınıfları | "Dezavantajı?" | Runtime hatası, magic mapping, performans overhead |
| **DomainException** | Her exception kendi StatusCode+ErrorCode'unu taşır | "Neden throw, neden return?" | Happy path temiz kalır, middleware otomatik yakalar |
| **DI Lifetime** | Singleton(1) / Scoped(istek) / Transient(her inject) | "DbContext neden Scoped?" | Thread-safety + change tracking tutarlılığı |
| **Unit vs Integration Test** | Unit: mock'lu izole / Integration: gerçek HTTP pipeline | "Tenant isolation neden test edilmeli?" | Multi-tenant güvenlik invariant'ı, kırılırsa catastrophic |
| **Conventional Commits** | type(scope): description formatı | "Neden küçük commit?" | Revert kolaylığı, bisect, changelog, code review |
