# TaskNest — Phase 1 Öğrenme Rehberi
## Auth + Multi-Tenant Foundation

> Bu rehber mülakat hazırlığı içindir. Her konu "ne yaptık → neden → mülakat soruları" formatında yazılmıştır. Seni ezberci yapmaz; kavramsal sahiplenme sağlar.

---

## 1. Proje Mimarisi — Clean Architecture

### 🎯 Ne yaptık?

TaskNest'i 4 katmanlı bir yapıda inşa ettik: `Core`, `Application`, `Infrastructure`, `Api`. Her katman sadece içindeki katmanlara bağımlı olabilir; dışarıdaki katmanlar içeri bakamaz.

```
TaskNest.Api
    ↓ depends on
TaskNest.Application
    ↓ depends on
TaskNest.Core           ← hiçbir dependency yok
    ↑ implemented by
TaskNest.Infrastructure
```

**TaskNest.Core** — Domain katmanı. Entity'ler, interface'ler, enum'lar, domain exception'lar burada. Tek satır NuGet paketi yok. Bu katman framework'ten bağımsız; teorik olarak ASP.NET'ten başka bir platforma geçiş yapsan Core dokunulmadan kalır.

**TaskNest.Application** — İş mantığı. Service'ler, DTO'lar, validator'lar, AutoMapper profile'ları burada. Core'a bağımlı; Infrastructure'ı bilmez. `IUnitOfWork` interface'ini Core'dan alır ama implementasyonunu görmez.

**TaskNest.Infrastructure** — Dış dünya bağlantısı. EF Core DbContext, repository implementasyonları, JWT üretici, BCrypt hasher, Azure Blob, MailKit burada. Application katmanının interface'lerini implement eder.

**TaskNest.Api** — HTTP katmanı. Controller'lar, middleware'ler, SignalR hub'ı, Hangfire dashboard. Tüm katmanlara erişebilir (çünkü composition root burası).

**TaskNest.Tests** — xUnit + Moq + FluentAssertions. Unit testler Application'ı Moq ile test eder; integration testler Api'yi InMemory DB ile end-to-end test eder.

### 🤔 Neden böyle yaptık?

**Alternatif 1:** Tek proje, her şey bir arada. Hızlı başlangıç ama test yazmak inanılmaz zorlaşır; EF Core referansı her yere sızar; "business logic" ile "nasıl kaydedilir" birbirine karışır.

**Alternatif 2:** Domain-Driven Design (DDD) ile Aggregate, ValueObject, Domain Event eklenebilirdi. Daha güçlü ama bu projenin karmaşıklık düzeyi için aşırı engineering olurdu.

**Seçim:** Clean Architecture, test edilebilirlik ve sorumluluk ayrımı açısından doğru denge noktası. Core'un hiçbir bağımlılığı yoktur; bu yüzden bir servisi test ederken tüm projeyi ayağa kaldırmak gerekmez.

### 💡 Mülakat Soruları

**S: "Dependency Rule nedir, neden önemlidir?"**

C: Dependency Rule, bağımlılıkların yalnızca dışarıdan içeri akabileceği kuralıdır. Api, Infrastructure'ı kullanabilir; ama Core hiçbir zaman Infrastructure'ı import edemez. Bu, Core'un framework-agnostic kalmasını sağlar. Teorik olarak EF Core'u başka bir ORM ile değiştirsen Core tek satır değişmez.

**S: "Application katmanı Infrastructure'ı nasıl kullanıyor, ama bağımlı değil?"**

C: Dependency Inversion Principle (DIP) ile. Application katmanı `IUnitOfWork` interface'ini tanımlar; Infrastructure bu interface'i `UnitOfWork` sınıfıyla implement eder. `Program.cs`'de DI ile bağlanır: `services.AddScoped<IUnitOfWork, UnitOfWork>()`. Application servisleri, `IUnitOfWork`'ü constructor'larında alır; gerçek sınıfı asla görmez.

### ⚠️ Sık Yapılan Hatalar

- Core katmanında `using Microsoft.EntityFrameworkCore` görmek: bu, bağımlılık kuralını çiğnemek anlamına gelir.
- `IQueryable<T>` döndüren repository metotları: `IQueryable` EF Core'a özgüdür; bu servis katmanına sızarsa Core bağımsızlığı biter. TaskNest'te repository'ler her zaman `IReadOnlyList<T>` veya somut nesne döner.

---

## 2. Multi-Tenant İzolasyon

### 🎯 Ne yaptık?

Tek veritabanında, tek şemada birden fazla müşterinin (tenant) verilerini izole ettik. Her tenant-scoped entity'ye `TenantId` kolonu ekledik ve EF Core'un global query filter mekanizmasıyla her sorguya otomatik filtre uyguladık.

