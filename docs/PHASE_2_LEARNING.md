# TaskNest — Phase 2 Öğrenme Rehberi
## Workspace + Project + Board Hiyerarşi + Üye Yönetimi + Authorization

> Phase 1'in temeli üzerine inşa edildi. Bu rehberi okumadan önce PHASE_1_LEARNING.md'yi tamamlamış olman bekleniyor.

---

## Phase 1'den Devamı — Kavramlar Nasıl Genişledi

Phase 1'de kurduğun temel, Phase 2'de yoğun biçimde kullanıldı:

- **Multi-Tenant Global Filter:** Workspace, Project, Board, List entity'leri `ITenantScoped` implement eder; her sorguya `TenantId` filtresi otomatik eklenir. Phase 1'de öğrendiğin pattern değişmeden ölçeklendi.
- **JWT `role` claim:** `WorkspaceAuthorizationService`, her operasyon için JWT'deki `role` claim'ini ve `WorkspaceMember/ProjectMember` tablolarını birlikte değerlendirir. Tenant-level role ile resource-level role arasındaki köprü burada kurulur.
- **FluentValidation + ValidationActionFilter:** Phase 2'de 10+ yeni validator yazıldı (CreateWorkspaceValidator, InviteUserValidator vb.); filter global olduğundan tüm yeni endpoint'ler otomatik kapsama girdi.
- **Soft Delete:** Workspace → Project → Board → List cascade'i soft delete üzerinden yönetildi; fiziksel silme yerine `IsDeleted = true` zinciri.
- **Conventional Commits:** Phase 2'de `feat(workspace)`, `feat(project)`, `fix(auth)` pattern'i tutarlı biçimde devam etti.

---

## 1. Orta Katman Authorization — En Kritik Tasarım Kararı

### 🎯 Ne yaptık?

Her servis metodunun başında `WorkspaceAuthorizationService.EnsureCanAccessProjectAsync()` veya `EnsureCanManageProjectAsync()` çağrısı yapıldı. Bu katman, kullanıcının ilgili kaynağa erişip erişemeyeceğini tek bir yerde belirler.

```csharp
public async Task<TaskDetailDto> GetByIdAsync(Guid userId, Guid taskId, ...) {
    var task = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct)
        ?? throw new EntityNotFoundException("Task", taskId);

    // Authorization check — servis başında, her zaman
    await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

    return _mapper.Map<TaskDetailDto>(task);
}
```

### 🤔 Neden böyle yaptık?

**"Defense in Depth" — 3 Katman:**

```
Layer 1: Controller → [Authorize(Roles = "Owner,Admin")]
         (HTTP katmanı, JWT kontrol eder)

Layer 2: Service → EnsureCanAccessProjectAsync()
         (business logic, kaynak bazlı kontrol)

Layer 3: EF Core Global Query Filter → TenantId == provider.TenantId
         (veri katmanı, tenantı sızdırmaz)
```

Yalnızca Layer 1 olsaydı: JWT geçerli ama kullanıcı o workspace'in üyesi olmayabilir. Yalnızca Layer 3 olsaydı: başka tenant'ın verisi görünmez ama aynı tenant içindeki izinsiz erişim engellenemez.

**Neden Controller filter'ı yetmez?**
`[Authorize(Roles = "Member")]` JWT token'daki tenant-level role'ü kontrol eder. Ama bir `Member`, tenant içinde olduğu her workspace'e erişebilmeli mi? Hayır. Workspace üyesi olmayan `Member`, o workspace'e erişememelidir. Bu kontrol resource-level'da yapılır; JWT bilmez.

**EnsureCanAccessAsync vs EnsureCanManageAsync:**
- `EnsureCanAccess` → read-only işlemler için; workspace'in member'ı olmak yeterli
- `EnsureCanManage` → yazma/silme işlemleri; workspace'in Admin/Owner'ı olmak gerekir

### 💡 Mülakat Soruları

**S: "Role-based authorization ile resource-based authorization farkı nedir?"**

C: Role-based (RBAC) → "bu kullanıcı Admin rolünde mi?" — global. Resource-based → "bu kullanıcının bu spesifik workspace'e erişim yetkisi var mı?" — kaynak özelinde. TaskNest her ikisini birlikte kullanır: JWT'deki `role` claim tenant-level RBAC, `WorkspaceMember` tablosu resource-level authorization sağlar.

**S: "Eğer authorization mantığını controller'a koyarsaydın ne olurdu?"**

C: DRY ihlali — aynı kontrol her controller action'ında tekrar edilirdi. Test zorluğu — her controller test edilmeli. Gözden kaçırma riski — bir action'da unutulabilir. Servis katmanında merkezi tutmak, tüm çağrı noktalarını (controller, SignalR hub, background job) otomatik kapsar.

### ⚠️ Sık Yapılan Hatalar

- Authorization check'i endpoint sonunda yapmak: "önce veriyi çek, sonra yetki kontrol et" pattern'i güvenlidir ama gereksiz DB sorgusu içerir. TaskNest'te "önce entity'yi çek (not found kontrolü için), hemen ardından auth check" sırası izlendi.

---

## 2. Resource-Based Access Control (RBAC) Katmanları

### 🎯 Ne yaptık?

Üç seviyeli bir permission sistemi kuruldu:

```
Tenant Level (JWT claim):
  Owner → Her şeye tam erişim
  Admin → Yönetim operasyonları
  Member → Sadece üye olduğu workspace'ler

Workspace Level (WorkspaceMember tablosu):
  Admin → Workspace yönetimi (üye ekle/çıkar, sil)
  Member → Workspace içeriği okuma + yazma

Project Level (ProjectMember tablosu):
  Admin → Project yönetimi
  Member → Task oluşturma, board görme
```

### 🤔 Neden böyle yaptık?

**Neden iki ayrı tablo?** (WorkspaceMember + ProjectMember)
Bir kullanıcı birden fazla workspace'te olabilir, her birinde farklı role sahip olabilir. Aynı kullanıcı bir workspace'teki Project A'da Admin, Project B'de Member olabilir. Tek bir `UserRole` tablosu bu karmaşıklığı yönetemez.

**Performans: Her endpoint'te DB sorgusu mu?**
Evet — `WorkspaceAuthorizationService.EnsureCanAccessProjectAsync()` her çağrıda `WorkspaceMember` tablosuna bakar. Bu bilinçli bir karardır:

- **Cache alternatifi:** Redis'te kullanıcının üyeliklerini cache'le, TTL 5 dakika. Ama: üyelik değişince cache invalidation gerekir; distributed cache altyapısı gerekir; complexity artar.
- **MVP kararı:** Sorgu basit (primary key lookup), EF Core compiled query ile milisaniyeler içinde çözülür. Phase 6'da gerekirse cache eklenebilir.

**Tenant Owner her yerde geçerli:**
```csharp
// WorkspaceAuthorizationService içinde:
if (user.TenantRole == TenantRoles.Owner) return; // her şeye erişim
if (user.TenantRole == TenantRoles.Admin && onlyReadAccess) return;
// yoksa WorkspaceMember tablosuna bak
```
Owner rolü, tüm resource-level kontrolleri atlar.

### 💡 Mülakat Soruları

**S: "Flat permission listesi yerine hierarchical RBAC neden tercih edildi?"**

C: Hierarchical modelde üst role, alt role'ün tüm yetkilerini kapsar (Owner > Admin > Member). Bu, kod tekrarını azaltır — "Admin şunları yapabilir" listesi tutmak yerine "Owner her şeyi yapabilir, Admin bunları yapabilir, Member bunları yapabilir" hiyerarşisi daha clean. Flat listede "AdminCanReadWorkspace, AdminCanWriteWorkspace, ..." gibi yüzlerce permission tanımı gerekir.

**S: "Aynı kullanıcı iki farklı projede farklı role nasıl sahip olur?"**

C: `ProjectMember` tablosunda `(UserId, ProjectId, Role)` kombinasyonu tutulur. Her proje için ayrı satır: `(userId, projectA, Admin)`, `(userId, projectB, Member)`. Sorgu: `await _uow.ProjectMembers.FirstOrDefaultAsync(pm => pm.UserId == userId && pm.ProjectId == projectId)`.

---

## 3. Position-Based Ordering Algoritması

### 🎯 Ne yaptık?

Kanban kartlarının sıralamasını tamsayı index yerine `decimal` position değeriyle yönettik. Bu, listeye yeni eleman eklerken diğer tüm elemanların position'larını güncellemek zorunda kalmamayı sağlar.

```csharp
// PositionCalculator.cs
public static decimal Calculate(decimal? before, decimal? after) {
    if (before == null && after == null) return 100m;      // boş liste
    if (before == null)                  return after!.Value / 2m;   // en başa
    if (after == null)                   return before.Value + 100m; // en sona
    return (before.Value + after.Value) / 2m;             // ortaya
}

public static bool NeedsRebalance(decimal before, decimal after)
    => (after - before) < 0.001m;
```

### 🤔 Neden böyle yaptık?

**Tamsayı sıralama sorunu:**
Eğer kartlar `position = 1, 2, 3, 4, 5` ise ve 2. ile 3. arasına yeni bir kart eklemek istersen: `position = 2.5` yapılabilir ama integer'a sığmaz. Tüm kartları `1, 2, 3, 4, 5, 6` olarak yeniden numaralandırmak zorunda kalırsın — 5 ek UPDATE sorgusu.