```csharp
// Her tenant-scoped entity bu interface'i implement eder
public interface ITenantScoped {
    Guid TenantId { get; set; }
}

// DbContext'te her tablo için bir kez tanımlandı
modelBuilder.Entity<Workspace>().HasQueryFilter(
    w => !w.IsDeleted && (_tenantProvider.TenantId == null
                          || w.TenantId == _tenantProvider.TenantId)
);
```

`TenantProvider`, request başına `TenantResolutionMiddleware` tarafından JWT'deki `tenant_id` claim'inden doldurulur. Sonraki tüm EF Core sorgularında bu filtre otomatik devreye girer.

### 🤔 Neden böyle yaptık?

**3 Multi-Tenancy Stratejisi:**

| Strateji | Avantaj | Dezavantaj |
|----------|---------|------------|
| **Separate Database** | Tam izolasyon, kolay backup | Her tenant için ayrı DB; 1000 tenant = 1000 DB yönetimi |
| **Separate Schema** | İyi izolasyon, ortak migration | Schema başına bağlantı yönetimi karmaşık |
| **Shared DB + TenantId** | Tek migration, az kaynak | Filtre hataları veri sızıntısına yol açabilir |

TaskNest `Shared DB + TenantId` seçti. Gerekçe: Bu büyüklükte SaaS için operasyonel maliyet kabul edilebilir; filter katmanı EF Core seviyesinde olduğu için uygulama koduna sızmaz.

**Combined filter pattern** — `!IsDeleted && (TenantId == null || TenantId == provider.TenantId)`:
- `TenantId == null` durumu background job'lar için. Hangfire job'ı çalışırken HTTP context yoktur; `TenantProvider.TenantId` null döner. Bu durumda filtre sadece `!IsDeleted` olur, tüm tenant'lar görünür. Bu *kasıtlı* bir tasarım kararıdır.
- `IgnoreQueryFilters()` sadece `AttachmentRepository.GetExpiredSoftDeletedAsync` gibi özel temizleme metotlarında kullanılır.

**Cross-tenant 404 stratejisi:** Bir tenant, başka bir tenant'ın verisine erişmeye çalışırsa 403 değil 404 döner. Gerekçe: 403, "kaynak var ama yetkin yok" der ve varlığı ifşa eder. 404 ise "böyle bir şey yok" der — information disclosure'ı engeller.

### 💡 Mülakat Soruları

**S: "EF Core global query filter nedir, ne zaman bypass edilir?"**