**Float/Decimal position avantajı:**
İlk iki kart `100, 200` ise aralarına `150` eklenir. Sadece 1 INSERT, 0 UPDATE. Birkaç ekleme sonra `100, 125, 137.5, 143.75...` gibi değerler küçülür.

**NeedsRebalance threshold:**
Position gap `0.001`'den küçük olduğunda aritmetik ortalamanın hassasiyeti yetersiz kalır. Bu durumda rebalance tetiklenir: tüm kartlar `100, 200, 300...` şeklinde yeniden numaralandırılır. TaskNest'te bu Hangfire job'ına bırakıldı (Phase 6 scope).

**Trello / Jira / Linear'da aynı pattern:**
Bu algoritma, modern kanban araçlarının standart yaklaşımıdır. "LexoRank" (Jira) de benzer mantığı alfabetik sırayla uygular.

### 💡 Mülakat Soruları

**S: "Drag-drop sırasında sadece sürüklenen kartın position'ı mı güncellenir?"**

C: Evet, tek satır UPDATE. Kart A ile B arasına C sürüklenirse: `C.Position = (A.Position + B.Position) / 2`. Diğer kartlar değişmez. Bu, büyük board'larda bile O(1) complexity'de sıralama değişikliği anlamına gelir.

**S: "Position gap 0'a yaklaşınca ne olur?"**

C: `decimal` hassasiyeti sonlu olduğundan bir noktada `(a + a) / 2 == a` durumuna düşülür; aynı position değeri iki karta verilebilir. `NeedsRebalance(before, after)` bunu `gap < 0.001` ile tespit eder. Çözüm: asenkron rebalance job'ı tüm kartları `100, 200, 300...` ile yeniden numaralandırır. TaskNest'te bu Hangfire'a devredildi.

### ⚠️ Sık Yapılan Hatalar

- En başa ekleme için `newPosition = existing.Min() - 100` yazmak: negatif değerlere düşer, sıralama bozulur. Doğrusu `minPosition / 2` — her zaman pozitif kalır.

---

## 4. Cascade Soft Delete Stratejisi

### 🎯 Ne yaptık?

Workspace silindiğinde altındaki tüm hierarchy soft-delete zinciriyle işaretlenir: `Workspace → Project → Board → List → Task (+ Subtask, Comment, Attachment)`. Bu işlem `?force=false` (varsayılan) parametresiyle bloklanabilir; `?force=true` ile zorunlu yapılır.

```csharp
// WorkspaceService.DeleteAsync içinde:
public async Task DeleteAsync(Guid userId, Guid workspaceId, bool force = false, ...)
{
    var ws = await _uow.Workspaces.GetByIdAsync(workspaceId, ct)
        ?? throw new EntityNotFoundException("Workspace", workspaceId);

    await _auth.EnsureCanManageWorkspaceAsync(userId, workspaceId, ct);

    if (!force)
    {
        var hasProjects = await _uow.Projects.ExistsInWorkspaceAsync(workspaceId, ct);
        if (hasProjects)
            throw new BusinessRuleException("WORKSPACE_HAS_PROJECTS",
                "Workspace içinde proje bulunuyor. ?force=true ile silebilirsin.");
    }

    // Cascade soft delete
    await _uow.Workspaces.SoftDeleteCascadeAsync(workspaceId, ct);
    await _uow.SaveChangesAsync(ct);
}
```

### 🤔 Neden böyle yaptık?

**Neden database CASCADE DELETE değil?**
DB cascade delete fiziksel silme yapar — geri alınamaz ve audit trail bozulur. Soft delete ile "Workspace restore" özelliği Phase 6'da eklenebilir. Ayrıca DB cascade'i global query filter ile uyumsuz davranır.

**`?force=false` default neden?**
UX prensibi: destructive operasyonlarda iki kez onay iste. API istemcisi önce "bu workspace'in projeleri var" uyarısını alır, sonra kullanıcıya sorar, `force=true` ile tekrar gönderir.

**Cascade zinciri:**
```
Workspace silinince:
  → Projects.Where(p => p.WorkspaceId == wsId) → IsDeleted = true
    → Boards, Lists, Tasks, Subtasks, Comments, Attachments
```
Bu zincir tek transaction'da gerçekleşir; ya hepsi ya hiç.

### 💡 Mülakat Soruları

**S: "Cascade delete DB seviyesinde vs uygulama seviyesinde farkı nedir?"**

C: DB seviyesinde cascade — hızlıdır, uygulama koduna gerekmez; ama soft delete ile çelişir ve geri alınamaz. Uygulama seviyesinde — soft delete ile uyumlu, audit trail korunur, custom business rule uygulanabilir (`force` parametresi gibi). TaskNest uygulama seviyesini seçti.

**S: "Bir entity silindiğinde SignalR hub'ı nasıl haberdar edilir?"**

C: `BoardsService.DeleteAsync` sonrası `BroadcastTaskDeletedAsync(boardId, taskId)` çağrılır. SignalR hub, board room'undaki tüm client'lara `TaskDeleted` event'i gönderir. Frontend `applyTaskDeleted(taskId)` ile local state'i günceller.

---

## 5. Last Owner/Admin Protection

### 🎯 Ne yaptık?

Bir workspace veya tenant'ın son admin'i kaldırılamaz veya düşürülemez. Bu, "orphan resource" problemini önler — kimse erişemez hale gelen bir workspace.

```csharp
// WorkspaceService.RemoveMemberAsync içinde:
var adminCount = await _uow.WorkspaceMembers
    .CountAsync(m => m.WorkspaceId == workspaceId
                  && m.Role == MembershipRoles.Admin
                  && !m.IsDeleted, ct);

if (adminCount <= 1 && member.Role == MembershipRoles.Admin)
    throw new BusinessRuleException("LAST_ADMIN",
        "Workspace'in son admini kaldırılamaz.");
```

### 🤔 Neden böyle yaptık?

**Race condition riski:**
İki admin aynı anda birbirini demote etmeye çalışırsa: her ikisi de "adminCount = 2" görür ve her ikisinin de işlemi geçebilir → son durum: 0 admin. Çözüm: veritabanı serializable transaction veya optimistic locking.

TaskNest MVP'sinde basit `CountAsync` check kullanıldı. Production için: `BEGIN TRAN + SELECT COUNT(...) WITH UPDLOCK + işlem + COMMIT` sequence'ı veya EF Core `RowVersion` concurrent token ile optimistic locking.

**Tenant level için de aynı rule:**
`UserService.DeleteAsync` → son Owner silinemez. `UserService.UpdateRoleAsync` → son Owner demote edilemez.

### 💡 Mülakat Soruları

**S: "Race condition'ı önlemek için ne yaparsın?"**

C: İki yaklaşım: (1) Pessimistic locking — işlem başında `SELECT ... FOR UPDATE` / `WITH UPDLOCK` ile satırı kilitle, başka işlem beklesin. (2) Optimistic locking — `RowVersion/timestamp` ile "ben okuduğumdan beri değişmiş mi?" kontrolü; değiştiyse retry veya conflict response. TaskNest'te MVP için pessimistic locking veya serializable transaction önerildi, tam implementasyon Phase 6'ya bırakıldı.

**S: "BusinessRuleException 422 neden 400 değil?"**

C: 400 Bad Request → request formatı veya validation hatası. 422 Unprocessable Entity → format doğru ama iş kuralı ihlali. "Son admin kaldırılamaz" iş kuralı; format hatası değil. RFC 9110'a göre 422 bu durum için semantik olarak daha doğru.

---

## 6. Invitation Flow — Token-Based Davet Sistemi

### 🎯 Ne yaptık?

Email entegrasyonu olmadan çalışan bir davet sistemi: `POST /api/users/invite` → `rawToken` döner → kullanıcı bu token'ı paylaşır → `POST /api/auth/accept-invitation/{token}` ile hesap aktifleşir.

```
1. Invite:
   rawToken = Base64Url(32 random bytes)  ← client'a döner
   tokenHash = SHA256(rawToken)           ← DB'ye yazılır
   Invitation: email, tokenHash, role, expiresAt (7 gün)

2. Validate (accept anında):
   incoming rawToken → SHA256 hash
   DB'de eşleşen hash'i bul
   Süresi dolmamış mı? Kullanılmamış mı?
   → User oluştur → Login yap
```

### 🤔 Neden böyle yaptık?

**Neden token hash'i DB'de, ham değil?**
Eğer DB sızıntısı olursa: hash'i ele geçiren saldırgan davet URL'ini üretemez — SHA256 tek yönlü. Ham token'ın DB'de saklanması = URL'nin DB'de saklanması demektir.

**Neden 7 gün expiry?**
Uzun süre bekleme window'u. Güvenlik açısından kısa tutulabilirdi ama MVP'de kullanıcı deneyimi önceliklendirildi.

**Aynı email'e ikinci davet engeli:**
```csharp
var existing = await _uow.Invitations
    .FirstOrDefaultAsync(i => i.Email == dto.Email
                            && !i.IsUsed && i.ExpiresAt > DateTime.UtcNow, ct);
if (existing != null)
    throw new BusinessRuleException("INVITATION_ALREADY_EXISTS", "...");
```

**rawToken response'da neden?**
Phase 2 MVP'sinde email SMTP entegrasyonu yoktu. rawToken dönerek geliştiricinin/kullanıcının linki manuel paylaşabilmesi sağlandı. Phase 6'da email gönderilince rawToken response'dan kaldırılacak.

### 💡 Mülakat Soruları

**S: "Davet token'ını neden JWT yapmadın?"**