C: `HasQueryFilter()` ile tanımlanan, her LINQ sorgusuna otomatik eklenen bir WHERE koşuludur. `IgnoreQueryFilters()` ile bypass edilir. Kullanım senaryoları: soft-deleted kayıtları temizleyen background job'lar, admin dashboard'u (tüm tenant'ları görmesi gereken), audit/reporting sorguları.

**S: "TenantProvider neden Singleton değil Scoped?"**

C: Her HTTP request'e ait farklı bir tenant vardır. Singleton olsaydı, istek A'nın tenant'ı istek B'ye sızardı — ciddi bir güvenlik açığı. Scoped lifetime, her request için yeni bir `TenantProvider` instance'ı oluşturulmasını garantiler.

### ⚠️ Sık Yapılan Hatalar

- `HasQueryFilter` bir entity için iki kez çağrılmak: EF Core runtime'da bunu kabul eder ama sadece son filter uygulanır. TaskNest'te Combined Filter ile tek bir çağrıda her iki koşul birleştirildi.
- SignalR hub'ında TenantResolutionMiddleware çalışmaz: HTTP middleware pipeline SignalR connection'ı yakalamaz. `JoinBoard` metodunda `SetTenantFromJwt()` manuel çağrısı yapılması gerekir. Bu bug Phase 3'te yakalandı.

---

## 3. JWT Authentication

### 🎯 Ne yaptık?

Stateless authentication için JWT (JSON Web Token) kullandık. Her başarılı login'de iki token üretilir: kısa ömürlü `accessToken` (1 saat) ve uzun ömürlü `refreshToken` (14 gün). Refresh token, veritabanında SHA-256 hash'i ile saklanır; ham değer yalnızca HTTP response'da döner.

### 🤔 Neden böyle yaptık?

**Access token neden kısa ömürlü?** Çalınırsa zararı sınırlandırmak için. Token blacklist'i olmadığından (stateless design) süresi dolana kadar geçerlidir. 1 saat, kullanılabilirlik ve güvenlik arasında iyi bir denge.

**Refresh token neden ayrı?** Access token süresi dolunca kullanıcıyı yeniden login'e zorlamak yerine, sessizce yeni bir access token almak için. Refresh token uzun ömürlüdür ama veritabanında kontrol edildiğinden iptal edilebilir (revocation).

**JWT Claims:**
```
sub       → userId (JWT standardı, kullanıcı kimliği)
email     → kullanıcı e-postası
tenant_id → hangi tenant'a ait
role      → Owner / Admin / Member (kısa isim kasıtlı)
jti       → token'ın benzersiz ID'si (replay attack önlemi)
iat       → issued at (üretim zamanı)
exp       → expiration (süre dolumu)
iss       → issuer ("TaskNest")
aud       → audience ("TaskNest.Api")
```

**`MapInboundClaims = false` ve `DefaultInboundClaimTypeMap.Clear()` neden?**

.NET JWT middleware, varsayılan olarak `sub` claim'ini `ClaimTypes.NameIdentifier` adlı uzun URL string'ine dönüştürür. Bu yüzden `User.FindFirstValue("sub")` null döner. Bu iki satır, dönüşümü devre dışı bırakarak kısa isimlerin korunmasını sağlar. **Phase 1'de bu bug yakalandı** — tüm authenticated endpoint'ler 500 veriyordu.

**`role` vs `ClaimTypes.Role`:**
`ClaimTypes.Role` = `http://schemas.microsoft.com/ws/2008/06/identity/claims/role` — uzun bir URL. JWT'de `role` kısa ismi tercih edildi, `TokenValidationParameters.RoleClaimType = "role"` ile bağlandı.

**SignalR query string token:**
SignalR WebSocket bağlantılarında Authorization header gönderilemez; token query string'de gelir (`?access_token=...`). `OnMessageReceived` event'inde URL parametresinden token okunarak Bearer header gibi işlenir.

### 💡 Mülakat Soruları

**S: "JWT'nin dezavantajı nedir?"**

C: Stateless olduğu için token blacklist zor. Kullanıcıyı hemen logout yapmak istersen access token'ı invalidate edemezsin; süresi dolana kadar geçerli kalır. Çözüm: kısa süre + refresh token rotation. Ya da Redis'te blacklist tutmak (ama bu stateless avantajını yitirir).

**S: "Refresh token rotation nedir?"**

C: Her refresh işleminde eski token iptal edilir, yeni bir token üretilir ve response'da döner. Bu, token theft detection için faydalıdır: çalınan bir refresh token kullanılırsa hem saldırgan hem kurban yenileme dener; eski token yeniden kullanılınca anomali tespit edilebilir.

### ⚠️ Sık Yapılan Hatalar

- `MapInboundClaims = false` eklemeyi unutmak: `User.FindFirstValue("sub")` null döner; tüm authenticated endpoint'ler 500 verir. TaskNest'te Phase 1'de bu yaşandı.
- Refresh token'ı localStorage'da saklamak: XSS saldırısına açık. TaskNest'te `sessionStorage` (MVP) kullanıldı; production'da `httpOnly cookie` tercih edilmeli.

---

## 4. BCrypt Password Hashing

### 🎯 Ne yaptık?

Kullanıcı şifrelerini veritabanında düz metin veya tersine çevrilebilir şifreleme ile saklamamak için BCrypt kullandık. `work factor = 11` ile (2^11 ≈ 2048 iterasyon) her hash yaklaşık 300ms sürer.

### 🤔 Neden böyle yaptık?

**Hash vs Encrypt:** Encrypt → şifrelenmiş veri anahtar ile geri açılır (iki yönlü). Hash → tek yönlü; plain text geri elde edilemez. Şifre doğrulamasında plain text'e gerek yoktur; sadece aynı şifrenin aynı hash'i üretip üretmediği kontrol edilir.

**BCrypt vs SHA256 + salt:**
SHA256 çok hızlıdır; GPU'larla saniyede milyarlarca deneme yapılabilir (brute force). BCrypt kasıtlı olarak yavaştır ve `cost factor` ile yavaşlığı ayarlanabilir. Ek olarak BCrypt salt'ı hash içine gömer; ayrıca saklamaya gerek yoktur.

**Work factor 11 ne demek?**
`2^11 = 2048` iterasyon. Her iterasyon ek işlem demek. Work factor 12 yapılırsa iki kat daha yavaş. Sunucu donanımı güçlendikçe work factor artırılabilir; eski hash'ler login'de lazy migrate edilebilir.

**Timing-safe login:**
`user == null` durumunda bile BCrypt.Verify çağrısı yapılır (dummy hash ile). Gerekçe: "Kullanıcı yok" durumunu "Şifre yanlış" durumundan ayırt eden timing farkı (5ms vs 300ms) olmadan saldırgan user enumeration yapabilir.

### 💡 Mülakat Soruları

**S: "Neden MD5 veya SHA256 şifre için kullanılmaz?"**

C: MD5 ve SHA256 genel amaçlı hash fonksiyonlarıdır; hız için tasarlanmıştır. Bu yüzden brute force saldırılarına çok açıktır. Şifre hashing için tasarlanmış algoritmalar (BCrypt, scrypt, Argon2) kasıtlı olarak yavaşlatılmıştır ve bu yavaşlık ayarlanabilir.

**S: "Salt nedir, BCrypt neden salt saklamayı gerektirmez?"**

C: Salt, aynı şifrenin farklı hash'ler üretmesini sağlayan rastgele bir değerdir (rainbow table saldırısını engeller). BCrypt, salt'ı hash'in içine gömer — `$2a$11$<salt><hash>` formatında. Veritabanında tek kolon yeterlidir.

### ⚠️ Sık Yapılan Hatalar

- Work factor'ü çok yüksek seçmek: Kullanıcı login'de 3-5 saniye bekler. `11` → ~300ms makul. `14` → ~2 saniye, çok uzun.
- FluentValidation'da şifre kuralını tek karmaşık regex ile yazmak: fail olduğunda hangisinin eksik olduğunu söyleyen mesaj üretilemez. TaskNest'te 3 ayrı `Matches` rule tercih edildi.

---

## 5. Soft Delete Pattern

### 🎯 Ne yaptık?

Kayıtları fiziksel olarak silmek yerine `IsDeleted = true` ile işaretledik. `SaveChangesAsync` override'ı, EF Core'un `EntityState.Deleted` statüsündeki entity'lerini otomatik olarak `EntityState.Modified + IsDeleted = true`'ya çevirir. Bazı özel durumlar için `HardDeleteIds` HashSet ile gerçek silme de mümkündür.

```csharp
foreach (var entry in ChangeTracker.Entries<ISoftDeletable>()
    .Where(e => e.State == EntityState.Deleted))
{
    if (HardDeleteIds.Contains(entry.Entity.Id)) continue; // gerçek sil
    entry.State = EntityState.Modified;
    entry.Entity.IsDeleted = true;
    entry.Entity.DeletedAt = DateTime.UtcNow;
}
```

### 🤔 Neden böyle yaptık?

**Neden soft delete?**
- Audit trail: "Kim ne zaman sildi?" sorusu yanıtlanabilir.
- Geri alma: Yanlışlıkla silinen veri restore edilebilir.
- Referential integrity: Başka tablolarla ilişkili kayıtları silmek cascade sorunları yaratabilir.

**Dezavantajlar:** Tablolar şişer; sorgu performansı düşebilir (filtered index ile azaltılır). `Unique constraint` sorunları: aynı e-posta ile tekrar kayıt olunabilmeli → `HasFilter("[IsDeleted] = 0")` ile filtered unique index.

**HardRemove kullanımı:**
Hangfire cleanup job'ları gerçek silme yapar: 30 günden eski refresh token'lar ve soft-deleted attachment'lar. `repository.HardRemove(entity)` → `context.HardDeleteIds.Add(entity.Id)` → `repository.Remove(entity)` sırası takip edilir.

### 💡 Mülakat Soruları

**S: "Soft delete ile unique constraint nasıl birlikte çalışır?"**

C: `email UNIQUE` constraint'i varsa, soft-deleted bir kullanıcının e-postası ile yeni kayıt oluşturulamaz. Çözüm: filtered unique index — `WHERE [IsDeleted] = 0`. Sadece aktif kayıtlar unique kontrolünden geçer. EF Core'da `HasIndex(u => u.Email).IsUnique().HasFilter("[IsDeleted] = 0")` ile tanımlanır.

**S: "Soft delete global query filter ile nasıl entegre olur?"**

C: Global filter `!entity.IsDeleted` koşulunu içerir. Soft-deleted kayıtlar tüm LINQ sorgularından otomatik olarak dışlanır. `IgnoreQueryFilters()` ile admin veya cleanup job'ları bu filtreyi bypass eder.

---

## 6. Repository + Unit of Work

### 🎯 Ne yaptık?

`IGenericRepository<T>` interface'i ile temel CRUD operasyonlarını soyutladık. Her entity için ihtiyaç duyulan özel sorgular, türetilmiş spesifik interface'lere (`IUserRepository`, `IWorkspaceRepository` vb.) eklendi. `IUnitOfWork` hepsini toplar ve `SaveChangesAsync` ile transaction yönetimini sağlar.

### 🤔 Neden böyle yaptık?

**Neden Repository pattern?**
1. Test edilebilirlik: Servis testlerinde `Mock<IUserRepository>` kullanılır; gerçek DB gerekmez.
2. Sorgu kodu Application katmanında tekrar etmez.
3. LINQ ifadeleri Infrastructure'da kapsüllenmiş; Application katmanı `IQueryable` görmez.

**Eleştirilen yönler:**
"Generic repository, EF Core'un yeteneklerini gizler; `DbSet<T>` zaten repository'dir." — Doğru. Ama test isolation için soyutlama değer katar.

### 💡 Mülakat Soruları

**S: "Unit of Work ne işe yarar?"**

C: Birden fazla repository operasyonunu tek bir transaction'da gruplar. Örneğin: kullanıcı oluştur + workspace oluştur + workspace member ekle → hepsi tek `SaveChangesAsync` ile commit edilir. Biri başarısız olursa tümü rollback edilir.

**S: "Neden her servis `DbContext`'i doğrudan inject etmez?"**

C: Test edilebilirlik. `DbContext` mock'lamak zordur; `IUnitOfWork` mock'lamak kolaydır. Ayrıca Application katmanı, Infrastructure detaylarını görmemeli.

---

## 7. FluentValidation

### 🎯 Ne yaptık?

Gelen HTTP request DTO'larını FluentValidation kurallarıyla doğruladık. Her DTO için ayrı validator sınıfı yazıldı. `ValidationActionFilter` global olarak kaydedildi; her request'te ilgili validator otomatik çalışır.

### 🤔 Neden böyle yaptık?

**Data Annotations vs FluentValidation:**
- Annotations: `[Required]`, `[MaxLength(100)]` — basit durumlar için yeterli ama koşullu kurallar, cross-field validation veya custom message yazmak zorlaşır.
- FluentValidation: Zengin kural seti, testlenebilir validator sınıfları, IoC entegrasyonu.

**`RuleLevelCascadeMode = CascadeMode.Stop`:**
Bir field için birden fazla rule varsa, ilk başarısız olan rule'dan sonra aynı field için kalan rule'lar çalışmaz. UX açısından: kullanıcıya aynı anda 3 farklı hata vermek yerine en kritik olanı göster.

**Şifre validasyonu 3 ayrı `Matches`:**
```csharp
RuleFor(x => x.Password)
    .Matches("[A-Z]").WithMessage("En az bir büyük harf gereklidir.")
    .Matches("[a-z]").WithMessage("En az bir küçük harf gereklidir.")
    .Matches(@"\d").WithMessage("En az bir rakam gereklidir.");
```
Tek karmaşık regex yerine 3 ayrı: her eksik kural için ayrı mesaj gösterilebilir.

### ⚠️ Phase 1'deki Sistematik Bug (önemli — mülakatta anlat)

**Sorun:** FluentValidation validator'ları DI'ya register edilmişti ama hiçbir şey onları çağırmıyordu. `POST /api/workspaces` endpoint'ine geçersiz veri (örn: `color: "kırmızı"`) gönderilince 201 dönüyordu.

**Root cause:** `FluentValidation.AspNetCore` paketi olmadan `AddFluentValidationAutoValidation()` çağrılamaz. Ekstra paket bağımlılığından kaçınmak için `ValidationActionFilter` yazıldı:

```csharp
public class ValidationActionFilter : IAsyncActionFilter {
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next) {
        foreach (var arg in context.ActionArguments.Values) {
            var validatorType = typeof(IValidator<>).MakeGenericType(arg!.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is IValidator validator) {
                var result = await validator.ValidateAsync(new ValidationContext<object>(arg));
                if (!result.IsValid) {
                    context.Result = new BadRequestObjectResult(...);
                    return;
                }
            }
        }
        await next();
    }
}
```

Bu filter `options.Filters.Add<ValidationActionFilter>()` ile global kaydedildi.

### 💡 Mülakat Soruları

**S: "FluentValidation neden Data Annotations'tan üstündür?"**

C: Testlenebilirlik, koşullu kurallar ve cross-field validation. Örneğin "başlangıç tarihi bitiş tarihinden önce olmalı" gibi kurallar `.Must()` ile tek satırda yazılır. Data Annotation ile custom attribute sınıfı yazmak gerekir.

**S: "ValidationActionFilter neden gerekli oldu?"**

C: FluentValidation'ı ASP.NET Core pipeline'ına bağlamak için ya `FluentValidation.AspNetCore` paketi kullanılır ya da özel bir `IAsyncActionFilter` yazılır. TaskNest'te ekstra paket bağımlılığından kaçınmak için filter tercih edildi.

---

## 8. AutoMapper + Profile

### 🎯 Ne yaptık?

Entity → DTO dönüşümlerini AutoMapper ile yönetiyoruz. Her katman için ayrı Profile sınıfları yazdık. Positional C# record'lar için `ConstructUsing` kullanımı zorunludur.

### 🤔 Neden böyle yaptık?

**Manuel mapping vs AutoMapper:**
Manuel mapping'de her DTO için onlarca `dto.Name = entity.Name` satırı yazılır. AutoMapper convention-based olarak eşleştirir; sadece farklı isimli veya hesaplanmış field'lar için açık mapping gerekir.

**Positional record + ConstructUsing (Phase 2'de öğrenilen ders):**
```csharp
// Bu PATLAR — positional record, no-arg constructor yok:
CreateMap<User, UserDto>();

// DOĞRU:
CreateMap<User, UserDto>()
    .ConstructUsing(s => new UserDto(s.Id, s.Email, s.FirstName, ...))
    .ForAllMembers(opt => opt.Ignore()); // validation için
```

AutoMapper v12, positional record'lar için varsayılan convention mapping'i kullanamaz; tüm argümanlar açıkça verilmelidir. `ForAllMembers(Ignore)` eklemezsen `AssertConfigurationIsValid()` "unmapped property" hatası verir.

**`ctx.Mapper.Map<>()` ile nested mapping:**
`TaskDetailDto` içinde `SubtaskDto[]` varsa, `ConstructUsing` içinde `ctx.Mapper.Map<IReadOnlyList<SubtaskDto>>(entity.Subtasks)` çağrısı yapılır. Bu sayede `SubtaskMappingProfile`'daki kural tekrar kullanılır.

### 💡 Mülakat Soruları

**S: "AssertConfigurationIsValid() neden önemlidir?"**

C: AutoMapper config'deki unmapped property veya yanlış tip mapping'lerini runtime'da değil test zamanında yakalar. TaskNest'te `AllMappingProfiles_ConfigurationIsValid()` testi bu amaçla yazıldı. Phase 3'te bulunan "Subtask → SubtaskSummaryDto mapping eksik" bug'ını production'a gitmeden yakadı.

**S: "ProjectTo<> ile Map<> farkı nedir?"**

C: `Map<>` — entity'yi hafızaya çeker, sonra map eder. `ProjectTo<>` — EF Core LINQ expression'ını SQL'e çevirir; veritabanında direkt DTO shape'inde sütunlar çekilir. Büyük collection'lar için `ProjectTo<>` çok daha performanslı. TaskNest'te `Map<>` kullanıldı; `ProjectTo<>` Phase 6 optimizasyonu.

---

## 9. Global Exception Middleware + Domain Exceptions

### 🎯 Ne yaptık?

Her controller'a try-catch yazmak yerine, tüm exception'ları tek bir `GlobalExceptionMiddleware` yakalar ve HTTP response'a dönüştürür. Domain exception hiyerarşisi tanımlandı:

```
DomainException (base)
├── EntityNotFoundException    → 404
├── ForbiddenException         → 403
├── BusinessRuleException      → 422
└── ValidationException        → 400
```

```csharp
var task = await _uow.Tasks.GetByIdAsync(id, ct)
    ?? throw new EntityNotFoundException("Task", id);
```

### 🤔 Neden böyle yaptık?

**try-catch everywhere'in sorunu:** Controller'larda aynı exception handling kodu tekrar eder. Global middleware ile: business logic exception fırlatır, middleware HTTP dönüşümünü yapar, controller temiz kalır.

**404 vs 403 (information disclosure):**
Bir kullanıcı başka tenant'ın verisine erişmeye çalışırsa `403 Forbidden` değil `404 Not Found` döner. 403, "kaynak var ama yetkisiz" demektir — saldırgana kaynağın varlığını teyit eder. 404 ise "böyle bir şey yok" — tenant izolasyonu bilgi ifşasını engeller.

### 💡 Mülakat Soruları

**S: "Neden service katmanında exception fırlatmak controller'da if-else yazmaktan daha iyi?"**

C: İki gerekçe: (1) Single Responsibility — servis veri işleme sorumluluğunu taşır, HTTP status kodu belirleme değil. (2) Reusability — aynı servis SignalR hub'dan, background job'dan çağrılabilir; hepsinde aynı 404 mantığı otomatik çalışır.

**S: "HttpContext.TraceIdentifier ne işe yarar?"**

C: Her request için benzersiz bir ID. Exception response'a eklenir; log'da bu ID aranarak tüm request trace'i bulunabilir. Distributed tracing ve debugging için kritik.

---

## 10. Dependency Injection Lifetimes

### 🎯 Ne yaptık?

ASP.NET Core'un built-in DI container'ını kullandık. Her servis/sınıf için doğru lifetime seçimi yapıldı.

| Lifetime | Oluşturma Sıklığı | TaskNest Kullanımı |
|----------|-------------------|-------------------|
| **Singleton** | Uygulama başında bir kez | `IBlobStorageService` — stateless, thread-safe |
| **Scoped** | Her HTTP request'te bir kez | `DbContext`, `IUnitOfWork`, `ITenantProvider`, tüm service'ler |
| **Transient** | Her inject'te yeni | Küçük utility sınıflar |

**DbContext neden Scoped?**
Bir request içinde birden fazla servis aynı transaction'ı paylaşmalıdır. Singleton olsaydı: farklı request'ler aynı DbContext'i paylaşırdı → thread-safety sorunları. Transient olsaydı: her inject'te yeni DbContext → `SaveChanges` farklı instance'da çağrılır, veri kaybolur.

**DI Extension Method Pattern:**
```csharp
// Her katman kendi register'larını bilir
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
// Program.cs temiz kalır
```

### 💡 Mülakat Soruları

**S: "Captive dependency nedir?"**

C: Uzun ömürlü bir servis (Singleton), kısa ömürlü bir servisi (Scoped) inject ederse captive dependency oluşur. Singleton bir kez oluşturulur; Scoped dependency o anda capture edilir ve tüm uygulama ömrü boyunca değişmez — yanlış davranışa yol açar. ASP.NET Core bunu development modunda hata olarak yakalar.

**S: "`AddScoped` ile `AddTransient` arasında neden genellikle Scoped tercih edilir?"**

C: Scoped servisler request içinde paylaşılır; bu, aynı transaction, aynı DbContext, aynı state demektir. Transient her inject'te yeni instance → Unit of Work pattern'de state tutarsızlıkları yaratır.

---

## 11. Test Disiplini

### 🎯 Ne yaptık?

İki tip test: **Unit test** (tek bir servis/sınıfı mock bağımlılıklarla izole test) ve **Integration test** (WebApplicationFactory + InMemory DB ile gerçek HTTP pipeline end-to-end). Her endpoint için 3 test senaryosu: happy path, validation negative, authorization negative (cross-tenant). Toplamda 220 test.

### 🤔 Neden böyle yaptık?

**Unit test için Moq:**
```csharp
var mockUow = new Mock<IUnitOfWork>();
mockUow.Setup(u => u.Users.GetByIdAsync(It.IsAny<Guid>(), default))
       .ReturnsAsync(fakeUser);
var sut = new UserService(mockUow.Object, ...);
```
Gerçek DB olmadan, milisaniyeler içinde servis davranışı test edilir.

**Integration test + InMemory database:**
```csharp
public class CustomWebApplicationFactory : WebApplicationFactory<Program> {
    protected override void ConfigureWebHost(IWebHostBuilder builder) {
        builder.ConfigureServices(services => {
            services.AddDbContext<TaskNestDbContext>(o =>
                o.UseInMemoryDatabase("TestDb")
                 .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
    }
}
```
InMemory database transaction desteklemez; `TransactionIgnoredWarning` suppress edilmezse test patlar.

**Tenant isolation testi neden kritik:**
```csharp
[Fact]
public async Task GetTask_CrossTenantTask_Returns404() {
    var (_, taskIdA) = await SetupWithTaskAsync(); // Tenant A
    var clientB = CreateClient(); // Tenant B, ayrı JWT
    var response = await clientB.GetAsync($"/api/tasks/{taskIdA}");
    response.StatusCode.Should().Be(HttpStatusCode.NotFound);
}
```
Bu test yoksa, global query filter yanlış yazılmış olsa bile hiç fark edilmeyebilir — production'da veri sızıntısı olur.

**`[Collection("Integration")]`:**
Serilog ve JWT static state çakışmasını önlemek için integration testler sequential çalıştırılır.

### 💡 Mülakat Soruları

**S: "Unit test ile Integration test'in tercih kriterleri nelerdir?"**

C: Unit test → iş mantığını, edge case'leri, domain rule'ları hızlı test etmek için. Integration test → katmanların birlikte doğru çalıştığını, serialization'ı, routing'i, auth middleware'ini test etmek için. Rule of thumb: unit test çok ve hızlı; integration test az ama kritik akışlar için şart.

**S: "FluentAssertions neden `Assert.Equal` yerine tercih edilir?"**

C: Hata mesajı okunabilirliği. `Assert.Equal(404, (int)response.StatusCode)` → "Expected 404, got 200". `response.StatusCode.Should().Be(HttpStatusCode.NotFound)` → zengin, okunabilir hata mesajı. Ayrıca zincirleme: `.And.`, `.Which.` ile tek satırda çoklu assertion.

---

## 12. Conventional Commits

### 🎯 Ne yaptık?

Git commit mesajlarını `<type>(<scope>): <description>` formatında yazdık.

```
feat(auth): add JWT refresh token rotation
fix(mapping): add missing AutoMapper configs for nested DTOs
chore(deps): upgrade EF Core to 8.0.10
test(task): add integration test for cross-tenant isolation
docs(readme): rewrite as production-grade portfolio showcase
```

### 🤔 Neden böyle yaptık?

1. `git log --oneline` okunabilir — "bu commit ne yaptı" saniyede anlaşılır.
2. Semantic versioning ile otomatik CHANGELOG üretilebilir.
3. PR'lar kategorize edilir; code review hızlanır.
4. CI/CD'de `fix` commit'leri otomatik hotfix pipeline'ı tetikleyebilir.

**Type'lar:**

| Type | Kullanım |
|------|---------|
| `feat` | Yeni özellik → minor version bump |
| `fix` | Bug düzeltme → patch version bump |
| `feat!` / `BREAKING CHANGE` | API değişikliği → major version bump |
| `chore` | Maintenance (paket güncelleme, config) |
| `refactor` | Davranış değişmeden yapısal değişiklik |
| `test` | Test ekleme/düzenleme |
| `docs` | Dokümantasyon |
| `perf` | Performans iyileştirme |

### 💡 Mülakat Soruları

**S: "Conventional commits neden 'feat' ve 'fix' ayrımı yapar?"**

C: Semantic versioning bağlantısı. `fix` = bug düzeltme → patch version (1.0.1). `feat` = yeni özellik → minor version (1.1.0). `feat!` veya `BREAKING CHANGE` footer → major version (2.0.0). `standard-version` veya `semantic-release` gibi araçlar bu pattern'e göre otomatik sürüm üretir.

**S: "Git commit'te scope zorunlu mu?"**

C: Hayır, isteğe bağlı. Ama büyük projelerde scope eklemek `git log --grep "feat(auth)"` ile filtreli arama yapmayı kolaylaştırır. TaskNest'te her commit'te scope kullanıldı: `fix(task-detail)`, `feat(frontend)` vb.

---

## Mülakat Cheat Sheet

| Konu | 1 Cümle Tanım | Mülakat Sorusu | Cevap Anahtarı |
|------|--------------|----------------|----------------|
| **Clean Architecture** | Bağımlılıklar dışarıdan içe akar; Core'un dependency'si yoktur | "Dependency Rule nedir?" | Core hiçbir katmana bağlı değil; Infrastructure, Core'u implement eder; DIP ile bağlanır |
| **Multi-Tenancy** | Tek DB'de TenantId + global query filter ile izolasyon | "Cross-tenant 404 neden 403 değil?" | 403 varlığı ifşa eder; 404 information disclosure'ı önler |
| **JWT** | Stateless auth; access 1h + refresh 14d; SHA-256 hash DB'de | "Refresh token rotation nedir?" | Her refresh'te eski token iptal, yeni üretilir; theft detection sağlar |
| **BCrypt** | Kasıtlı yavaş, adaptive hash; salt gömülü | "Neden MD5 şifre için yanlış?" | MD5 çok hızlı; GPU brute force mümkün; BCrypt cost factor ile yavaşlatılır |
| **Soft Delete** | IsDeleted=true; SaveChangesAsync override ile otomatik | "Soft delete + unique constraint?" | Filtered unique index: `WHERE IsDeleted = 0` ile sadece aktif kayıtlar kontrol edilir |
| **Repository + UoW** | Sorgu soyutlama + tek transaction yönetimi | "Unit of Work ne yapar?" | Birden fazla operasyonu tek commit'e gruplar; biri başarısızsa tümü rollback |
| **FluentValidation** | Testlenebilir, kademeli validation; pipeline bug Phase 1'de yakalandı | "Neden ValidationActionFilter gerekti?" | `FluentValidation.AspNetCore` paketsiz pipeline entegrasyonu için custom filter yazıldı |
| **AutoMapper** | Entity → DTO convention mapping; positional record = ConstructUsing | "AssertConfigurationIsValid ne yakalar?" | Unmapped property, eksik type map — test zamanında, runtime değil |
| **GlobalExceptionMiddleware** | Tüm exception'ları tek yerden yakalar ve HTTP'ye çevirir | "Neden her controller'da try-catch değil?" | DRY, Single Responsibility, tüm çağrı noktalarında otomatik çalışır |
| **DI Lifetimes** | Singleton / Scoped / Transient | "DbContext neden Scoped?" | Request içinde paylaşılan transaction; Singleton → thread-safety sorunu; Transient → state tutarsızlığı |
| **Test Disiplini** | Unit (Moq) + Integration (WebApplicationFactory) | "Tenant isolation testi neden kritik?" | Global filter yanlış yazılırsa production'da veri sızıntısı olur |
| **Conventional Commits** | `feat/fix/chore` prefix'li commit message formatı | "feat ve fix neden ayrı?" | Semantic versioning bağlantısı; `fix` = patch, `feat` = minor, `feat!` = major version |

---

> **Sonraki Rehber:** `PHASE_2_LEARNING.md` — Workspaces, Projects, RBAC, Invitation Flow, Position Calculator, kanban sıralama algoritması, multi-level permission sistemi.