C: JWT self-contained olduğundan iptal etmek zordur (blacklist gerekir). Database token'ı kolayca `IsUsed = true` yapılarak veya expire edilerek geçersiz kılınır. Ayrıca JWT payload'ı client tarafından okunabilir; davet bilgilerinin (email, role) şeffaf olması istenmedi.

**S: "Davet kabul edildiğinde ne olur?"**

C: Token hash DB'de aranır, süresi kontrol edilir, User kaydı oluşturulur, WorkspaceMember/tenant bağlantısı kurulur, Invitation `IsUsed = true` yapılır, access + refresh token döner — tek transaction.

---

## 7. Workspace → Project → Board → List Hiyerarşisi

### 🎯 Ne yaptık?

7 seviyeli bir nesne modeli: `Tenant → Workspace → Project → Board → List → Task → Subtask`. Her seviyede bağımsız lifecycle ve authorization var.

### 🤔 Neden böyle yaptık?

**Neden bu kadar derin?**

| Araç | Hiyerarşi |
|------|-----------|
| **Jira** | Organization → Project → Board → Sprint/Backlog → Issue |
| **Trello** | Workspace → Board → List → Card |
| **Linear** | Workspace → Team → Project → Cycle → Issue |
| **TaskNest** | Tenant → Workspace → Project → Board → List → Task |

Gerçek dünya ihtiyacı: "Şirket (Tenant) → Departman (Workspace) → Ürün (Project) → Geliştirme süreçleri (Board) → Aşamalar (List) → İş birimleri (Task)". Her seviye kendi admin/member yönetimi, soft delete, audit trail ile ayrı yaşam döngüsüne sahip.

**Performance: Get /boards/{id}/full endpoint'i:**
```csharp
return await _context.Boards
    .Include(b => b.Lists.Where(l => !l.IsDeleted).OrderBy(l => l.Position))
        .ThenInclude(l => l.Tasks.Where(t => !t.IsDeleted).OrderBy(t => t.Position))
            .ThenInclude(t => t.AssigneeUser)
    .Include(b => b.Lists...).ThenInclude(l => l.Tasks...).ThenInclude(t => t.TaskLabels)
        .ThenInclude(tl => tl.Label)
    .AsSplitQuery()  // Cartesian Product'ı önle
    .FirstOrDefaultAsync(b => b.Id == id, ct);
```
`AsSplitQuery()` kritik: nested Include zinciri olmadan tek SQL query CartesianProduct yaratır — 10 liste × 50 kart = 500 satır fazladan JOIN. Split query: her Include için ayrı query, sonra memory'de join.

### 💡 Mülakat Soruları

**S: "AsSplitQuery ne zaman kullanılır?"**

C: İç içe geçmiş collection Include'ları olduğunda. Tek query (default) → CartesianProduct → fazla veri çekilir. Split query → her koleksiyon için ayrı SELECT → network'te az veri ama round-trip sayısı artar. Genel kural: 2+ iç içe `ThenInclude(collection)` varsa `AsSplitQuery()` ekle.

**S: "Hiyerarşide bir eleman silinince üstteki etkilenir mi?"**

C: Hayır — yalnızca alt hierarchy etkilenir. Bir List silinirse içindeki Task'lar soft-deleted olur. Ama Board etkilenmez; sadece o List'in task count'u azalır.

---

## 8. Pagination + Filtering Pattern

### 🎯 Ne yaptık?

Uzun listeler için sayfalama: `PagedResultDto<T>(Items, TotalCount, Page, PageSize, TotalPages)`. Her liste endpoint'i `page` ve `pageSize` parametresi alır; default `page=1, pageSize=20`.

```csharp
public async Task<PagedResultDto<TaskDto>> GetMyTasksAsync(
    Guid userId, string status, int page, int pageSize, ...)
{
    var (tasks, total) = await _uow.Tasks.GetMyTasksPagedAsync(userId, status, page, pageSize, ct);
    var items = _mapper.Map<IReadOnlyList<TaskDto>>(tasks);
    var totalPages = (int)Math.Ceiling(total / (double)pageSize);
    return new PagedResultDto<TaskDto>(items, total, page, pageSize, totalPages);
}
```

### 🤔 Neden böyle yaptık?

**Skip/Take (Offset) vs Cursor-Based Pagination:**

| | Offset | Cursor |
|---|--------|--------|
| **Implementation** | Basit — `SKIP x TAKE y` | Kompleks — son item ID/timestamp |
| **Performance** | Büyük offset'lerde yavaş | Her sayfada O(log n) |
| **Page stability** | Yeni ekleme sayfayı kayarır | Stabil |
| **Use case** | Admin table, küçük-orta dataset | Infinite scroll, gerçek zamanlı feed |

TaskNest'te offset-based pagination seçildi. Gerekçe: task sayısı (makul bir tenant için binler mertebesinde) ve sayfa bazlı UI offset yaklaşımına yeterince uygundur. Infinite scroll gelmesi durumunda cursor-based migrate edilebilir.

**Nullable filter handling:**
```csharp
// Filter parametreleri nullable; null ise bu filtre uygulanmaz
.Where(t => status == null || t.Status == status)
.Where(t => projectId == null || t.ProjectId == projectId)
.Where(t => priority == null || t.Priority.ToString() == priority)
```

### 💡 Mülakat Soruları

**S: "Offset pagination'ın dezavantajı nedir?"**

C: İki sorun: (1) Page stability — sayfa 2 gösterilirken yeni item eklensе sayfa kayar, duplicate/missing içerik olabilir. (2) Performance — `SKIP 10000 TAKE 20` → DB 10020 satır okur, ilk 10000'i atar. Büyük offset'lerde N arttıkça yavaşlar. Cursor-based: "son gördüğüm ID'den sonrasını getir" → her zaman O(log N).

---

## 9. Audit Trail Hazırlık — TODO Disiplini

### 🎯 Ne yaptık?

Phase 2'de activity log *yazılmadı* ama yerler hazırlandı. Her mutasyon metodunun sonuna `// TODO Phase 3.11 (DUR 11): log activity` yorumu eklendi.

```csharp
public async Task<TaskDto> CreateAsync(Guid userId, CreateTaskDto dto, ...) {
    // ... task oluşturma işlemi ...
    await _uow.SaveChangesAsync(ct);
    // TODO Phase 3.11 (DUR 11): log activity (Action.Created)
    return taskDto;
}
```

### 🤔 Neden böyle yaptık?

**Neden şimdi değil?**
Activity log, Phase 2'nin kapsamı dışında. Erken eklenmesi: (1) TaskService, WorkspaceService vb. her servis `IActivityLogger`'a bağımlı hale gelir → test mock'ları karmaşıklaşır. (2) Phase 3'te tasarım kararları (transactional log vs best-effort) netleştirilmeden yazılırsa yeniden yazılmak zorunda kalınır.

**TODO disiplini:**
Yapılmayacak değil, ileride yapılacak. `// TODO Phase X (DUR Y): açıklama` formatı ile: ne yapılacak, neden bekliyor, hangi DUR'da ele alınacak — hepsi tek satırda. Yorumsuz boş bırakmak teknik borç biriktirir; aşırı yorum ise gürültü yaratır.

### 💡 Mülakat Soruları

**S: "Activity log neden Phase 3'e bırakıldı?"**

C: Tasarım kararı netleştirilmeli: transactional (aynı SaveChanges'ta) mı, best-effort (fire-and-forget) mı? Transactional seçilirse `IActivityLogger.LogAsync()` `SaveChangesAsync`'den önce çağrılmalı; best-effort seçilirse exception durumunda log yazılmayabilir. Bu karar `IActivityLogger` interface'inin imzasını etkiler. Phase 3'te Hangfire ve SignalR bağlamıyla birlikte tasarlandı.

---

## 10. Phase 2'de Yakalanan Sistematik Bug: Eksik Authorize Attribute

### 🎯 Ne yaptık?

Tüm controller action'larına `[Authorize]` eklenmişti — kimlik doğrulaması zorunlu. Ama **role kontrolü eksikti**: `[Authorize(Roles = "Owner,Admin")]` olmayan endpoint'ler, `Member` rolündeki kullanıcı tarafından çağrılabiliyordu.

**Örnek:**
```csharp
// Yanlış — Member rolü bu endpoint'i çağırabilir:
[HttpPost("invite")]
[Authorize]
public async Task<IActionResult> InviteUser(...) { ... }

// Doğru:
[HttpPost("invite")]
[Authorize(Roles = "Owner,Admin")]
public async Task<IActionResult> InviteUser(...) { ... }
```

### 🤔 Nasıl yakalandı?

**Manuel test** sırasında fark edildi: Member JWT ile `POST /api/users/invite` çağrısı → 201 döndü. Olması gereken: 403.

Audit başlatıldı: tüm controller'lar tarandı, role kontrolü eksik olan endpoint'ler listelendi. Düzeltme sonrası:
- **Negative test eklendi:** `[Fact] InviteUser_AsMember_Returns403()` — Member JWT ile invite endpoint'i → 403 assert.
- **Pattern belirlendi:** İnvite, resend, cancel → `Owner,Admin`. Update/delete user → `Owner`. Read-only → authenticate olmuş herkes.

Bu bug neden sistematik?
Yeni endpoint eklenirken "role ne olmalı?" sorusu sorulmaz, `[Authorize]` yazılır, geçilir. Çözüm: code review checklist'e "authorization attribute role check" maddesini eklemek.

### 💡 Mülakat Soruları

**S: "Authorization attribute test edilebilir mi?"**

C: Integration test ile evet. Unit test ile hayır (controller'ı doğrudan invoke ederken middleware çalışmaz). `WebApplicationFactory` + gerçek JWT token ile `[Authorize(Roles = "Member")]` → `403` assert yapılabilir. TaskNest'teki pattern: `SetupWithTaskAsync()` → Member JWT alır → restrict endpoint'i çağırır → 403 assert.

**S: "Defense in depth ile authorization attribute çakışır mı?"**

C: Hayır, tamamlar. Attribute HTTP katmanında JWT role'ü kontrol eder — hızlı, DB sorgusu yok. Servis katmanındaki `EnsureCanManageProjectAsync` resource-level kontrol yapar — DB sorgusu var. İkisi birden: ilk gelen JWT role'ü hızlıca reddeder; geçen request için resource-level kontrol yapılır.

### ⚠️ Sık Yapılan Hatalar

Bu bug'ın tekrarını önlemek için: Yeni controller action yazarken önce role'ü belirle, sonra kodu yaz. "Authorization-first" development pratiği.

---

## 11. Controller → Service → Repository: Sorumluluk Sınırları

### 🎯 Ne yaptık?

Her katmanın sorumluluğu net çizildi:

```
Controller: HTTP → Dto dönüşümü, HTTP response üretme, route parametresi alma
Service:    İş mantığı, authorization check, entity manipulation, event broadcast
Repository: Veritabanı sorgusu, filtreleme, Include zinciri
```

### 🤔 Neden böyle yaptık?

**Service katmanı sorumluluğu — tam liste:**
1. Entity var mı? (EntityNotFoundException)
2. Yetki var mı? (EnsureCanAccess)
3. İş kuralı geçiyor mu? (BusinessRuleException)
4. Entity mutasyonu
5. SaveChangesAsync
6. DTO'ya map + return
7. SignalR broadcast (best-effort)
8. Activity log (Phase 3+)

**Repository içinde Include() ne zaman?**
Kanban full board için `GetByIdWithDetailsAsync` → zengin Include zinciri. Basit entity okumalar için `GetByIdAsync` → Include yok, sadece ana entity. Kural: ne kadar fazla Join varsa o kadar az yerde kullanılmalı.

**IQueryable döndürmemenin gerekçesi (Phase 1'den hatırlatma):**
Repository'den `IQueryable<T>` dönmek → servis katmanında `Where`, `OrderBy`, `Include` zincirleri → EF Core Application'a sızar. `IReadOnlyList<T>` döndürmek → servis bilmez, bilmemeli; sorgu Infrastructure'da kapsüllenmiş.

### 💡 Mülakat Soruları

**S: "Servis katmanı neden DTO döndürür, entity değil?"**

C: Katman sızıntısını önlemek için. Controller, entity'yi alırsa doğrudan property'lere erişebilir ve navigation property lazy loading trigger edebilir (N+1 problemi). DTO — sadece ihtiyaç duyulan alanlar; serializasyon kontrolü; entity'nin iç state'i gizli kalır.

---

## 12. Entity Framework Core Nüansları

### 🎯 Ne yaptık?

Phase 2'de EF Core'un bazı nüanslarını pratikte deneyimledik. Include sonrası navigation property'nin boş gelmesi, ChangeTracker davranışı, DbContext scoped lifetime ile ilgili edge case'ler.

### 🤔 Detaylar

**Navigation property hydration sorunu:**
```csharp
// Task oluşturduktan sonra mapper çağrısı:
await _uow.Repository<TaskItem>().AddAsync(task, ct);
await _uow.SaveChangesAsync(ct);

// task.AssigneeUser burada null — EF Core navigation'ı henüz yüklemedi
var saved = await _uow.Tasks.GetByIdWithDetailsAsync(task.Id, ct) ?? task;
var taskDto = _mapper.Map<TaskDto>(saved); // saved üzerinden map et
```

Yeni eklenen entity, `GetByIdWithDetailsAsync` ile yeniden yüklenmeden map edilirse navigation property'ler null gelir. Pattern: `Add → SaveChanges → GetById (with details) → Map`.

**ChangeTracker ve tracking:**
```csharp
// SORUN: Aynı entity iki kez eklendi mi?
await _uow.Repository<WorkspaceMember>().AddAsync(member1, ct);
await _uow.Repository<WorkspaceMember>().AddAsync(member2, ct);
// member1 ve member2 aynı Id'ye sahipse: ChangeTracker hata verir
```

ChangeTracker, aynı primary key'e sahip iki entity'yi aynı anda track edemez. `AsNoTracking()` ile read-only sorgularda tracking devre dışı bırakılır — performans iyileşir.

**DbContext lifetime ve thread safety:**
DbContext Scoped'tur. Bir request içinde paralel async operasyonlarda `await Task.WhenAll(query1, query2)` → DbContext'e aynı anda iki erişim → hata. Çözüm: sequential await veya farklı DbContext instance'ları.

### 💡 Mülakat Soruları

**S: "AsNoTracking() ne zaman kullanılır?"**

C: Read-only sorgularda — entity'yi değiştirmeyeceğini biliyorsan. `AsNoTracking()` ile ChangeTracker'a entity eklenmez: ~30% memory azalması, ~20% query hızlanması. Sadece okuma yapan GET endpoint'lerinde tercih edilmeli. Mutasyon yapılacak entity'lerde kullanılmamalı — `Update()` tracked entity bekler.

**S: "N+1 problemi nedir?"**

C: Her entity için ayrı bir sorgu atılması. Örnek: 10 Board getiriyorsan ve her board için ayrıca `Board.Lists` yüklüyorsan: 1 (boards) + 10 (lists) = 11 sorgu. Çözüm: `Include(b => b.Lists)` ile tek sorguda join. EF Core'da `LazyLoading` açık olduğunda N+1 riski artar; TaskNest'te lazy loading kapalı tutuldu.

### ⚠️ Sık Yapılan Hatalar

- SaveChanges sonrası entity'yi map etmek: navigation property'ler null, map yanlış sonuç üretir. Her zaman `GetByIdWithDetailsAsync` ile yeniden yükle.
- `Task.WhenAll` ile DbContext paralel kullanımı: `InvalidOperationException: A second operation was started on this context while a previous operation was still pending` hatası. Async operasyonları sequential `await` ile yürüt.

---

## Mülakat Cheat Sheet

| Konu | 1 Cümle Tanım | Mülakat Sorusu | Cevap Anahtarı |
|------|--------------|----------------|----------------|
| **Orta Katman Authorization** | Service başında EnsureCanAccess/Manage çağrısı; defense in depth 3 katman | "Role attribute neden yetmez?" | JWT role tenant-level; resource-level (workspace üyelik) ayrıca kontrol edilmeli |
| **RBAC Katmanları** | Tenant(JWT) + Workspace + Project üç ayrı tablo | "Aynı kullanıcı iki projede farklı role nasıl sahip?" | ProjectMember tablosunda (userId, projectId, role) kombinasyonu |
| **Position Algoritması** | avg(before, after) ile O(1) insert; gap < 0.001 rebalance tetikler | "Neden integer position değil?" | Insert'te diğer elemanları güncellemek gerekir; decimal/float ile sadece yeni eleman insert |
| **Cascade Soft Delete** | Workspace sil → tüm alt hiyerarşi IsDeleted=true; force=true ile cascade | "DB cascade delete neden tercih edilmedi?" | Soft delete ile uyumsuz; audit trail bozulur; geri alınamaz |
| **Last Owner Protection** | Son admin kaldırılamaz/demote edilemez — orphan resource önlenir | "Race condition nasıl önlenir?" | Serializable transaction veya pessimistic locking ile; MVP'de count check yeterli |
| **Invitation Flow** | rawToken client'a döner; SHA256 hash DB'de saklanır | "Token neden hash'lendi?" | DB sızıntısında hash'ten URL üretilemez; ham token = URL = güvenlik açığı |
| **Hiyerarşi Modeli** | 7 seviye: Tenant→Workspace→Project→Board→List→Task→Subtask | "AsSplitQuery ne zaman?" | Nested collection Include'larda CartesianProduct önlemek için; 2+ ThenInclude(collection) |
| **Pagination** | Offset-based Skip/Take; nullable filter parametreleri | "Cursor vs offset farkı?" | Offset: büyük sayfalarda yavaş, kayma var; cursor: stabil, her zaman O(log N) |
| **TODO Disiplini** | `// TODO Phase X (DUR Y): açıklama` — yapılacak, zamanı belirsiz değil | "Activity log neden Phase 2'de yazılmadı?" | Tasarım kararı (transactional vs best-effort) Phase 3'te netleşti |
| **Authorize Bug** | `[Authorize]` vardı, `[Roles]` eksikti; Member admin endpoint'i çağırıyordu | "Authorization bug nasıl bulunur?" | Integration test: Member JWT → restrict endpoint → 403 assert |
| **Katman Sorumlulukları** | Controller: HTTP; Service: iş mantığı; Repository: sorgu | "Servis neden entity değil DTO döndürür?" | Navigation property N+1, internal state gizliliği, serializasyon kontrolü |
| **EF Core Nüansları** | Tracking, navigation hydration, thread safety | "N+1 problemi nedir?" | Her entity için ayrı sorgu; Include ile tek sorguda çözülür |

---

> **Sonraki Rehber:** `PHASE_3_LEARNING.md` — Tasks full lifecycle, SignalR real-time, Kanban position algorithm, CDK drag-drop optimistic updates, @mention parsing, Azure Blob Storage, Time tracking, Activity log transactional pattern.
</content>
</invoke>