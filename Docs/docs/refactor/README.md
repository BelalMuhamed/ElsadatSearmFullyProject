# متابعة الـ Refactor — اقرا ده الأول

الفولدر ده فيه الخطة وطريقة متابعتها:

| الملف | فيه إيه |
|---|---|
| `PLAN.md` | الخطة كاملة: المشاكل الحرجة C1–C16، الأساس F0–F16، الموديولات M1–M14، القرارات D0–D15 |
| `TRACKER.xlsx` | المتابعة: شيت لكل جزء من الخطة، وكل سطر = session بهدفها وحالتها |
| `F0.md` (وبعدين `F1.md`، `M1.md`…) | تفاصيل الخطوة الحالية بالملفات والسطور |
| `README.md` (الملف ده) | شرح كل تعديل: اتعمل ليه، اتغير فيه إيه، وإزاي تتأكد منه |

حالة المشروع لحظة بلحظة (الـ Checkpoint) في `PROJECT_CONTEXT.md` في أول الريبو.

---

## طريقة الشغل

> **من 2026-11-25 الشغل الأساسي بقى على Claude Code على جهازك.** Claude بيشتغل جوه `C:\Users\b.zakaria\Desktop\SR` مباشرة، وبيعمل build وtest بنفسه ويقرا النتيجة، فمش محتاج `sync-and-build.ps1` ولا ملفات الـ log. ابدأ أي session بـ `/start` واقفلها بـ `/handoff`. الخطوات اللي تحت دي لسه شغالة لو اشتغلت من claude.ai.

1. **قبل أي session:** Claude بيشرحلك الـ business والوضع الحالي والتعديلات والقرارات المطلوبة (بتأثير كل قرار)، ويستنى موافقتك.
2. **التنفيذ:** Claude بيكتب الكود على نسخة الريبو اللي عنده، ويعمل commit و push على `fix/backend` بعد كل جزء صغير.
3. **البيلد والتجربة عندك:** بيئة Claude مقفول عليها `api.nuget.org`، فمش بتقدر تعمل restore للـ packages ولا build. فإنت بتعمل `git pull` وتبني وتشغّل التستات في Visual Studio أو بالأوامر دي:
   ```powershell
   cd "C:\Users\b.zakaria\Desktop\SR\New folder (5)\AlSadat-Seram\AlSadat-Seram-Project\AlSadat-Seram"
   dotnet build AlSadat-Seram.slnx > "C:\Users\b.zakaria\Desktop\SR\build.log" 2>&1
   dotnet test AlSadat-Seram.slnx > "C:\Users\b.zakaria\Desktop\SR\test.log" 2>&1
   ```
   أو أسهل: شغّل `sync-and-build.ps1` اللي في أول الريبو (كليك يمين › Run with PowerShell) — بيعمل pull وbuild وtest ويكتب `pull.log` و`build.log` و`test.log`.
   لو فيه أخطاء، Claude بيقرا الملفات دي من فولدر `SR` على جهازك ويصلّح. (الملفات دي في `.gitignore` مش هتترفع.)
4. **بعد كل جزء:** Claude بيحدّث 3 حاجات: الـ Checkpoint في `PROJECT_CONTEXT.md`، وحالة الـ session في `TRACKER.xlsx` (دايمًا بـ `tools/tracker.py`، علشان الـ formulas والتنسيق ما يبوظوش)، وشرح التعديل هنا تحت كود الـ session.

### حالات الـ session في الـ tracker
| الحالة | معناها |
|---|---|
| لم يبدأ | لسه |
| جاري | شغالين فيها دلوقتي (أو اتقطعت في النص — شوف الـ Checkpoint) |
| متوقف | مستنية قرار أو حاجة من برا |
| خلص | الهدف اتحقق، البيلد والتستات خضرا عندك، واتعمل push |

---

## سجل التعديلات

كل session ليها قسم بكودها (نفس الكود اللي في الـ tracker). القسم بيتكتب **قبل** التنفيذ كـ «مخطط»، وبيتحدّث **بعده** باللي اتعمل فعلاً والـ commits.

### SETUP — تجهيز طريقة الشغل · خلص · 2026-11-16 · commit `87d7ef0`

**اتعمل ليه:** علشان الخطة والتصميم والمتابعة يبقوا في الريبو نفسه، وأي session (من أي جهاز أو أكونت) تكمّل من نفس النقطة.

**اللي اتضاف** (مفيش سطر كود اتغير):
- `CLAUDE.md` — التعليمات اللي Claude Code بيقراها لوحده: المسارات، القرارات، قواعد الكود، الشرح قبل أي جزء، تأثير كل قرار، والـ checkpoints.
- `PROJECT_CONTEXT.md` — الحالة والـ Checkpoint وسجل الـ sessions.
- `.claude/commands/start.md` و`handoff.md` — أوامر `/start` و`/handoff`.
- `Docs/` — التصميم الجديد (الشاشات، الصور، الـ preview، الـ tokens)، الحكايات، الخطة، `TRACKER.xlsx`، والملف ده.

**إزاي تتأكد:** بعد الـ pull، افتح `Docs/docs/refactor/TRACKER.xlsx` وشوف شيت «الملخص» (١١١ session، كلها «لم يبدأ»)، وافتح Claude Code من فولدر `SR` واكتب `/start`.

---

### F0-S1 — الشغل المعلّق + C1 + C2 · خلص · 2026-11-17

**الـ business:**
- **C1:** موظف الـ HR اللي عنده صلاحية «إضافة موظف» كان يقدر يبعت `RolesName = ["Admin"]` ويعمل حساب أدمن بكل الصلاحيات.
- **C2:** كل عميل جديد كان بيتعمل بكلمة سر واحدة مكتوبة في الكود (`12345678Ss+`)، فأي حد يعرف رقم عميل يدخل بحسابه.
- **إلغاء كل الجلسات:** الأدمن (أو صاحب الصلاحية) يقدر يطلّع مستخدم من كل الأجهزة في لحظة — مثلًا لو موبايل موظف اتسرق.

**القرارات (2026-11-17):** الشغل المعلّق يكمل · C1: الأدمن بس هو اللي يعمل أدمن · C2: كلمة السر = رقم التليفون + أول حرف من الاسم، وتغيير إجباري أول دخول · الـ roles هتتلغي خالص في M1 (D16).

**اللي اتعمل:**

1. **إلغاء كل الجلسات · commit `2e6a489`** — الشغل اللي كان على جهازك، بعد تصليح ملاحظات الـ review:
   - `Domain/Common/EmployeePermissions.cs`: صلاحية جديدة `HR.Employees.RevokeSessions` (بتتضاف للداتابيز لوحدها وقت التشغيل). الـ namespace والـ XML doc رجعوا.
   - `Infrastructure/Services/AuthServices/UserSessionService.cs`: بيلغي كل الـ refresh tokens ويغيّر الـ security stamp في transaction واحدة، ولو تغيير الـ stamp فشل بيرجّع كل حاجة زي ما كانت (`Auth.RevokeSessionsFailed`)، وبيسجّل في `AuthAuditLogs` مين عمل كده ومن أنهي IP.
   - `AlSadat-Seram.Api/Controllers/AuthController.cs`: `POST api/auth/revoke-sessions/{targetUserId}` بالـ `CancellationToken`، والـ controller مبقاش بيعتمد على Infrastructure.
   - `ServiceManager.cs` **ماتغيرش** — فضل بياخد الـ service من الـ DI (التعديل المحلي اللي كان بيعمل نسخة تانية اتلغى).
2. **C1 · commit `9f08ad2`** — `Domain/Common/RoleAssignmentPolicy.cs` (جديد) و`ICurrentUserService.IsSuperAdmin` (جديد):
   - إضافة أو تعديل موظف/مندوب بـ role الـ `Admin` محتاج إن اللي بيعمل الطلب يكون مدير نظام (`super_admin`).
   - تعديل بيانات مستخدم هو أصلًا أدمن محتاج مدير نظام برضه.
   - غير كده: `403` برسالة `Role.AdminAssignmentForbidden`.
   - الملفات: `EmployeeService.cs` (Add + Update)، `RepresentativeService.cs` (Add + Update).
3. **C2 · commit `fce72a0`:**
   - `Domain/Common/InitialPasswordPolicy.cs` (جديد): كلمة السر الأولى = التليفون + أول حرف من الاسم زي ما هو مكتوب. مثال: `01012345678` و«محمود علي» ← `01012345678م`.
   - `DistributorsAndMerchantsService.AddNewDistributorOrMerchant`: بيستخدمها بدل الـ `12345678Ss+`، وبيحط على الحساب علامة «لازم يغيّر كلمة السر» (user claim `must_change_password` — مؤقتًا لحد ما M1 يضيف عمود، علشان مانحتاجش migration دلوقتي).
   - الدخول والـ refresh: الـ token فيه العلامة، والرد فيه `mustChangePassword: true`.
   - `AlSadat-Seram.Api/Filters/PasswordChangeRequiredFilter.cs` (جديد): طول ما العلامة موجودة، أي طلب بيرجع `403` برسالة `Auth.PasswordChangeRequired`، ماعدا تغيير كلمة السر والخروج.
   - `ProfileService.ChangePasswordAsync`: بعد التغيير العلامة بتتشال والـ security stamp بيتغير، فالعميل بيدخل تاني بكلمة سره الجديدة.
   - التليفون كان أصلًا إجباري وعليه unique index على `AspNetUsers`، والدخول بيدوّر بالتليفون الأول.

**ماتغيرش عمدًا:** الـ methods القديمة دي لسه رسايلها نص مش localization keys (الجزء الجديد بس اللي بالـ keys)، لأنها هتتبني من جديد في M5 وM9 وM11.

**تنبيه أمني على C2:** كلمة السر الأولى ممكن تتخمّن لو حد يعرف تليفون العميل واسمه، لحد ما العميل يدخل أول مرة ويغيّرها. اللي بيقلل الخطر: قفل الحساب بعد ٥ محاولات غلط، وإن الحساب مايقدرش يعمل أي حاجة غير تغيير كلمة السر.

**إزاي تتأكد:**
1. `sync-and-build.ps1` ← `build.log` من غير errors و`test.log` كله ناجح.
2. **إلغاء الجلسات:** ادخل بأدمن، و`POST /api/auth/revoke-sessions/{id}` لمستخدم داخل من جهاز تاني ← رد نجاح، و`refresh` من الجهاز التاني يرجّع 401.
3. **C1:** ادخل بمستخدم HR مش أدمن، وابعت إضافة موظف بـ `"RolesName": ["Admin"]` ← `403`. نفس الطلب بأدمن ← نجاح.
4. **C2:** اعمل عميل جديد بتليفون `01000000001` واسم «تجربة» ← ادخل بـ `01000000001` وكلمة سر `01000000001ت` ← الرد فيه `mustChangePassword: true` ← أي endpoint تاني (مثلًا `GET /api/Profile`) يرجّع `403` ← `PUT /api/Profile/change-password` ينجح ← ادخل بكلمة السر الجديدة ← `mustChangePassword: false` وكل حاجة شغالة.

### F0-S2 — C3 + C15 + C16 + Google · خلص · 2026-11-17

**الـ business:**
- **C3:** رصيد العميل (نقاط، فلوس، مديونية) المفروض يتغير من الفواتير والسندات بس. النهارده شاشة تعديل بيانات العميل تقدر تكتب الرصيد بإيدها.
- **C15:** فولدر `publish/` القديم مرفوع على الريبو وفيه مفتاح توقيع الـ JWT.
- **C16:** الـ access token عمره ١٠ ساعات، فالحساب اللي يتوقف يفضل شغال لحد ١٠ ساعات.

**اللي اتعمل (2026-11-17):**

1. **C3 · commit `71cf2bc`** — `Infrastructure/Services/DistributorsAndMerchantsService.cs` › `EditDistributorOrMerchant`: اتشالت السطور اللي كانت بتكتب `CashBalance` و`Balance` (النقاط) و`Indebtedness` من الطلب. لو الفرونت بعت أرصدة، بتتجاهل. الأرصدة بتتغير من المستندات بس.
   - **ماتغيرش عمدًا:** الـ method لسه رسايلها مكتوبة نص (مش localization keys) والـ controller لسه `[Authorize(Roles=...)]`، لأن الموديول ده كله هيتبني من جديد في M5 (جدول `Customers` جديد)، وكود صلاحيات العملاء لسه ماتحددش. ده استثناء متعمد من قواعد `CLAUDE.md` ومتسجل هنا.
2. **شيل Google · commit `70b1f24`** — اتمسحوا `GoogleAuthService.cs` و`IGoogleAuthService.cs` و`GoogleSignInVM.cs` (مكانوش متسجلين ولا حد بيناديهم)، والـ package `Google.Apis.Auth` من `Infrastructure.csproj`، و`using Google;` من `UnitOfWork.cs`، وسطر «Google token» من `ExceptionHandlingMiddleware.cs`.
   - **فاضل:** مفتاح الترجمة `Auth.InvalidGoogleToken` في `LocalizationResources.cs` — مسبتوش علشان الملف ده متعدّل عندك ومش متعمله commit؛ هيتشال مع قرار الشغل المعلّق.

3. **C15 · commit `3867582`** — فولدر `publish/` اتشال من الريبو واتضاف لـ `.gitignore` الباك إند (إنت أكدت إن مفيش سيرفر شغال منه). الـ API بيقرا المفتاح من الـ user secrets. لما نرفع على Azure هنستخدم مفتاح جديد خالص.
4. **C16** — إنت غيّرت `JwtSettings:DurationInMinutes` لـ ١٥ في الـ user secrets (2026-11-17). مفيش تغيير كود.
5. مفتاح `Auth.InvalidGoogleToken` اتشال مع commit `2e6a489`.
6. **أول build عندك (2026-11-17)** طلّع error واحد: `Newtonsoft` في `salesInvoiceService.cs` — كان جاي من package جوجل اللي اتشالت، والـ `using` أصلًا مش مستخدم. اتشال في commit `809b555`.

**النتيجة عندك (2026-11-17):** build ناجح (0 errors) و١٥ من ١٥ test ناجحين. التجربة اليدوية لسه (محتاجة الـ API يشتغل — أسهل بعد F1).

**إزاي تتأكد:**
1. `dotnet build` يعدّي من غير errors (أهم حاجة: مفيش حاجة كانت معتمدة على Google)، وفولدر `publish/` اختفى بعد الـ pull.
2. C3: سجّل دخول بأدمن أو محاسب، وابعت `PUT /api/DistAndMerch/edit/{userId}` بنفس بيانات العميل ومعاها `"PointsBalance": 999999, "cashBalance": 999999, "indebtedness": 999999`. الرد نجاح، و`GET /api/DistAndMerch/get/{userId}` يرجّع الأرصدة زي ما كانت.

---

### F1-S1 — الترقية لـ .NET 10 · ✔ خلص (2026-11-17)

**الـ business:** مفيش حاجة المستخدم هيشوفها. ده تجديد للأساس: دعم .NET 9 بينتهي في ١٠ نوفمبر ٢٠٢٦ (يعني خلص)، وجهازك أصلًا مفيهوش .NET 9 — عليه 8 و10 بس — فده اللي مخلّي التستات والـ API محتاجين `DOTNET_ROLL_FORWARD`.

**الوضع الحالي:** كل المشاريع `net9.0`، وEF Core و Identity و JwtBearer على 9.0.10، وفيه packages مش مستخدمة أو قديمة، و AutoMapper 12.0.1 عليه ثغرات معروفة (تحذير NU1903 في البيلد).

**التعديلات (المخطط):**
- كل الـ `csproj` ← `net10.0`، وكل packages مايكروسوفت (EF Core، Identity، JwtBearer، OpenApi، Design، Tools) ← آخر 10.0.x، و`dotnet-ef` في `dotnet-tools.json` ← 10.0.x.
- packages التستات (Test SDK، xunit runner، coverlet) ← آخر نسخ ثابتة.
- `Microsoft.AspNetCore.Http.Features` 5.0.17 (قديمة جدًا) ← تتشال، و`Application` ياخد `FrameworkReference` لـ `Microsoft.AspNetCore.App` (علشان `IFormFile`).
- `FluentValidation` (مش مستخدمة) ← تتشال.
- AutoMapper ← **اتشال (D19 = 1)** — ✔ (الجزء الأول، شوف تحت).
- `sync-and-build.ps1` ← يتشال منه `DOTNET_ROLL_FORWARD`.

**القرارات:** D19 اتقرر 2026-11-17 → (1) نشيل AutoMapper ونكتب الـ mapping بإيدينا.

#### الجزء الأول — شيل AutoMapper ✔ (2026-11-17)
- `Application/Mappings/MappingProfile.cs` ← اتمسح. `Application/Mappings/ProfileMappings.cs` ← جديد (`ToProfileDto()`، بيرجّع نفس شكل الـ response بالظبط).
- `ProfileService` و`NotificationService` و`ServiceManager` ← اتشال منهم `IMapper`. map الإشعارات مكانش حد بيستخدمه، لأن الكود اللي كان بيستخدمه متعلّق عليه.
- `Program.cs` ← اتشال `AddAutoMapper`. `Application.csproj` و`AlSadat-Seram.Api.csproj` ← اتشالت packages الـ AutoMapper، وبكده التحذير NU1903 مش هيظهر تاني.
- ملاحظة: رسايل `ProfileService` لسه نص ثابت، لأن `ProfileController` مش بيستخدم `HandleResult`. هتتصلح مع الكنترولر في F2.

**إزاي تتأكد:** `sync-and-build.ps1` ← 0 errors ومن غير NU1903، والتستات ١٥/١٥. و`GET /api/Profile` لازم يرجّع نفس الـ JSON اللي كان بيرجع قبل كده.
✔ اتأكد عند بلال 2026-11-17: 0 errors، من غير NU1903، والتستات ١٥/١٥.

#### الجزء التاني — net10.0 والـ packages ✔ (2026-11-17)
- كل الـ `csproj` الخمسة (Api، Application، Domain، Infrastructure، UnitTests) ← `net10.0`.
- packages مايكروسوفت ← **10.0.15**، ودي آخر نسخة 10.0.x على NuGet يوم 2026-11-17: EF Core، SqlServer، Design، Tools، Identity.EntityFrameworkCore (في Domain وInfrastructure)، JwtBearer، و`System.Drawing.Common`. و`dotnet-ef` في `AlSadat-Seram.Api/dotnet-tools.json` ← 10.0.15.
- `System.IdentityModel.Tokens.Jwt` 8.14.0 ← 8.23.0، علشان نسخ مكتبات `Microsoft.IdentityModel.*` تفضل متطابقة مع JwtBearer 10.
- التستات: `Microsoft.NET.Test.Sdk` 18.12.0، و`xunit` 2.9.3، و`xunit.runner.visualstudio` 4.0.1، و`coverlet.collector` 10.1.1.
- **اتشال:** `Microsoft.AspNetCore.OpenApi` (مكانش مستخدم، الـ Swagger شغال بـ Swashbuckle)، و`FluentValidation` (مكانش مستخدم)، و`Microsoft.AspNetCore.Http.Features` 5.0.17 (اتحط مكانها `FrameworkReference Microsoft.AspNetCore.App` في `Application` علشان `IFormFile`).
- `sync-and-build.ps1` ← اتشال منه `DOTNET_ROLL_FORWARD`، لأن الـ runtime بقى 10 خلاص.
- أول بيلد على net10 طلع NU1903 على `System.Security.Cryptography.Xml` 10.0.0. الـ package دي بتيجي من EPPlus 8.4.1، والإصلاح بتاعها موجود من 10.0.10. علشان كده اتثبتت في `Infrastructure.csproj` على 10.0.15، ومعاها comment إنها تتشال لما EPPlus يطلب نسخة متصلّحة.
- **فضل زي ما هو عن قصد:** `Swashbuckle.AspNetCore` 9.0.6. النسخة 10 بتستخدم `Microsoft.OpenApi` 2، ودي محتاجة تعديل في كود الـ Swagger في `Program.cs`، فهتبقى في جزء لوحدها بعدين.

✔ عند بلال 2026-11-17: 0 errors، والتستات ١٥/١٥ على `net10.0`. وبعد تثبيت `Cryptography.Xml` (`d8bf24f`): 0 errors، من غير أي NU1903، والتستات ١٥/١٥.

**الـ commits:** `0d0ce70`، `feeea02`، `d8bf24f`.
**إزاي تتأكد:** `sync-and-build.ps1` ← لازم البيلد يطلع 0 errors ومن غير أي NU1903، والتستات ١٥/١٥ والسطر يقول `net10.0`. وبعدها شغّل الـ API من Visual Studio وافتح `/swagger` ← لازم يفتح ويعمل login بالتوكن عادي.

---

### F1-S2 — migration نظيفة واحدة (D0) · ✔ خلص (2026-11-25) · commit `8e4bb28`

**الـ business:** مفيش حاجة المستخدم هيشوفها. الفايدة إن أي حد يعمل clone (أو بيئة Azure بعدين) يشغّل الـ API، فالداتابيز تتعمل من الصفر لوحدها والـ seed يملاها: المحافظات والمدن، والأدمنز، والصلاحيات، وشجرة الحسابات، والخصومات، وإعدادات الكوبونات. ومن هنا كل موديول بيضيف migration صغيرة فوق نقطة بداية نضيفة.

**الوضع الحالي:**
- فولدر `Infrastructure/Migrations` كان فيه 4 migrations (`nhbikhb`، `AddPreferredLanguageToApplicationUser`، `AddPermissionSystem`، `auth-refactor`) وملفات الـ Designer بتاعتهم والـ snapshot، يعني 9 ملفات. ده اللي كان مكتوب في الملاحظات القديمة على إنه «9 migrations».
- مفيش أي `Sql` ولا `InsertData` جوه الـ migrations، فمفيش data logic بيضيع. الـ seed كله في `Infrastructure/Data/DbInitializer.cs`.
- الـ API مكانش بيعمل `Migrate` خالص: الداتابيز بتتعمل يدوي بـ `dotnet ef database update`، وبعدين الـ seed بيشتغل مع كل startup.

**القرارات (2026-11-17):**
- التوليد: سكريبت `make-baseline.ps1` يتشغّل على جهاز بلال، وClaude يراجع الـ SQL ويعمل push (1-أ).
- **D20:** الـ migrations بتتطبّق لوحدها مع تشغيل الـ API في كل البيئات (2-ج). EF Core 9 وما بعده بياخد lock على الداتابيز وقت الـ `Migrate`، فلو أكتر من نسخة قامت مع بعض مش هيحصل تضارب. الثمن إن يوزر الداتابيز بتاع الـ API محتاج صلاحية DDL في الإنتاج — هنرجعله وقت الـ pipeline على Azure.
- الـ baseline بتطلع من الـ model زي ما هو، وكل جدول ملوش لازمة بيتشال في الموديول بتاعه (3-أ).
- الداتابيز الجديدة باسم جديد `SadatSearmErp` بدل ما نمسح القديمة، فالقديمة بتفضل زي ما هي.
- السكريبتات القديمة (`apply_phase1.py`، `apply_phase2.py`، `phase1-core.patch`) تتمسح.

#### الجزء الأول — مسح القديم وتجهيز السكريبت ✔ (2026-11-17)
- اتمسحت ملفات `Infrastructure/Migrations` التسعة، والسكريبتات القديمة التلاتة.
- اتضاف `make-baseline.ps1` في أول الريبو (مؤقت، بيتمسح في آخر الـ session)، واتضاف `/_out/` و`/make-baseline.log` لـ `.gitignore`.

#### الجزء التاني — الـ migration والـ auto-migrate ✔ (2026-11-25)

**المشكلة اللي ظهرت:** الـ `InitialCreate` من الـ model زي ما هو ما عدّتش على SQL Server (error 1785): جدول `PointTransactions` ليه FK-ين بـ cascade على `AspNetUsers`. السبب إن الـ migration القديمة `nhbikhb` كان فيها `NoAction` بدل `Cascade` في 37 FK (متعدّلة بالإيد)، فالداتابيز القديمة فيها 3 cascades والـ model بيطلب 40.

**القرار D21 (اختيار b):** كل FK بـ `Cascade` بقى `ClientCascade`: الداتابيز بترفض مسح سجل ليه تابعين، وEF بيمسح التابعين بس لو الكود محمّلهم. المستثنى: `UserPermissions` (2) و`Permissions`→`Modules`. مفيش service اتغيّر.

**اللي اتغيّر:**
- `Infrastructure/Data/AppDbContext.cs`: ميثود `DisableDatabaseCascades`، وآخر سطر في `OnModelCreating` بيناديها.
- `Infrastructure/Migrations/20261125161145_InitialCreate.cs` والـ Designer والـ snapshot: 57 جدول.
- `Infrastructure/Data/ApplicationBuilderExtensions.cs`: `SeedDatabaseAsync` بقت `MigrateAndSeedDatabaseAsync` وبتعمل `MigrateAsync()` قبل الـ seed (D20). `Program.cs` بينادي الاسم الجديد.
- اتمسح `make-baseline.ps1` وسطوره في `.gitignore`.

**اتأكدنا من:** build بـ 0 errors، و15/15 tests. الـ API اشتغل مرتين على `SadatSearmErp`: الأولى عملت الجداول والـ seed (5 يوزرز، 14 حساب، 22 محافظة، 72 مدينة، 15 صلاحية)، والتانية ما غيّرتش حاجة. والأعمدة (585) والـ indexes (151) والـ FKs (78) زي الداتابيز القديمة بالظبط.

**حاجة حصلت:** أول تجربة تشغيل راحت للداتابيز القديمة `AlSadateSeram`، لأن `ConnectionStrings:con` كان اتشال من الـ user secrets. الـ migration وقعت في أول جملة واترجعت (rollback)، واتأكدنا إن مفيش حاجة اتغيّرت فيها.

**إزاي تتأكد:**
1. خلّي `ConnectionStrings:con` يشاور على `SadatSearmErp` (user secrets أو `appsettings.json`).
2. شغّل الـ API، وبعدين في SSMS شغّل ده: `SELECT * FROM SadatSearmErp.dbo.__EFMigrationsHistory` — المفروض يطلع صف واحد `20261125161145_InitialCreate`.
3. لو عايز تجرّب من الصفر، اكتب اسم داتابيز مش موجودة: الـ API هيعملها ويملاها لوحده.

---

### F2-S1 — الـ response الموحد (الهيكل) · ✔ خلص (2026-11-25) · commits `66146b5`، `0725cde`، `2e14728`

**الـ business:** كل الشاشات، وبالذات شاشة «الحالات» (14): الفرونت يلاقي أي خطأ بنفس الشكل، ويعرض للمستخدم كود يبعته لمسؤول النظام (`ERR-503 · الوقت`).

**قبل كده:** 400 و415 كانوا `ProblemDetails`؛ 401 بحروف كبيرة و«Unauthorized»؛ 404 و405 و429 رد فاضي؛ والـ middleware بيكتب PascalCase.

**اللي اتغيّر:**
- **D22:** `Domain/Common/ErrorCodes.cs` (جديد) و`Result<T>`: كل failure فيه `code` و`traceId`. `messageKey` مبقاش يطلع في الـ JSON. الرسالة الحرفية القديمة بتاخد كود عام حسب الـ status.
- `AlSadat-Seram.Api/Responses/ApiErrorWriter.cs` (جديد): مكان واحد بيكتب 400 (model validation) و401 و403 و404 و405 و415 و429 و500 بالعربي والإنجليزي. أسامي الحقول camelCase، ونص الـ JSON parser مبيوصلش للعميل.
- `ExceptionHandlingMiddleware`: الـ 409 للتعارض وتكرار القيم والـ FK بس، والباقي 500. الطلب اللي العميل قفله مبيتسجلش كخطأ.
- `Program.cs`: `UseStatusCodePages`، و`Retry-After` في الـ 429، و`/api/...` الغلط مبيرجعش `index.html`. أحداث الـ JWT اليدوية اتشالت.
- `PasswordChangeRequiredFilter` بيستخدم `ApiErrorWriter`.
- **D23:** `PagedResult<T>` و`PageRequest` (`page`، `pageSize`، أقصى 100) و`ToPagedResultAsync`. لسه محدش بيستخدمهم؛ كل موديول ينقل قوايمه عليهم (D26). `PaginationParams` القديمة أخدت نفس الحدود.
- **D25:** `AppDbContext.OnConfiguring` اتشالت، فنسيان migration بيوقّف التشغيل.
- اتمسح `Domain/Exceptions/CustomExceptions.cs`.
- **D24:** `ex.Message` في الـ services متأجل لكل موديول لما الـ service تتكتب من جديد، فهدف «مفيش ex.Message للعميل» متحقق في الـ framework والـ middleware بس. والـ 26 بتوع الـ controllers كمان مع موديولاتهم (D26).

**اتأكدنا من:** build بـ 0 errors و42/42 test (27 جداد). طلبات حقيقية على الـ API (400، 401، 404، 405، 415، 429)، و403 و409 و500 على host تجريبي بنفس الـ middleware. `ToPagedResultAsync` والـ login الناجح متجربوش.

**إزاي تتأكد:**
1. من Swagger: `POST /api/auth/login` بـ `{}` → 400 بـ `code: Common.ValidationFailed` و`errors`.
2. `GET /api/Product` من غير token → 401 بـ `code: Common.Unauthorized`. جرّب `Accept-Language: en`.
3. افتح `/api/xyz` → 404 بنفس الشكل.

**ملاحظة:** GET على endpoint بتاع POST بيرجع 404 مش 405 (زي الأول)؛ باقي الـ methods بترجع 405.

---

### F2-S2 — نقل الـ controllers · اتلغت (D26) · 2026-11-25

**القرار (بلال):** مفيش نقل للـ 30 controller مرة واحدة. كل موديول يراجع الـ controllers بتاعته، وينقل بس الـ endpoints اللي الشاشات محتاجاها بعد ما تتكتب بالشكل الصحيح، والباقي يتمسح.

**التأثير:**
- **الداتا:** مفيش.
- **الكود:** الـ controllers القديمة تفضل بشكلها لحد موديولها. `PagedList` و`ApiResponse` و`PaginationParams` يتمسحوا مع آخر موديول بيستخدمهم.
- **الـ UI:** مفيش، لأن الفرونت الجديد بيتبني موديول موديول على الـ endpoints الجديدة.
- **الأمان:** الـ 26 `ex.Message` في الـ controllers والـ 73 في الـ services يفضلوا لحد موديولاتهم.
- **الخطة:** «تعريف الخلاص» لأي موديول في `PLAN.md` بقى فيه بند صريح بالنقل ده، علشان مفيش controller يتنسي. F3-S1 وFE-S1 بيعتمدوا على F2 (الهيكل) فمش متأثرين.

---

### F3-S1 — Audit وسجل التغييرات · خلص · 2026-11-26

**الـ business:** شاشة «سجل التغييرات» (78) والشريط الزمني و«آخر تعديل»: مين غيّر إيه وإمتى، قبل ← بعد، والسجل مبيتمسحش ولا يتعدل. ومحدش يقدر يعمل عملية باسم حد تاني (C7).

**القرارات (2026-11-26، كلها «a»):** D27 الأعمدة القديمة بتتملي بالاسم من الـ token؛ D28 سطر لكل تغيير + JSON قبل/بعد + أحداث من الـ service؛ D29 بالتعليم `[Audited]`، دلوقتي `Products` و`Supplier`؛ D30 الكود + trigger في الداتابيز.

**اللي اتعمل:**
1. **مين وإمتى من الـ token (D27)** — `Infrastructure/Data/Interceptors/AuditFieldsInterceptor.cs`: مع كل `SaveChanges` أي entity فيها عمود `CreateBy`/`UpdateBy`/`DeleteBy` (أو أسامي `IAuditedEntity` الجديدة) بيتملي من `ICurrentUserService`، والوقت من `TimeProvider` بـ UTC.
   - إضافة: `CreateBy` = المستخدم، و`UpdateBy`/`DeleteBy` بيتمسحوا (لو الفرونت بعتهم).
   - تعديل: `CreateBy`/`CreateAt` مبيتكتبوش تاني. `UpdateBy`/`UpdateAt` من الـ token.
   - `IsDeleted` من false لـ true: `DeleteBy`/`DeleteAt` بيتملوا. ومن true لـ false: بيتمسحوا. غير كده مبيتكتبوش.
   - برّه أي request (الـ seed أو job): القيمة اللي الكود حطها بتفضل زي `"System"`.
   - الـ entity اللي بتتعمل `State = Modified` من غير ما تتقري (detached): `EntityEntryOriginalValues.cs` بيقرا الصف من الداتابيز الأول علشان القيم القديمة تبقى صح.
   - العقد الجديد للـ entities الجديدة: `Domain/Common/IAuditedEntity.cs`.
2. **جدول `AuditEntries` (D28، D30)** — `Domain/Entities/Audit/AuditEntry.cs` + `AuditAction`، والإعدادات في `AppDbContext.ConfigureAuditEntries`: 5 `index` (الوقت، المستخدم، الشاشة، المستند، الـ reference)، و`FK` على المستخدمين من غير cascade. الـ migration هي `20261126161447_AddAuditEntries`، وفيها trigger `TR_AuditEntries_AppendOnly` بيرفض أي `UPDATE` أو `DELETE` حتى من SSMS (الخطأ 50030).
3. **الالتقاط (D28، D29)** — `AuditEntriesInterceptor.cs`: أي entity عليها `[Audited(AuditAreas.X, ReferenceProperty = ...)]` بتكتب سطر لكل إضافة، وتعديل (الحقول اللي اتغيرت بس، قبل وبعد)، و`soft delete`، ورجوع، ومسح. الأعمدة بتاعة مين وإمتى مش بتظهر في القايمة، وكمان أي حقل عليه `[NotAudited]`.
   - السطر فيه: `UserId` واسمه وقتها، والوقت، والـ IP، والـ `traceId`.
   - نفس الـ transaction: لو العملية رجعت (rollback) السطر بيرجع معاها، ولو الحفظ فشل مفيش سطر بيفضل معلّق لحفظ بعده. الصف الجديد بياخد الـ id بتاعه بعد الحفظ، فسطره بيتكتب في حفظ تاني جوه نفس الـ transaction، ولو مفيش transaction مفتوحة الـ interceptor بيفتح واحدة حوالين الاتنين.
   - التعديل أو المسح لسطر في السجل من EF بيترمي `InvalidOperationException`.
   - الأحداث اللي الـ diff مش بيوصفها («وقف حساب»، «تأكيد فاتورة»): `IAuditTrail.Record(new AuditEvent(...))` في `Application/Services.contract/AuditTrail/`، والتنفيذ في `Infrastructure/Services/AuditServices/AuditTrail.cs`. الحدث بيتكتب مع الحفظ الجاي بتاع الـ service.
   - التسجيل في `Program.cs`: `TimeProvider.System`، والـ interceptor بتاع الأعمدة الأول وبعده بتاع السجل، و`IAuditTrail`.
4. **اتمسح:** `ChangeLogService` و`IChangeLogService` و`IAuditableEntity`، والـ members بتوعهم في `IServiceManager` و`ServiceManager` (محدش كان بيستخدمهم).

**برّه الجلسة:** endpoint شاشة 78 (M2)؛ ترجمة أسامي الحقول والشاشات (مع كل موديول)؛ تعليم باقي الـ entities بـ `[Audited]` (كل موديول بتاعه)؛ `ApprovedBy` و`MakeTransactionUser` و`DateTime.Now` (كل موديول). `ExecuteUpdate`/`ExecuteDelete` مبيعدّوش على الـ interceptors، فممنوع نستخدمهم على entity عليها `[Audited]`.

**التجربة:** اتعملت على داتابيز مؤقتة `SadatSearmErp_AuditTest` بـ harness برّه الـ repo (14 + 4 + 19 حالة، كلها نجحت)، وبعدين الداتابيز اتمسحت. الـ build نضيف و42/42 test.

**Commits:** `09d4faf` (الأعمدة)، `f15202c` (الجدول والـ trigger)، `9b63d50` (السجل)، `2e1bb96` (المسح والـ README). بلال أكّد إن كله شغال (2026-11-26).

**إزاي تتأكد:**
1. شغّل الـ API، والـ migration `AddAuditEntries` هتتطبق لوحدها (D20).
2. سجّل دخول وعدّل منتج من Swagger بـ `PUT /api/Product` (غيّر `sellingPrice`، وحط في `createBy` و`deleteBy` أي كلام).
3. في SSMS شغّل ده:
   ```sql
   SELECT TOP 10 OccurredAt, UserName, Area, Action, EntityId, Reference, Changes
   FROM SadatSearmErp.dbo.AuditEntries ORDER BY Id DESC;
   SELECT Id, CreateBy, UpdateBy, UpdateAt, DeleteBy FROM SadatSearmErp.dbo.Products WHERE Id = <id>;
   ```
   المفروض تلاقي سطر `Action = 2` وفيه `[{"field":"SellingPrice","old":…,"new":…}]` باسمك، و`UpdateBy` هو الـ id بتاعك، و`CreateBy` زي ما هو، والكلام اللي بعته متكتبش.
4. جرّب `DELETE FROM SadatSearmErp.dbo.AuditEntries;` — المفروض يترفض بالرسالة `AuditEntries is append-only`.

---

### F4F5-S1 — ترقيم المستندات والتعارض · خلص · 2026-11-26

**الـ business:** كل مستند بياخد رقم الناس بتتكلم بيه (`INV-1038`، `PUR-0224`، `RC-0368`، `RET-0044`، `TR-0094`، `CNT-0013`، `INS-0412`، `W-2231`، `JE-4471`) من غير تكرار، حتى لو اتنين أكّدوا في نفس الثانية. ولو اتنين عدّلوا نفس رصيد المخزن في نفس اللحظة، التاني بيترفض بدل ما يكتب فوق الأول.

**القرارات (2026-11-26، كلها «a»):** D31 ترقيم من غير فراغات جوه transaction المستند؛ D32 عداد واحد مستمر من غير تصفير سنوي؛ D33 `rowversion` على `Stock` و`SalesInvoices` و`PurchaseInvoice`، والمحافظ مع جداولها في M5 وM11؛ D34 الترقيم من 1 بـ 4 خانات على الأقل.

**اللي اتعمل:**
1. **الترقيم (F4):**
   - جداول وأنواع: `Domain/Enums/DocumentType.cs` فيه الـ 9 أنواع (`tinyint`، ومحدش يغيّر قيمة موجودة). و`Domain/Entities/Numbering/DocumentSequence.cs` فيه النوع كـ key، والبادئة، وآخر رقم، وأقل عدد خانات، والصفوف الافتراضية في `Defaults`.
   - الإعداد في `AppDbContext.ConfigureDocumentSequences` بـ `HasData`، والـ migration هي `20261126170225_AddDocumentSequences` وفيها 9 صفوف كلها من صفر.
   - الخدمة: `Application/Services.contract/Numbering/IDocumentNumberService.cs` و`Infrastructure/Services/NumberingServices/DocumentNumberService.cs`، ومتسجلة في `Program.cs`. بتعمل `UPDATE … OUTPUT` واحد: SQL Server بيقفل الصف لحد ما الـ transaction بتاعة الـ service تخلص، فالطلبات اللي في نفس اللحظة بتقف في طابور، وكل واحد بياخد الرقم اللي بعده. ولو العملية رجعت (rollback) الرقم بيرجع. ولو اتندهت من غير transaction بترمي `InvalidOperationException`.
2. **التعارض (F5):**
   - `[Timestamp] RowVersion` على `Stock` و`SalesInvoices` و`PurchaseInvoice`، والـ migration هي `20261126170501_AddRowVersions`.
   - `ErrorCodes.ConcurrencyConflict` مع مفتاح `Common.ConcurrencyConflict` بالعربي («حد تاني عدّل البيانات دي قبلك. حدّث الصفحة وحاول تاني») والإنجليزي.
   - `ExceptionHandlingMiddleware.ToCode`: أي `DbUpdateConcurrencyException` بيرجع 409 بالكود ده.
   - كل الأماكن القديمة اللي بتعدّل `Stock` والفواتير بتقرا الصف الأول، فمفيش service اتلمست.

**التجربة:** اتعملت على داتابيز مؤقتة `SadatSearmErp_SeqTest` بـ harness برّه الـ repo (7 + 5 حالات، كلها نجحت)، وبعدين اتمسحت:
- 50 طلب في نفس اللحظة طلعوا `INV-0001` لحد `INV-0050` بالظبط.
- الـ rollback رجّع الرقم.
- الأنواع مستقلة عن بعض، وبعد `9999` الرقم بيبقى `PUR-10000`.
- من غير transaction بيترمي خطأ.
- سحبتين من نسخة قديمة لنفس الـ `Stock`: التانية اترفضت والرصيد فضل 70 مش 80.
- طريقة الكود القديم (`State = Modified` بعد القراية) لسه شغالة.

الـ build نضيف و42/42 test. الـ 409 بالكود الجديد متجرّبش من HTTP، لأن مفيش endpoint النهارده بيسيب الـ exception يطلع (الـ services القديمة بتمسكه، D24)، بس هو نفس الـ mapping اللي اتجرّب في F2-S1.

**برّه الجلسة (في الـ Known issues):**
- `SO{Id}` و`PO{Id}` والرقم العشوائي للقيود بيتشالوا لما الـ services تتكتب من جديد (M6، M7، F6/M3).
- الـ `unique index` على رقم الفاتورة.
- قرار «الرقم مع المسودة ولا مع التأكيد» (M6/M7).

**Commits:** `4f36242` (الترقيم)، `7c85055` (التعارض والـ README). بلال أكّد إن كله شغال (2026-11-26).

**إزاي تتأكد:**
1. شغّل الـ API، والـ migrations هتتطبق لوحدها.
2. في SSMS شغّل ده:
   ```sql
   SELECT * FROM SadatSearmErp.dbo.DocumentSequences;   -- 9 صفوف، LastNumber = 0
   SELECT TOP 1 RowVersion FROM SadatSearmErp.dbo.Stocks; -- عمود rowversion موجود
   ```
3. جرّب الترقيم:
   ```sql
   BEGIN TRAN;
   UPDATE SadatSearmErp.dbo.DocumentSequences SET LastNumber = LastNumber + 1
   OUTPUT inserted.Prefix, inserted.LastNumber WHERE DocumentType = 1;
   ROLLBACK;
   ```
   المفروض يطلع `INV` و`1`، وبعد الـ `ROLLBACK` الـ `LastNumber` يرجع `0`.

### F6-S1 — محرك الترحيل المحاسبي · خلص · 2026-11-27

**الـ business:** أي عملية فيها فلوس (تأكيد بيع، استلام شراء، سند، مصروف، رواتب، جرد) هتكتب قيدها من مكان واحد بس: `IJournalPostingService`.

مثال: تأكيد `INV-0040` بيبعت للمحرك:
- مدين العميل.
- دائن المبيعات.
- مدين تكلفة البضاعة.
- دائن المخزون.
- المصدر: فاتورة بيع 40.

فيطلع `JE-0001` مرحّل جوه transaction التأكيد. ولو الفاتورة اتلغت، `ReverseAsync` بيعمل `JE-0002` بالعكس ومربوط بالأصلي، ومينفعش يتعكس مرتين. والقيد المرحّل مبيتعدلش ولا يتمسح من أي مكان في الكود.

**الوضع قبلها:**
- كل service بتبني قيدها بإيدها بأكواد نصية زي `"1.1.3"` و`"4.1"` و`"5.2"`.
- القيد مكانش فيه رقم، ولا مصدر صريح، ولا علامة إنه نظامي، ولا ربط بالقيد العكسي.
- العكسي بتاع البيع ممكن يتعمل مرتين (C6)، وحذف فاتورة الشراء كان بيمسح قيدها المرحّل (C10).

**القرارات (2026-11-27، كلها «a»):**
- **D35:** الـ services القديمة فضلت زي ما هي، وكل موديول هيحوّلها للمحرك. لحد كده `EntryNumber` و`SourceType` nullable.
- **D36:** حارس في `SaveChanges` على القيد المرحّل.
- **D37:** القيد العكسي بياخد تاريخ العكس نفسه.
- **D38:** unit tests للقواعد، وharness على DB مؤقتة.

**اللي اتعمل:**
1. **الجدول** (commit `159ffeb`):
   - `Domain/Enums/JournalSourceType.cs` فيه 13 مصدر بنوع `tinyint`: يدوي، وفاتورة بيع، ومرتجع بيع، وفاتورة شراء، ومرتجع شراء، وسند قبض، وسند صرف، ومصروف، ورواتب، وقرض، وعهدة، وجرد، وهدايا.
   - `Domain/Entities/Finance/JournalEntries.cs` اتضاف له:
     - `EntryNumber`، وعليه unique.
     - `SourceType` و`SourceId`، وعليهم index.
     - `IsSystemGenerated`.
     - `ReversalOfEntryId`: FK على نفس الجدول، وعليه unique filtered index، فالقيد ميتعكسش مرتين حتى لو طلبين جم في نفس اللحظة.
     - `IAuditedEntity`، فبيتسجل مين سجّل القيد وإمتى.
     - `[Audited(Accounting)]`، ومرجعه رقم القيد.
     - `Desc` بقى طوله لحد 500 حرف.
   - `JournalEntryDetails.Description`: بيان السطر، لحد 250 حرف.
   - الإعدادات في `AppDbContext.ConfigureJournalPosting`، والـ migration هي `20261127122501_AddJournalPosting`.
2. **القواعد** (commit `0a786ee`):
   - الـ DTOs في `Application/DTOs/FinanceDtos/Posting/JournalDraft.cs`، وفيها `JournalDraft` و`JournalDraftLine` (`DebitTo` و`CreditTo` بـ `SystemAccountCode` أو بـ id) و`PostedJournalEntry`.
   - `Application/Common/JournalDraftRules.cs` فيه القواعد دي:
     - سطرين على الأقل.
     - كل سطر على حساب واحد، وجنب واحد بس، والمبلغ أكبر من صفر.
     - المبلغ رقمين عشريين بالكتير.
     - المدين يساوي الدائن.
     - التاريخ والبيان موجودين.
     - القيد النظامي لازم يكون له `SourceId`، واليدوي ملوش.
     - `Reversed` بيقلب السطور.
   - 11 test جديد في `Tests/Application.UnitTests/Common/JournalDraftRulesTests.cs`.
3. **المحرك** (commit `ec8a25b`):
   - الـ interface في `Application/Services.contract/Finance/IJournalPostingService.cs`، والتنفيذ في `Infrastructure/Services/FinanceService/JournalPostingService.cs`، ومتسجل في `Program.cs`.
   - **`PostAsync`:**
     - بيتأكد من القواعد.
     - بيرفض الشغل لو مفيش transaction.
     - بيجيب كل الحسابات في query واحدة.
     - الحساب النظامي الناقص بيرمي exception.
     - الحساب المقفول أو الأب بيرجع `Journal.AccountNotPostable`.
     - بياخد رقم `JE-` ويحفظ الرأس والسطور في save واحد، والقيد بيبقى مرحّل.
   - **`ReverseAsync`:**
     - القيد اللي مش موجود بيرجع `Journal.EntryNotFound` (404).
     - القيد اللي مش مرحّل بيرجع `Journal.NotPosted` (409).
     - القيد العكسي بيرجع `Journal.CannotReverseReversal` (409).
     - القيد اللي اتعكس قبل كده بيرجع `Journal.AlreadyReversed` (409).
     - التاريخ اللي قبل الأصل بيرمي exception.
     - العكس بيشتغل حتى لو حساب العميل اتقفل بعد البيع.
     - القيد القديم اللي ملوش مصدر بيتعكس كقيد يدوي مربوط بالأصلي.
   - المفاتيح في `Domain/Common/JournalErrorCodes.cs`، والنص بالعربي والإنجليزي في `LocalizationResources.cs`.
4. **الحارس** (commit `ab0e147`):
   - `Infrastructure/Data/Interceptors/PostedJournalGuardInterceptor.cs`، ومتسجل أول واحد قبل الـ audit.
   - أي تعديل أو حذف لقيد مرحّل أو لسطر من سطوره بيرمي exception، فالطلب بيرجع 500. حالة «مرحّل» بتتقري من الـ DB، فالـ attach و`State = Modified` والحذف بالـ id بيتمسكوا كلهم.
   - المسودة بتتعدّل وتترحّل عادي، وبعد الترحيل بتتقفل.

**التجربة:** اتعملت على DB مؤقتة `SadatSearmErp_JournalTest` بـ harness برّه الـ repo. الـ 32 حالة نجحت، وبعدين الـ DB اتمسحت. الحالات شملت:
- الترحيل والرقم.
- الأخطاء: من غير transaction، وقيد مش متوازن، وحساب نظامي ناقص، وحساب مقفول أو أب.
- الـ rollback بيرجّع الرقم.
- العكس وكل رفضه.
- طلبين عكس في نفس اللحظة: واحد بس اتسجل.
- الحارس في 4 طرق تعديل وحذف.
- المسودة بتتعدّل وتترحّل.
- الطريقة القديمة (الرأس الأول وبعده السطور) لسه شغالة، والقيد القديم بيتعكس.

الـ build نضيف، و53/53 test.

**برّه الجلسة:**
- حسابات النظام الجديدة (الضريبة، والخزنة، والقروض، والرواتب المستحقة…) في M3.
- شاشة القيد اليدوي وكشف الحساب، و`IsPosted` → `Status`، في M3.
- تحويل البيع والشراء والرواتب والقروض للمحرك في M6 وM7 وM9، وبعدها `EntryNumber` و`SourceType` يبقوا required.
- الحارس لسه مبيمنعش **إضافة** سطر لقيد مرحّل، لأن الـ services القديمة بتحفظ الرأس الأول وبعده السطور. ده بيتقفل في M3.
- حذف فاتورة شراء عليها قيد مرحّل بقى بيرجع 500 بدل ما يمسح القيد، لحد ما M6 يحوّله لإلغاء.

**إزاي تتأكد:**
1. شغّل الـ API، والـ migration هتتطبق لوحدها.
2. في SSMS:
   ```sql
   SELECT TOP 5 Id, EntryNumber, SourceType, SourceId, IsSystemGenerated, ReversalOfEntryId, CreatedAt
   FROM SadatSearmErp.dbo.journalEntries ORDER BY Id DESC;   -- الأعمدة الجديدة موجودة
   SELECT name, is_unique, filter_definition FROM SadatSearmErp.sys.indexes
   WHERE object_id = OBJECT_ID('SadatSearmErp.dbo.journalEntries');  -- EntryNumber و ReversalOfEntryId unique
   ```
3. من Swagger اعمل قيد يدوي ورحّله (`JournalEntry` → add ثم post)، وبعدين جرّب تعدّله بـ update: هيرجع رفض زي الأول. ولو في أي مكان تاني عدّلت قيد مرحّل، الطلب هيرجع 500 والـ log هيقول `D36`.
4. شغّل `dotnet test`: لازم يطلع 53/53.

**التأكيد:** بلال أكّد يوم 2026-11-27 إن الـ tests نجحت عنده (53/53). والتجربة من الشاشة (الترحيل والعكس) اتأجلت لـ M3، لما شاشة القيد اليدوي تبقى جاهزة. وفي الـ session دي كمان اتصلّح `tools/tracker.py`: الـ `--commit` بقى بيقبل hashes مفصولة بفاصلة، ومبيكررش حاجة موجودة.

---
### F7-S1 — محرك الموافقات · خلص · 2026-11-27

**الـ business:** شاشة «مركز الموافقات» (شاشة 9) فيها كل حاجة مستنية قرار في مكان واحد، والأقدم بيظهر الأول. أمثلة:
- طلب إلغاء `INV-1038`، ومعاه اللي هيحصل لو اتوافق عليه.
- تحويل نقاط، والموافقة بتبقى مقفولة لو رصيد التاجر مش كفاية.
- تأكيد خزنة، أو إجازة، أو قرض، أو طلب صلاحية.

الرفض لازم يبقى معاه سبب، والسبب بيوصل لصاحب الطلب. والموافقة الجماعية بتظهر لما تفتح تاب نوع واحد. والزرار «مستني موافقتك» في التوب بار بيعرض العدد.

**الوضع قبلها:**
- كل موديول ليه حالة بشكله: `DeleteStatus` في `BaseInvoice`، و`Status`/`ApprovedBy`/`RejectionReason` في `EmployeeLeaveRequest`.
- مفيش مكان واحد للموافقات.
- مفيش حاجة بتمنع موافقتين في نفس اللحظة، ولا طلبين لنفس الحاجة.

**القرارات (2026-11-27):**
- **D39 (أ):** الـ handler بيبني الكارت وقت القراية، دفعة واحدة لكل نوع.
- **D40:** مينفعش حد يوافق على طلبه أو يرفضه، إلا `super_admin`.
- **D41 (أ):** الموافقة الجماعية بتعمل transaction لكل طلب، وبترجع نتيجة كل واحد.
- **D42 (أ):** المحرك بس، وبيتجرّب بـ handler تجريبي. والأنواع الحقيقية بتيجي مع موديولاتها.

**اللي اتعمل:**
1. **الجدول** (commit `0a669af`):
   - `Domain/Enums/ApprovalType.cs`، وفيه:
     - `ApprovalType`: إلغاء بيع، وإلغاء شراء، وتحويل نقاط، وتأكيد خزنة، وإجازة، وقرض، وطلب صلاحية، ونسيت كلمة السر. كل نوع ليه رقم ثابت.
     - `ApprovalGroup`: التابات الخمسة.
     - `ApprovalStatus`: مستني، واتوافق، واترفض، واتسحب.
     - `ApprovalTypes.GroupOf`: بيحدد كل نوع في أنهي تاب.
   - `Domain/Entities/Approvals/ApprovalRequest.cs`، وفيه:
     - النوع، و`SubjectId`، و`Payload` (لحد 2000 حرف)، والسبب (إجباري ولحد 500 حرف)، والحالة.
     - مين قرر وإمتى وسببه.
     - `RowVersion`.
     - مين طلب وإمتى من `IAuditedEntity`، يعني من الـ token.
     - `[Audited(Approvals)]`.
   - الإعدادات في `AppDbContext.ConfigureApprovals`:
     - index على (الحالة، النوع، وقت الطلب) للقايمة.
     - index على (مين طلب، الحالة).
     - **unique filtered** على (النوع، `SubjectId`) للطلبات المستنية بس.
   - الـ migration: `20261127181225_AddApprovalRequests`، وبتعمل جدول جديد بس.
2. **العقد والقواعد** (commit `ca6440b`):
   - `Application/Services.contract/Approvals/IApprovalHandler.cs`: كل موديول بيسجّل handler لكل نوع عنده. فيه:
     - `Type`.
     - `DecidePermission`.
     - `ValidateSubmitAsync`.
     - `DescribeAsync`، ودي بتاخد دفعة طلبات مرة واحدة.
     - `ApproveAsync`، ودي بتشتغل جوه transaction المحرك.
     - `ReleaseAsync`، ودي بتشتغل لما الطلب يترفض أو يتسحب.
   - `IApprovalService.cs`.
   - الـ DTOs في `Application/DTOs/Approvals/ApprovalDtos.cs`.
   - `Application/Common/ApprovalRules.cs`:
     - مين يقدر يقرر (D40).
     - الطلب بيتأخر بعد 24 ساعة.
     - السبب.
     - أقصى عدد في الموافقة الجماعية 100.
   - 11 test في `Tests/Application.UnitTests/Common/ApprovalRulesTests.cs`.
3. **الـ service** (commit `e21ca43`):
   - `Infrastructure/Services/ApprovalServices/ApprovalService.cs`، ومتسجل في `Program.cs`.
   - **الطلب** (`SubmitAsync`):
     - الموديول بينده عليه من الـ endpoint بتاعه.
     - السبب الفاضي بيرجع `Approval.ReasonRequired`.
     - الطلب التاني لنفس الحاجة بيرجع 409 `Approval.AlreadyPending`، حتى لو الاتنين جم في نفس اللحظة، لأن الـ index بيمسكها.
     - النوع اللي ملوش handler بيرمي exception.
   - **القايمة والأرقام:**
     - بتظهر بس الأنواع اللي عندك صلاحيتها، والـ `super_admin` بيشوف كله.
     - الطلبات بتاعتك مش بتظهر عندك، إلا لو انت `super_admin`.
     - الأقدم الأول.
     - كل نوع بياخد query واحدة للكروت.
   - **القرار:** transaction واحدة لكل طلب:
     - الطلب بيتحجز الأول، بحالته الجديدة والـ `RowVersion`.
     - بعدين الـ handler بيشتغل.
     - بعدين الاتنين بيتحفظوا مع بعض.
     - لو الـ handler فشل، كله بيرجع والطلب بيفضل مستني.
     - لو اتنين قرروا في نفس اللحظة، التاني بياخد 409 `Approval.AlreadyDecided`.
   - **الرفض** لازم يبقى معاه سبب. و**السحب** لصاحب الطلب بس.
   - **الموافقة الجماعية:** كل طلب لوحده، والرد فيه نتيجة كل واحد ورسالته.
   - المفاتيح في `Domain/Common/ApprovalErrorCodes.cs`، والنص بالعربي والإنجليزي في `LocalizationResources.cs`.
4. **الـ endpoints** (commit `9914418`):
   - `AlSadat-Seram.Api/Controllers/ApprovalsController.cs`، على `BaseApiController.HandleResult`.
   - عليه `[Authorize]` بس، لأن صلاحية كل نوع بتتشيك جوه الـ service.

**التجربة:** اتعملت على DB مؤقتة `SadatSearmErp_ApprovalTest` بـ harness برّه الـ repo. استعملت handler تجريبي لنوعين و5 يوزرز: اللي بيطلب، ومدير، ويوزر من غير صلاحية، ويوزر عنده صلاحية القروض بس، و`super_admin`. الـ 40 حالة نجحت، وبعدين الـ DB اتمسحت. الحالات شملت:
- الطلب، والطلب المكرر، وطلبين في نفس اللحظة.
- القايمة والفلترة والـ paging والأرقام لكل يوزر.
- الموافقة، والموافقة على طلبك، والموافقة اللي الـ handler رفضها وإن مفيش حاجة اتحفظت، وموافقتين في نفس اللحظة والـ handler اشتغل مرة واحدة.
- الرفض والسحب والتفاصيل.
- الموافقة الجماعية بخمس حالات.
- الـ index نفسه.

الـ build نضيف (Release)، و64/64 test.

**برّه الجلسة:**
- إشعار الرفض في F8.
- الأنواع الحقيقية مع موديولاتها: M1 (طلب صلاحية، ونسيت كلمة السر)، وM5 (النقاط)، وM6 (إلغاء البيع)، وM7 (إلغاء الشراء)، وM9 (الإجازات والقروض)، وM11 (الخزنة).
- `DeleteStatus` القديم بيتشال في M6/M7.
- صلاحية كل نوع بتتقري من الـ JWT لحد ما M1 يحوّلها للـ cache (D3).
- ضم العداد لـ `/me/badges` في M1.

**إزاي تتأكد:**
1. اقفل الـ API وشغّله تاني، والـ migration `AddApprovalRequests` هتتطبق لوحدها.
2. من Swagger، بعد الـ login:
   - `GET /api/approvals/summary` لازم يرجع `{ "total": 0, "overdue": 0, "byType": [] }`.
   - `GET /api/approvals` لازم يرجع قايمة فاضية بشكل `PagedResult`.
   - مفيش أنواع حقيقية لسه، وده حسب D42.
3. جرّب `POST /api/approvals/1/approve`، والمفروض يرجع 404 ومعاه `Approval.NotFound`.
4. جرّب `POST /api/approvals/1/reject` بـ body فاضي `{}`، والمفروض يرجع 400 من الـ validation.
5. في SSMS:
   ```sql
   SELECT name, is_unique, filter_definition FROM SadatSearmErp.sys.indexes
   WHERE object_id = OBJECT_ID('SadatSearmErp.dbo.ApprovalRequests');
   ```
   لازم تلاقي `IX_ApprovalRequests_Type_SubjectId` وهو unique ومعاه `([Status]=(1) AND [SubjectId] IS NOT NULL)`.
6. شغّل `dotnet test`، ولازم يطلع 64/64.

**التأكيد:** بلال أكّد يوم 2026-11-27.

---
### F8-S1 — الإشعارات · خلص · 2026-11-27

**الـ business:** الإشعارات بتظهر في جرس التوب بار ومعاه عداد غير المقروء، وفي لوحة الإشعارات، وفي «كل الإشعارات» (شاشة 66). أمثلة:
- طلب إلغاء `INV-1038` بيوصل لكل اللي يقدروا يقرروا فيه في نفس اللحظة.
- الرفض بيوصل لصاحب الطلب ومعاه السبب.
- تأكيد الخزنة بيتعمل من الإشعار نفسه.
- كل نوع يتقفل من التفضيلات (شاشة 7)، ما عدا طلبات الموافقة.

**الوضع قبلها:**
- `Notification` فيه نص ثابت ونوع نص.
- `NotificationService` و`INotificationDispatcher` فاضيين ومعمول لهم comment.
- `AddSignalR` موجود، بس مفيش hub.
- مفيش تفضيلات.
- F7 مبيبعتش أي إشعار.

**القرارات (2026-11-27):**
- **D5 (أ):** SignalR من الأول.
- **D43 (أ):** الـ push فيه `{ id, unreadCount }` بس، والفرونت بيجيب الإشعار بالـ GET.
- **D44 (أ):** النوع المقفول مبيتعملش خالص، والموافقات وتغيير الصلاحيات مبيتقفلوش.

**اللي اتعمل:**
1. **الجدول** (commits `3aa68e6` + `f979d85`، والـ migration اتعملت تاني في `872e0dd`):
   - `Domain/Enums/NotificationType.cs`، وفيه:
     - 9 أنواع للإشعارات.
     - `NotificationCategory`، وهي تابات شاشة 66.
     - `NotificationTypes.CategoryOf`، و`NotificationTypes.CanMute`.
   - `Domain/Entities/Notifications/Notification.cs`، وفيه:
     - المستلم.
     - النوع.
     - `MessageKey`.
     - `Args`، وده JSON لحد 2000 حرف، والعربي بيتخزن زي ما هو.
     - `LinkKind`/`LinkId`.
     - `ApprovalRequestId`.
     - `CreatedAt`/`ReadAt`.
   - `NotificationMute`، وده سطر لكل (يوزر، نوع) مقفول.
   - `Domain/Common/NotificationLinks.cs`.
   - الإعدادات في `AppDbContext.ConfigureNotifications`:
     - index على (المستلم، الوقت).
     - index بفلتر غير المقروء.
     - FKs بـ `NoAction`.
   - الـ migration: `RebuildNotifications`.
     - بتمسح أي سطور قديمة الأول، حسب D0.
     - بتشيل `Message`/`Type` نص/`IsRead`/`UserId`.
   - اتشالوا:
     - `INotificationService` القديم، و`NotificationService` القديم الفاضي.
     - `INotificationDispatcher`.
     - `NotificationDto` القديم.
     - السطور بتاعتهم في `ServiceManager`/`IServiceManager`.
2. **الـ publisher والـ push** (commit `872e0dd`):
   - `Application/Services.contract/Notifications/INotificationPublisher.cs`:
     - `PublishAsync(message, users)`.
     - `PublishToPermissionAsync(message, permission, except)`، وده لكل اللي عندهم الصلاحية والـ Admin، والمحذوفين مستثنيين.
     - `INotificationPushSender`.
   - `NotificationPublisher`:
     - بيحفظ في نفس الـ `DbContext`، يعني جوه transaction العملية.
     - بيشيل اللي قافلين النوع.
   - `Infrastructure/Data/Interceptors/NotificationPushInterceptor.cs`:
     - بيحط الإشعار في الطابور بعد الـ commit بس.
     - ولو مفيش transaction، بيحطه بعد الـ save على طول.
     - والـ rollback معناه مفيش push.
   - `NotificationPushQueue`، وهو Channel.
   - `NotificationPushWorker`، وهو `BackgroundService`:
     - بيعد غير المقروء لكل مستلم في query واحدة.
     - بيبعت `{ id, unreadCount }`.
     - لو فشل، بيكتب log بس.
   - `NotificationService`، وده بتاع القراية:
     - النص بيتترجم بلغة الـ request، والـ arg ممكن يبقى مفتاح ترجمة هو كمان.
     - `canAct` بييجي من `IApprovalService.DecidableAsync`.
     - مقروء، والكل مقروء.
     - التفضيلات.
   - المفاتيح:
     - `Notification.*`، و`ApprovalType.*` (أسامي الأنواع)، بالعربي والإنجليزي.
     - `Domain/Common/NotificationErrorCodes.cs`.
   - 11 test في `NotificationTypesTests.cs`.
3. **الـ hub** (commit `49fde96`):
   - `AlSadat-Seram.Api/Hubs/NotificationsHub.cs`، وفيه:
     - الـ hub على `/hubs/notifications`، ومعاه `[Authorize]`.
     - الـ method `notification`.
     - `SignalRNotificationPushSender`.
     - `TokenUserIdProvider`.
   - في `Program.cs`:
     - `OnMessageReceived` بيقرا `access_token` للـ path ده بس.
     - `AddHostedService<NotificationPushWorker>`.
     - `MapHub`.
4. **الـ endpoints** (commit `e589ef6`): `NotificationsController`، وفيه:
   - `GET /api/notifications?category=&unreadOnly=&from=&page=&pageSize=`.
   - `GET unread-count`.
   - `GET {id}`.
   - `POST {id}/read`.
   - `POST read-all`.
   - `GET`/`PUT preferences`.
5. **ربط F7** (commit `353cf01`) في `ApprovalService`:
   - **الطلب الجديد:**
     - بيوصل لكل اللي يقدروا يقرروا فيه، ما عدا اللي طلبه.
     - الطلب وإشعاراته في transaction واحدة.
   - **الموافقة أو الرفض:**
     - بيوصل لصاحب الطلب، ومع الرفض بيوصل السبب.
     - بيتبعت جوه transaction القرار.
     - لو الـ handler فشل، مفيش إشعار.
   - **السحب، أو قرار الـ super_admin في طلبه هو:** مفيش إشعار.

**التجربة:**
- **harness جوه نفس البروسيس** على DB مؤقتة `SadatSearmErp_NotificationTest`:
  - 33 حالة نجحت، وبعدين الـ DB اتمسحت.
  - الحالات:
    - الـ push بعد الـ commit، ومفيش push بعد الـ rollback.
    - القفل.
    - إن الموافقات مبتتقفلش.
    - حاملين الصلاحية والـ Admin، من غير المحذوف.
    - إشعارات F7 بالعربي والإنجليزي.
    - `canAct`.
    - القايمة والفلاتر والعداد والمقروء.
    - إشعار يوزر تاني بيرجع 404.
    - التفضيلات.
    - الـ worker.
- **harness end-to-end:**
  - شغّل الـ API الحقيقي (`Program.cs`) بـ `WebApplicationFactory` على DB مؤقتة `SadatSearmErp_HubTest`، ووصّل client SignalR حقيقي.
  - 14 حالة نجحت، وبعدين الـ DB اتمسحت.
  - الحالات:
    - الـ migrations اتطبقت.
    - الـ hub من غير token بيرجع 401، وبـ `access_token` بيرجع 200.
    - `access_token` على `/api` بيرجع 401.
    - الـ push وصل للي يخصه بس، وشكله `{ id, unreadCount }`.
    - الـ rollback ملوش push.
    - الـ GET بالإنجليزي.
    - التفضيلات بترجع 400 مع `traceId`.
- **harness الموافقات بتاع F7:** اتشغّل تاني، والـ 40 حالة نجحوا.

الـ build نضيف (Release)، و75/75 test.

**برّه الجلسة:**
- الأنواع نفسها بتتبعت من موديولاتها: المخزون في M4، والفواتير في M6/M7، والتصدير في F10، والرسايل والعروض في M13، والصلاحيات في M1.
- `/me/badges` في M1.
- مسح الإشعارات القديمة في F14.
- backplane (Azure SignalR أو Redis) لو بقى فيه أكتر من سيرفر.
- **لقيتها وأنا بجرّب، ودي من قبل F8:**
  - الـ global rate limiter في `Program.cs` بيستعمل `RemoteIpAddress!`.
  - فأي request مفيهوش IP بيرجع 500 (زي TestServer أو بعض الـ proxies).
  - اتصلحت بعد موافقتك في commit `3354d52`: الـ request اللي مفيهوش IP بقى بياخد bucket مشترك بدل الـ 500. واتأكدت بالـ end-to-end harness من غير أي تحايل.

**إزاي تتأكد:**
1. اقفل الـ API وشغّله تاني، والـ migrations `AddApprovalRequests` و`RebuildNotifications` هتتطبق لوحدها.
2. من Swagger، بعد الـ login:
   - `GET /api/notifications/unread-count`، ولازم يرجع `{ "count": 0 }`.
   - `GET /api/notifications/preferences`، ولازم يرجع 9 أنواع، و`canMute: false` لـ 1 و2 و3.
   - `PUT /api/notifications/preferences` بـ `{"items":[{"type":1,"enabled":false}]}`، ولازم يرجع 400 ومعاه `Notification.CannotMute`.
   - `PUT` بـ `{"items":[{"type":4,"enabled":false}]}`، ولازم يرجع 200، ونقص المخزون يبقى `enabled: false`.
3. الـ hub من الـ browser console، بعد ما تحمّل `@microsoft/signalr`:
   ```js
   const c = new signalR.HubConnectionBuilder()
     .withUrl("/hubs/notifications", { accessTokenFactory: () => "<token>", withCredentials: false })
     .build();
   c.on("notification", p => console.log(p)); await c.start();
   ```
   لازم الاتصال ينجح. والـ push نفسه هيبان لما أول موديول يبعت إشعار.
4. شغّل `dotnet test`، ولازم يطلع 75/75.

**ملحوظة للفرونت:**
- الـ SignalR client بياخد `withCredentials: false`، لأن الـ token جاي من `accessTokenFactory` والـ CORS مفيهوش `AllowCredentials`.
- بعد كل push، اعمل `GET /api/notifications/{id}`.
- لما الاتصال يرجع بعد ما يقع، اعمل `GET unread-count`.

**التأكيد:** بلال أكّد يوم 2026-11-27، ووافق على تصليح الـ rate limiter.

### F10-S1 — الهياكل المشتركة (التصدير، الملفات، الطباعة، الأسماء باللغتين) · خلص · 2026-12-01

**الـ business:**
- **التصدير:** زرار «تصدير Excel / PDF» في كل جدول. الملف فيه اللوجو، والفلاتر، ومين صدّر وإمتى، وأرقام حقيقية، واتجاه RTL.
- **الملفات:** صورة المنتج، وإيصال المصروف، وصور المعاينة، واللوجو، ومرفقات الرسايل.
- **الطباعة (شاشة 19):** A4 أو A5، وراس الشركة، والمبلغ بالحروف، و«طبعها … · التاريخ»، و«صفحة x من y»، و«آخر طباعة».
- **الأسماء باللغتين:** اسم عربي إجباري، وإنجليزي اختياري بيرجع للعربي لو فاضي.

**الوضع قبلها:**
- Excel كان بـ 3 مكتبات: ClosedXML في 6 services، وEPPlus 8 في تصدير الرواتب (من غير license، فغالبًا بيقع)، وExcelDataReader في استيراد الحضور.
- QuestPDF كان شغال لفاتورتين بس، واللوجو جاي من `Assets/Images/logo.png`، والـ watermark معمول بـ `System.Drawing`، وده مبيشتغلش على Linux.
- مكانش فيه تخزين ملفات، والأسماء كلها كانت `Name` واحد.

**القرارات (2026-12-01):**
- **D7 (أ):** الكود الجديد بـ ClosedXML بس، وEPPlus وExcelDataReader يتشالوا في M9.
- **D8 (أ):** `IFileStorage` بتنفيذ local دلوقتي، وAzure Blob في session الـ deploy.
- **D45 (أ):** التصدير حده 5000 صف، وأكتر من كده يرجع 400. التصدير في الخلفية بييجي مع F14 (D6) قبل M13.
- **D46 (أ):** QuestPDF Community، لأن الإيراد أقل من مليون دولار.
- بلال وافق على تحميل خط IBM Plex Sans Arabic (TTF، license OFL).

**اللي اتعمل:**
1. **أساس الطباعة** (commit `729fec4`):
   - `Infrastructure/Printing/PrintDocumentBase.cs`، وفيه:
     - A4 أو A5، وRTL في العربي.
     - أبيض وأسود، ومفيش خط أصغر من 9pt، ومن غير watermark.
     - الراس: اللوجو والاسم والعنوان والسجل والبطاقة والتليفون في A4، والاسم والتليفون بس في A5.
     - الذيل: «طبعها … · التاريخ» و«صفحة x من y» بالأرقام العربي.
   - `PrintContext`: فيه `Digits()` للأرقام العربي، و`Ltr()` بيمنع التليفون والكود إنهم يتقلبوا جوه السطر العربي.
   - `PrintContextFactory`: بيجيب اسم اليوزر من الـ DB، والوقت بتوقيت مصر (`CompanyClock`).
   - `DocumentPrinter.PrintAsync`: بيطبع ويسجل في `PrintLogs`، والملف بيطلع باسم زي `INV-1041-A4.pdf`.
   - الخط `Infrastructure/Printing/Fonts/*.ttf` متخزن جوه الـ DLL، ومعاه `OFL.txt`.
   - `Application/Common/ArabicAmountInWords.cs`: التفقيط، مع `ArabicDigits`.
   - `Domain/Entities/Printing/PrintLog.cs` و`PrintLogService`:
     - آخر طباعة لكل شكل في المستند.
     - آخر مقاس لكل يوزر في كل شكل.
     - الـ migration: `AddPrintLogs`.
   - بيانات الشركة من `ICompanyProfileProvider`، وتنفيذه `ConfigCompanyProfileProvider`، وده بيقرا ملف جديد متسجل في git هو `AlSadat-Seram.Api/company.json`. ده لأن `appsettings.json` متجاهل في git. والـ provider ده هيتشال في M2.
2. **التصدير** (commit `2e41921`):
   - `IExportService.ExportAsync(ExportTable, ExportFormat)`، والـ `ExportTable` فيه العنوان، والأعمدة بنوعها، والصفوف، والفلاتر.
   - ملف xlsx (`ExcelExportWriter`)، وفيه:
     - شيت RTL.
     - سطر العنوان، وسطر الشركة و«صدّره … · التاريخ»، وسطر الفلاتر.
     - header ثابت وعليه autofilter.
     - أرقام وتواريخ حقيقية، وإجمالي بـ `SUM`.
     - أعمدة النص متنسقة `@` قبل الكتابة.
     - النص اللي بيبدأ بـ `= + - @` بيتكتب بـ quote prefix، فمش بيتنفذ كـ formula.
   - ملف PDF (`ExportPdfDocument`): الـ header بيتكرر في كل صفحة، والصفحة بتبقى بالعرض لو الأعمدة أكتر من 6.
   - أكتر من 5000 صف بيرجع 400 `Export.TooManyRows`.
   - `LogoImage.Shrink` بيصغّر اللوجو مرة واحدة، من 1.5 MB لـ 39 KB، فملف الـ Excel نزل من 1.5 MB لـ 48 KB.
   - `FileDownload`، ومعاه `BaseApiController.HandleFile`.
3. **الملفات** (commit `be3231d`):
   - `IFileStorage`، وتنفيذه `LocalFileStorage`، وده بيستعمل فولدر `FileStorage:LocalRoot`، والـ default هو `App_Data/files` (متجاهل في git). وفيه كمان:
     - الـ key لازم يطابق `yyyy/MM/<guid>.<ext>`.
     - مينفعش الـ path يخرج برّه الفولدر.
     - الكتابة بتحصل في ملف مؤقت الأول، وبعدين بيتنقل لمكانه.
   - `Attachment`، وفيه صاحب الملف (نوع + id)، والاسم، والنوع، والحجم، والـ key، والـ `IAuditedEntity`. والـ migration: `AddAttachments`.
   - `IAttachmentService`، وفيه:
     - نوع الملف بيتعرف من أول bytes (PNG، JPEG، WEBP، PDF).
     - أقصى حجم 10 MB، ومش بيعتمد على `Content-Length` اللي جاي من الكلاينت.
     - الاسم بيتنضف.
     - كل عملية مربوطة بصاحب الملف، فلو جالك id ملف تبع record تاني، بيرجع 404.
     - مفيش endpoint عام.
4. **الأسماء باللغتين** (commit `915963a`):
   - `Domain/Common/ILocalizedName.cs`، و`Application/Common/LocalizedNames.cs`، وفيه:
     - الاسم بيتختار جوه الـ SQL (`COALESCE(NameEn, NameAr)`).
     - `OrderByName` للترتيب.
     - `WhereNameContains` بيدوّر في الاسمين.
     - `Apply` بيعمل trim، والإنجليزي الفاضي بيتحفظ null.
   - الـ entities نفسها بتتغير في موديولاتها.
5. **التجربة:**
   - 139 unit test ناجحة. الجديد منهم: التفقيط والأرقام، وقواعد الملفات، والأسماء.
   - harness على الـ API الحقيقي وDB مؤقتة، واتمسحت بعدها: 30 check ناجحة. منهم:
     - الـ migrations اتطبقت.
     - `company.json` اتقرا.
     - «آخر طباعة» وآخر مقاس.
     - الطباعة واسم اليوزر في الذيل.
     - التصدير بيقول مين صدّر.
     - الملفات: الرفض، والـ owner، والتحميل، والمسح.
     - الـ traversal اترفض.
     - اختيار الاسم بيحصل في SQL.

**مش فيها:**
- الاستيراد الموحد (شاشة 74)، وده مع أول موديول بيستورد.
- التصدير في الخلفية (F14).
- نقل الفاتورتين القديمتين، و`System.Drawing.Common` بيتشال وقتها (M6/M7).
- endpoints، لأن كل موديول بيعمل بتاعته.

**إزاي بلال يتأكد:**
1. من `BACKEND`:
   - `dotnet build AlSadat-Seram.slnx`: لازم يطلع 0 errors.
   - `dotnet test AlSadat-Seram.slnx`: لازم 139 ينجحوا.
2. شغّل الـ API مرة واحدة. الـ migrations `AddPrintLogs` و`AddAttachments` بتتطبق لوحدها. افتح SSMS، وهتلاقي الجدولين `PrintLogs` و`Attachments`.
3. افتح `AlSadat-Seram.Api/company.json`، واملا السجل التجاري والبطاقة والعنوان والتليفون والسطر اللي في آخر الفاتورة بالبيانات الحقيقية.
4. أول موديول هيستعمل الحاجات دي هو M2: المناطق، وبيانات الشركة (شاشة 75).

**بعد كده (نفس اليوم):**
- `tools/tracker.py` بقى فيه أمر `add`، وده بيضيف session جديدة حالتها «لم يبدأ»، وتنسيقها زي السطر اللي جنبها.
- اتضافت بيه session اسمها `F14-S1` (الشغل في الخلفية، D6)، ومكانها في شيت M13 قبل `M13-S1`. commit `0f2156f`.

**التأكيد:** بلال أكّد يوم 2026-12-01. الـ build في Debug طلع 0 errors، والـ tests 139 من 139.

### FE-S1 — مشروع Angular الجديد · خلص · 2026-12-02

**الـ business:**
- الـ session دي محدش من اليوزرز هيشوف منها شاشة. هي الأساس اللي الـ 78 شاشة هتتبني عليه.
- الثيم: غامق، أو فاتح، أو حسب الجهاز.
- اللغة: عربي RTL، أو إنجليزي LTR.
- الأرقام: هندي أو لاتيني. أرقام المستندات بتفضل لاتيني بخط Mono.

**الوضع قبلها:** مكانش فيه أي فرونت في الـ repo.

**القرارات (2026-12-01):**
- **D47 (أ):** المشروع في `Frontend/sadat-erp/`.
- **D48 (ج):** الترجمة بـ `@angular/localize`. فيه build لكل لغة، وتغيير اللغة بيعمل reload، وده بيغيّر نص شاشة 3.
- **D49 (أ):** مكونات بتاعتنا، ومعاها Angular CDK.

**اللي اتعمل:**
1. **المشروع** (commit `1e25bdc`):
   - Angular 22.3، وstandalone، وzoneless، وstrict، وSCSS، وVitest، وnpm.
   - الـ prefix بقى `sr`، والـ components الجديدة OnPush من الـ default.
   - `@angular/localize`:
     - العربي هو الـ source، والإنجليزي في `src/locale/messages.en.xlf`.
     - الـ build بيطلّع `dist/sadat-erp/browser/ar` بـ `lang="ar" dir="rtl"` و`base /ar/`، و`.../en` بـ `lang="en" dir="ltr"`.
     - أي ترجمة ناقصة بتوقف الـ build (`i18nMissingTranslation: error`). اتجرب واشتغل.
   - `@angular/cdk`.
   - الخطوط `@fontsource` (IBM Plex Sans Arabic و Plex Mono).
   - `angular-eslint`، وفيه: ممنوع `any`، وOnPush إجباري، وsignals.
2. **الـ tokens** (commit `f5e2b74`):
   - `src/styles/_tokens.scss`، وفيه متغيرات بالمعنى (`--sr-text`، `--sr-surface`، `--sr-ok-bg`…) تحت `[data-theme="dark"]` و`[data-theme="light"]`.
     - الغامق من `sr-tokens.css`.
     - الفاتح من `DashboardLight`.
     - في الفاتح، 3 حاجات مش في الـ mockup فاستنتجتها من نفس الألوان: لون chip «مؤكدة»، ولون chip «ملغاة»، ولون النص الباهت.
   - `_base.scss`: الـ reset، والـ typography، والـ focus ring (دهبي في الغامق، وأزرق في الفاتح زي الـ mockup)، والـ logical properties، و`.mono` و`.num`.
3. **الـ services والـ pipes** (commit `ac4d9c5`):
   - `core/theme/theme.service.ts`، وفيه:
     - غامق (الـ default)، أو فاتح، أو حسب الجهاز (بيتغير مع الجهاز وقتها).
     - بيتحط على `<html data-theme>` قبل أول شاشة ما تظهر.
   - `core/i18n/language.service.ts`، وفيه:
     - اللغة من الـ build، وقيمة `Accept-Language` اللي الـ interceptor هيبعتها في FE-S2.
     - `switchTo` بتنقل لنفس الصفحة في الـ build التاني.
     - الأرقام: هندي أو لاتيني، والإنجليزي دايمًا لاتيني.
   - `core/storage/preference-store.ts`: بيخزن التفضيلات في `localStorage` لحد M1، ومش بيقع لو التخزين مقفول.
   - `shared/pipes/format.pipes.ts`: `srNumber` و`srMoney` و`srDate`، بتوقيت القاهرة، وبيستعملوا `Intl` من غير مكتبات.
   - 18 unit test.
4. **صفحة التأكيد** (commit `fa9ed49`):
   - `features/dev/tokens-page`، والـ route بتاعها `/dev/tokens`. موجودة في الـ development بس.
   - فيها 27 نص بـ `i18n` id، والترجمة الإنجليزي ليهم كلهم.
   - اتصورت بـ Chrome headless في 5 حالات: عربي غامق، وعربي فاتح، وعربي فاتح بأرقام لاتيني، وإنجليزي غامق، وإنجليزي فاتح.
   - اتأكدت إن `lang` و`dir` و`data-theme` والخط كلهم صح، وإن مفيش أي scroll بالعرض.

**مش فيها:**
- الـ shell، والـ interceptors، والـ routing الحقيقي: دي FE-S2.
- مكونات `sr-*`: دي FE-S3.
- الجدول والتصدير والاستيراد: دي FE-S4.

**إزاي بلال يتأكد** (من `Frontend/sadat-erp`):
1. `npm ci`، وبعدين:
   - `npm run build`: لازم يطلع النسختين من غير errors.
   - `npm test`: لازم 18 من 18.
   - `npm run lint`: لازم نضيف.
2. شغّل `npx ng serve --port 4210`، وافتح `http://localhost:4210/dev/tokens`. جرّب الثيمات والأرقام، وقارنها بـ `Docs/design/preview/DesignSystem.html`.
   - البورت 4200 مستعمل عندك من حاجة تانية، علشان كده استعملت 4210.
3. الإنجليزي: شغّل `npx ng serve --configuration=en --port 4201`، وافتح `http://localhost:4201/dev/tokens`.
   - في الـ development كل لغة بتشتغل على server لوحدها. علشان كده زرار التبديل بيشتغل صح في الـ production build بس (`/ar/` ↔ `/en/`).

**التأكيد:** بلال أكّد يوم 2026-12-02. الـ build للنسختين (ar وen) نجح، والـ tests 18 من 18، والـ lint نضيف.

### FE-S2 — الـ shell (الدخول، والـ Sidebar، والـ Topbar، والـ API) · خلص · 2026-12-02

**الـ business:**
- ده الإطار اللي كل شاشة هتتعرض جواه. مثال: محمد (محاسب مبيعات) بيفتح السيستم، فبتظهرله شاشة الدخول (شاشة 1).
- بيكتب اسمه أو الموبايل وكلمة السر، ويعلّم على «افتكرني»، ويدخل على «الرئيسية».
- على اليمين الـ Sidebar بالمجموعات اللي ليه صلاحية فيها. وفوق: «مستني موافقتك» بالعدد، والجرس بالعدد، والثيم، واللغة.
- الـ access token عمره 5 دقايق. لما يخلص، بيتجدد لوحده من غير ما محمد يحس.

**خلص:** بلال أكّد يوم 2026-12-02. الـ build للنسختين نجح، والـ tests 49 من 49، والـ lint نضيف، والباك 139 من 139.

**الوضع قبلها:** الفرونت كان فيه `/dev/tokens` بس. الباك اتستعمل زي ما هو: `POST /api/auth/login|refresh|logout`، و`GET /api/approvals/summary`، و`GET /api/notifications/unread-count`. مفيش تعديل في الباك.

**القرارات (2026-12-02):**
- **D50:** تخزين الـ tokens.
  - **(أ) دلوقتي:** الـ access token في الذاكرة بس. الـ refresh token في `localStorage` لو «افتكرني» متعلّم، وإلا في `sessionStorage`.
  - **(ب) في M1:** الـ refresh token يتحول لـ HttpOnly cookie بيحطها الـ API، والفرونت يبطل يخزنه. اتكتبت كملاحظة على `M1-S3`.
- **D51 (أ):** كل عنصر في الـ Sidebar ليه `permission` اختياري. لو فاضي، بيظهر للكل لحد ما موديوله يعمل الكود. السيرفر لسه بيمنع.
- **D52 (أ):** شاشة الدخول الحقيقية دلوقتي على الـ API الحالي.

**اللي اتعمل** (كل المسارات تحت `Frontend/sadat-erp/`):
1. **الـ API** (commit `f171d2f`):
   - `src/app/core/api/`: `ApiClient` بيرجّع الـ `data`، و`ApiError` (الرسالة، و`code`، و`traceId`، وأخطاء الـ fields، و`offline`).
   - `apiInterceptor`: بيبعت `Accept-Language`، وبيحوّل أي فشل لـ `ApiError`، حتى لو الـ body كان Blob (التصدير والطباعة)، أو صفحة مش JSON.
   - `proxy.conf.json`: الـ `/api` بيروح لـ `http://localhost:5036` في الـ development.
2. **الـ session** (commit `04b61a4`):
   - `src/app/core/auth/`: `TokenStore` (D50 أ)، و`AuthService` (اليوزر، والصلاحيات، والدخول، والخروج، ورجوع الـ session بعد الـ reload).
   - `authInterceptor`: بيحط الـ token. ولو رجع 401، بيعمل تجديد واحد بس لكل الـ calls اللي مستنية، وبعدين يعيدها. لو السيرفر رفض التجديد، بيرجّع اليوزر لشاشة الدخول ومعاه الصفحة اللي كان فيها. لو السيرفر مردّش، الـ session بتفضل.
   - الـ guards: `authGuard` (ومعاه تغيير كلمة السر، D17)، و`permissionGuard`، و`guestGuard`.
   - `safeReturnUrl`: الرجوع بعد الدخول لصفحات من جوه السيستم بس.
3. **شاشة الدخول** (commit `e576d7f`):
   - `src/app/features/auth/login-page`: شاشة 1 زي `Main.dc.html`، وفيها اللغة والثيم، و«افتكرني»، وإظهار كلمة السر، وتنبيه Caps Lock، ورسالة السيرفر مع الـ `traceId`.
   - «نسيت كلمة المرور؟» بتعرض «كلّم مسؤول النظام» لحد M1.
   - `change-password-page`: صفحة مؤقتة لحد M1.
   - `public/logo.svg`.
4. **الـ Shell** (commit `4f10d7d`):
   - `src/app/layout/nav/nav-items.ts`: 11 مجموعة، و53 عنصر، والرئيسية، من `Sidebar.dc.html`.
     - 3 بس ليهم كود صلاحية موجود: `HR.Employees.View`، و`GeneralSettings.Coupons.View`، و`GeneralSettings.Governorates.View`.
   - `sidebar/`: بيفلتر بالصلاحية، والمجموعة الحالية بتفتح لوحدها، وبيتصغّر لأيقونات، واسم اليوزر والخروج ثابتين تحت.
   - `topbar/`: العددين من الـ API وبيتحدّثوا مع كل تنقل، والبحث disabled لحد M14، والرسايل مخفية لحد M13.
   - `shell/`: drawer تحت 1024px، بيتقفل بـ Esc، أو بالضغط برّه، أو باختيار عنصر.
   - tokens جديدة للـ Sidebar والـ Topbar في `src/styles/_tokens.scss`.
5. **الـ routing** (commit `19d9da9`):
   - route لكل عنصر، بيعرض «الشاشة دي لسه بتتبني» باسمه، و`/approvals` و`/notifications`.
   - صفحة «ممنوع» بتقول اسم الصفحة، وصفحة 404.
   - عنوان التاب: «اسم الصفحة — Sadat Searm».
- كل النصوص الجديدة ليها ترجمة إنجليزي، والـ tests بقت 49.

**اتجرب على الباك الحقيقي** (Chrome headless، بالأدمن بتاع الـ seed):
- الدخول الغلط بيظهر رسالة السيرفر والـ `traceId`، والدخول الصح بيوديك للرئيسية.
- الـ reload بيرجّع الـ session. والـ access token مش متخزن في أي storage.
- الغامق والفاتح، والعربي والإنجليزي، و1440px و390px، من غير scroll بالعرض.

**لقيت في الباك (هيتصلح في M1):** رسايل فشل الدخول والتجديد في `AuthenticationService` نصوص ثابتة مش keys. علشان كده الـ `code` بيرجع هو النص نفسه، والرسالة مبتتترجمش.

**مش فيها:** أرقام مجموعات الـ Sidebar (مع كل موديول)، والإشعارات اللحظية بـ SignalR (M13-S5)، وطلب الصلاحية من صفحة «ممنوع» (M1)، ومكونات `sr-*` (FE-S3).

**إزاي بلال يتأكد** (من `Frontend/sadat-erp`):
1. `npm ci`، وبعدين:
   - `npm run build`: لازم يطلع النسختين من غير errors.
   - `npm test`: لازم 49 من 49.
   - `npm run lint`: لازم نضيف.
2. شغّل الـ API (`dotnet run --launch-profile http` في `AlSadat-Seram.Api`، على 5036). وبعدها `npx ng serve --port 4210`، وافتح `http://localhost:4210`.
   - هيوديك لشاشة الدخول. ادخل بأي يوزر من الـ seed.
   - افتح أي عنصر من الـ Sidebar، وجرّب التصغير، والثيم، وصغّر الشاشة لحد ما يبقى drawer.
   - اكتب عنوان مش موجود (زي `/xyz`)، المفروض تظهر 404.
3. الإنجليزي: `npx ng serve --configuration=en --port 4201`، وافتح `http://localhost:4201`.

### FE-S3 — مكونات الـ UI الأساسية · خلص · 2026-12-02

**خلص:** بلال أكّد يوم 2026-12-02. الـ build للنسختين نجح من غير warnings، والـ tests 76 من 76، والـ lint نضيف، والباك 139 من 139.

**الـ business:**
- اليوزر مش هيشوف شاشة جديدة. دي «القطع الجاهزة» اللي الـ 78 شاشة هتتبني منها: الزرار، والـ chip، والكارت، والـ KPI، والخانة، والرسالة، والـ drawer، والـ modal، والـ toast، والحالات الأربعة.
- كل قطعة بتتعمل مرة واحدة، وجواها قواعد التصميم: الدهبي للإجراء الرئيسي بس، والبرتقالي يعني «مستني»، والتيل يعني نقاط، والزرار المقفول بيقول السبب، والغلط مكتوب تحت الخانة.
- مثال: محمد فتح «فواتير البيع» والسيرفر وقع، فبيشوف «مقدرناش نجيب فواتير البيع» وزرار «حاول تاني» والكود `ERR-503 · 11:42:07` (شاشة 14 `States`).

**الوضع قبلها:**
- مفيش `shared/ui`. كل صفحة كاتبة الـ CSS بتاعها: `features/auth/login-page.scss` (أكبر من الـ budget بـ 1.56 kB)، و`features/status/status-page.ts`، و`features/placeholder/coming-soon-page.ts`.

**القرارات (2026-12-02):**
- **D53 (ب):** الـ drawer والـ modal بيتفتحوا من service فوق CDK `Dialog`. كل drawer أو modal بيبقى component لوحده، والشاشة بتبعتله الداتا وتستنى النتيجة. ومعاهم `ConfirmService` جاهز لسؤال «متأكد؟».
- **D54 (أ):** `ToastService` و`sr-toasts` في الـ session دي، ومكانه واحد في الـ shell.
- **D55 (أ):** `sr-field` بياخد `error` كنص من الشاشة، ومبيعتمدش على مكتبة فورمز. طريقة الفورمز بتتقرر مع أول فورم حقيقي (M1، المستخدمين).
- **D56 (أ):** `seg` و`tabs` و`switch` اتعملوا هنا كمان (موجودين في 13 و5 و2 شاشة).

**اللي اتعمل** (كل المسارات تحت `Frontend/sadat-erp/src/`):
1. **الزراير والعرض** (commit `7241e71`):
   - `app/shared/ui/button/`: `button[srButton]` و`a[srButton]` على الزرار الحقيقي.
     - الأنواع: `primary` و`secondary` و`danger` و`ghost` و`text`. والأحجام: `sm` و`md` و`lg`، و`block`.
     - `loading`: بيظهر spinner، والضغط التاني بيتمنع.
     - `disabledReason`: الزرار بيفضل يتوصله بالكيبورد (`aria-disabled`)، والضغط بيتمنع، والسبب بيتكتب جنبه ومربوط بـ `aria-describedby` (القاعدة 5).
   - `sr-chip` (7 ألوان)، و`sr-card` (`heading`، و`highlight`، و`flush`، ومكان للإجراءات `[srCardActions]`)، و`sr-kpi` (ولينك اختياري)، و`.sr-kpis` للصف، و`sr-note` (5 ألوان وأيقونة لكل لون).
2. **الخانات** (commit `7f49e07`):
   - `sr-field`: العنوان فوق، والنجمة الحمرا، والـ hint، والغلط تحت، وكلهم مربوطين بالـ aria. وفيه مكان لزرار جنب العنوان `[srFieldAction]` (زي «نسيت كلمة المرور؟»).
   - `srInput` على `input` و`select` و`textarea`: `ltr` للأكواد والموبايل، و`invalid` لخانة من غير field، و`readonly` بإطار منقّط.
   - `sr-seg` (radio group)، و`sr-tabs` (tablist، ومعاه `tabId` و`panelId` للشاشة)، و`sr-switch` (ومعاه `locked` لحاجة مينفعش تتقفل، زي طلبات الموافقة D44). الأسهم بتمشي صح في العربي.
3. **الـ drawer والـ modal والـ toast** (commit `ec02822`):
   - `DrawerService.open(Component, { data })`: لوحة 460px من الجنب الشمال في العربي (اليمين في الإنجليزي)، وبعرض الشاشة على الموبايل.
   - `ModalService.open(...)`: شباك 500px في النص.
   - الاتنين: Esc والضغط برّه بيقفلوا (إلا لو `dismissible: false`)، والـ focus بيفضل جوه ويرجع للزرار اللي فتح، والصفحة مبتعملش scroll، والعنوان هو اسم الـ dialog لقارئ الشاشة.
   - `sr-dialog-header` و`sr-dialog-body` و`sr-dialog-footer`.
   - `ConfirmService.ask(...)` بيرجّع `true` أو `false`، و`askReason(...)` بيرجّع السبب أو `null`. بيعرض النتيجة سطر سطر (القاعدة 4)، و«رجوع» عليه الـ focus الأول.
   - `ToastService.success/error(...)` و`sr-toasts` في `layout/shell/shell.html`: بيفضل 4 ثواني، وبيستنى لو الماوس أو الكيبورد عليه، و3 بالكتير.
4. **الحالات** (commit `2505b12`):
   - `sr-skeleton`: خطوط أو بلوك بيلمع، والحركة بتقف مع `prefers-reduced-motion`، وبيقول «بيحمّل…» لقارئ الشاشة.
   - `sr-state`: `empty` و`done` و`error` و`forbidden` و`notFound`، كل واحدة بأيقونة ولون.
     - `error` بياخد `ApiError`. لو السيرفر مردّش بيقول إن البيانات سليمة، وبيعرض `ERR-<status> · الوقت` (أو `ERR-OFFLINE`) والـ `traceId`، و«حاول تاني» بيطلع `retry`.
   - صفحة «ممنوع» و404 و«لسه بتتبني» بقت على `sr-state`.
   - شاشة الدخول بقت على `srButton` و`sr-field` و`sr-note`، والـ CSS بتاعها نزل تحت الـ budget (الـ warning راح).
   - `.sr-toggle-group` في `styles/_controls.scss` لزراير بتشتغل على طول (اللغة والثيم في شاشة الدخول).
5. **صفحة التجربة** (commit `71964a7`، والـ tracker `af81496`):
   - `app/features/dev/components-page` على `/dev/components`، في الـ development بس.
   - فيها كل مكون بكل أشكاله، وزراير بتفتح drawer وmodal و«متأكد؟» وtoast. نصوص الأمثلة مش مترجمة لأنها داتا تجربة.
- الـ tokens الجديدة للثيمين في `styles/_tokens.scss`: `--sr-btn-*`، و`--sr-note-*-text`، و`--sr-input-*`، و`--sr-switch-*`، و`--sr-drawer-*`، و`--sr-modal-*`، و`--sr-toast-*`. ألوان الفاتح متاخدة من نفس الألوان، لأن الـ mockups مفيهاش.
- `styles/_controls.scss` (`.sr-inp`) و`styles/_dialogs.scss` (إطار الـ drawer والـ modal).
- كل النصوص الجديدة ليها ترجمة إنجليزي، والـ tests بقت 76 (كانت 49).

**اتجرب** (Chrome headless):
- `/dev/components` عربي غامق، وعربي فاتح، وإنجليزي غامق، و390px: من غير scroll بالعرض.
- الـ drawer اتفتح من الشمال في العربي ومن اليمين في الإنجليزي، والـ focus راح لأول خانة، وEsc قفله.
- «متأكد؟»: الـ focus على «رجوع». و«متأكد مع السبب» من غير سبب بيقول «اكتب السبب الأول».
- شاشة الدخول: عربي غامق بالأخطاء تحت الخانات، وإنجليزي فاتح.

**مش فيها:** `sr-table`، والفلاتر، والـ pagination، والتصدير، والاستيراد (FE-S4). و«اطلب الصلاحية» في صفحة ممنوع (M1).

**إزاي بلال يتأكد** (من `Frontend/sadat-erp`):
1. `npm ci`، وبعدين:
   - `npm run build`: لازم يطلع النسختين من غير errors ولا warnings.
   - `npm test`: لازم 76 من 76.
   - `npm run lint`: لازم نضيف.
2. شغّل `npx ng serve --port 4210`، وافتح `http://localhost:4210/dev/components`:
   - جرّب الثيمات من فوق، واضغط «افتح drawer» و«افتح modal» و«متأكد؟» و«toast نجاح».
   - جرّب Esc، والضغط برّه، والتنقل بالـ Tab جوه الـ drawer.
   - قارنها بـ `Docs/design/screenshots/DesignSystem.png` و`States.png` و`Products.png` و`Users.png`.
3. افتح `http://localhost:4210/login` واضغط «دخول» والخانات فاضية: الأخطاء لازم تظهر تحت الخانتين.
4. الإنجليزي: `npx ng serve --configuration=en --port 4201`، وافتح `http://localhost:4201/dev/components`.
   - لو ظهرلك error «Failed to resolve import ./chunk-…»، اقفل الـ server وشغّله تاني. ده cache قديم من Vite.

### FE-S4 — الجدول والتصدير والاستيراد · خلص · 2026-12-04

**خلص:** بلال أكّد يوم 2026-12-04. الـ build للنسختين نجح من غير warnings، والفرونت 107 من 107، والـ lint نضيف، والباك 171 من 171.

**الـ business:**
- **الجدول:** كل قايمة في السيستم (فواتير البيع والشراء، العملاء، الموردين، المنتجات، المصروفات، المستخدمين…) فيها نفس الحاجات (القاعدة 8): صف فلاتر، وهيدر ثابت، والعدد تحت «١–٢٥ من ١٤٢»، وscroll بالعرض على الموبايل، وحالات التحميل والفاضي والغلط.
- **التصدير (شاشة 65):** «تصدير Excel / PDF» من أي جدول: الشكل، وإيه اللي يتصدّر (الصفحة الحالية / كل النتايج بالفلاتر / المحددين)، والأعمدة.
- **الاستيراد (شاشة 74):** مثال: «عملاء-الغربية.xlsx» فيه 120 صف. السيستم بيقول 114 سليم و6 فيهم أخطاء، والغلط بيظهر تحت الخانة نفسها («الرقم ناقص — لازم 11 رقم»). وفيه «حمّل ملف الأخطاء» و«ارفع ملف متصلّح» و«ضيف الـ 114 السليمين».

**الوضع قبلها:**
- الفرونت: مفيش جدول، و`ApiClient` مفيهوش تحميل ملفات.
- الباك: `IExportService` و`HandleFile` جاهزين من غير ولا endpoint. الاستيراد مكانش فيه حاجة غير `IExcelReaderService` القديم (EPPlus، هيتشال في M9).

**القرارات (2026-12-02):**
- **D57 (أ):** `sr-table` بياخد لستة أعمدة (key، والعنوان، والنوع: نص / كود / رقم / فلوس / تاريخ) + `srCell` templates للخانات الخاصة.
- **D58 (أ):** الفلاتر والصفحة وحجم الصفحة في الـ query string عن طريق `ListQuery`.
- **D59 (أ):** نافذة التصدير: Excel أو PDF، والصفحة / كل النتايج / المحددين، واختيار الأعمدة، من غير PNG. أكتر من 5000 صف: الزرار مقفول ومكتوب السبب لحد F14.
- **D60 (ب):** شاشة مراجعة الاستيراد والـ engine في الباك الاتنين في FE-S4.
- **D61 (أ):** مفيش حاجة بتتخزن بين المراجعة والتأكيد. المتصفح بيبعت نفس الملف تاني، والسيرفر بيقراه ويراجعه تاني.
- **D62 (أ):** الصفوف السليمة بتتضاف في transaction واحدة (يا كلها يا ولا واحد). والصفوف اللي فيها غلط وقت التأكيد بترجع في `skipped`.
- اتقرر من غير سؤال (صغيرين): 25 صف في الصفحة (و50 و100)؛ مفيش ترتيب بالضغط على العمود لحد ما شاشة تحتاجه؛ xlsx بس، 10 ميجا و5000 صف بالكتير؛ العمود بيتعرف بعنوانه بالعربي أو الإنجليزي.

**اللي اتعمل — الفرونت** (تحت `Frontend/sadat-erp/src/`):
- `app/shared/ui/table/`: `sr-table` (الأعمدة، والهيدر الثابت، والتعليم على الصفوف، والإجمالي، والتحميل/الفاضي/الغلط)، و`sr-pager` («١–٢٥ من ١٤٢» و25/50/100)، و`srCell`/`[srTableHead]`/`[srTableNote]`. والـ CSS في `styles/_table.scss`.
- `app/shared/ui/filters/filters.ts`: `sr-filter-bar` و`sr-search` (بيستنى 300ms أو Enter) و`sr-filter-select` و`sr-filter-toggle`.
- `app/shared/list/list-query.ts`: `createListQuery` بيقرا الفلاتر والصفحة من اللينك وبيجيب `PagedResult<T>`.
- `core/api/api-client.ts`: `download()` بياخد اسم الملف من السيرفر، و`saveFile()`.
- `app/shared/export/`: `ExportDialog` و`sr-export-button`.
- `app/shared/import/`: `import.models.ts` (العقد مع الباك)، و`sr-import-upload`، و`sr-import-review`. ومعاهم `sr-stepper` و`tone` في `sr-kpi`.
- `app/features/dev/lists-page.*` على `/dev/lists`: صفحة تجربة بداتا الـ mockup. و41 جملة إنجليزي في `locale/messages.en.xlf`.

**اللي اتعمل — الباك** (تحت `BACKEND`):
- `Application/DTOs/Import/ImportDtos.cs`: `ImportPreviewDto` و`ImportRowDto` و`ImportCellErrorDto` و`ImportResultDto` (نفس شكل الفرونت بالظبط)، و`ImportLimits`.
- `Application/Common/Import/`: `ImportRowContext` (الصف وأخطاؤه، و`Integer`/`Decimal` بيقروا «١٥» و«١٬٢٠٠» و«٢٫٥»، و`Text(column, max)`)، و`ImportRows.MarkDuplicates` («متكرر في الملف (زي صف 2)»)، و`ImportErrorCodes`.
- `Application/Services.contract/Import/`:
  - `IImportDefinition<TRow>`: كل موديول بيكتب واحد. فيه الأعمدة، و`Parse` للصف الواحد، و`CheckAsync` للمقارنة بالداتابيز مرة واحدة لكل الصفوف، و`SaveAsync`.
  - `IImportService`: `PreviewAsync` و`ImportAsync` و`ErrorsFileAsync` و`Template`.
- `Infrastructure/Services/ImportServices/`:
  - `ExcelImportReader`: بيدوّر على صف العناوين في أول 10 صفوف، علشان ملف فوقه عنوان (زي ملف التصدير) يتقري برضه. بيقبل العنوان بالعربي أو الإنجليزي، ومش فارق معاه الـ «*» ولا المسافات.
  - `ExcelImportWriter`: النموذج، وملف الأخطاء (الصفوف الغلط بس + عمود «الأخطاء»، والخانات الغلط ملونة).
  - `ImportService`: الـ transaction الواحدة عن طريق `IUnitOfWork`، ولو فيه transaction مفتوحة بيدخل فيها.
- `ILocalizationService.AllTexts`: نص المفتاح بكل اللغات (علشان العناوين).
- `Result.MessageArgs` و`FailureKey(key, status, args)`: رسالة فيها قيم، زي «الملف ناقصه أعمدة: الموبايل». و`BaseApiController` بيحطهم في الرسالة.
- 13 مفتاح `Import.*` في `LocalizationResources` (عربي وإنجليزي)، و`IImportService` اتسجل في `Program.cs`.
- مشروع الـ tests بقى بيشاور على `Infrastructure`، و`Tests/Application.UnitTests/Import/` فيه 31 test.

**الـ commits:** `28124a7` (المخطط)، `a20705a`، `6df21f9`، `fb214e2`، `e423eb8`، `450cfc3`، `4320e59`، `5951430` و`00ccccc` (الـ docs).

**اتجرب:**
- الفرونت: الـ build للنسختين نجح من غير warnings، والـ tests 107 من 107، والـ lint نضيف. واتصورت بـ Chrome headless (غامق وفاتح، و390px، ونافذة التصدير، ومراجعة الاستيراد).
- الباك: الـ build نجح من غير warnings جديدة، والـ tests 171 من 171.

**مش فيها:**
- مفيش endpoint استيراد أو تصدير حقيقي. كل موديول بيضيف بتاعه، زي `POST customers/import/preview`.
- ربط الفرونت بالـ endpoints دي بيتعمل مع أول موديول.
- فلتر «الفترة» بييجي مع أول شاشة فيها تواريخ.
- زراير الإجراءات في `/dev/lists` («تأكيد»، «اطبع A4»…) شكل بس، ومقصود إنها كده (بلال اختار b يوم 2026-12-03). التأكيد الحقيقي بييجي مع موديول فواتير البيع.

**إزاي بلال يتأكد:**
1. الباك: من `BACKEND` شغّل `dotnet build AlSadat-Seram.slnx` و`dotnet test AlSadat-Seram.slnx`. المفروض 171 من 171.
2. الفرونت: من `Frontend/sadat-erp` شغّل `npm run build` و`npx ng test --watch=false` (107 من 107) و`npm run lint`.
3. شغّل `npx ng serve --port 4210` وافتح `http://localhost:4210/dev/lists`:
   - دوّر بـ `INV-104`، واختار «الحالة: مؤكدة»، وروح الصفحة اللي بعدها. اللينك نفسه هيتغير.
   - علّم على فاتورتين، ودوس «تصدير Excel / PDF». النافذة هتقول «صدّر Excel (٢)». التصدير نفسه هيطلع غلط جوه النافذة لأن مفيش endpoint، وده متوقع.
   - تحت: «افتح ملف تجربة»، وبعدين «ضيف الـ ١١٤ السليمين».

### M1-S1 — تفصيص وعقد الهوية والصلاحيات · خلص · 2026-12-04

**خلص:** بلال وافق على العقد كله يوم 2026-12-04، ومعاه نقط القسم 4 زي ما هي (الـ refresh للتطبيقات في الـ body، والـ access token 15 دقيقة، ونسيت كلمة المرور 5 كل 15 دقيقة لكل IP، والفئات اللي في الـ seed فاضية، والأسماء والنصوص).

**اتكتب** (ورق بس، مفيش كود ولا migration): `Docs/docs/contracts/M1.md` — §1 الجداول والكتالوج، §2 الـ endpoints، §3 الأخطاء والرسايل والإشعارات والسجل، §4 نقط المراجعة. commits: `9f1df88`، `295025d`، `f1bfb48`، والأخير بتاع §3.

**الـ business:** شاشات الدخول (1)، ونسيت كلمة المرور (2)، وملفي وتفضيلاتي (7)، والمستخدمين (10)، وصلاحيات مستخدم (11)، وفئات الصلاحيات (12، 13)، و«ماعندكش صلاحية» (14). مثال: محمد فئته «محاسب مبيعات» (34 صلاحية) واتضافله «فواتير الشراء · عرض» لوحده، فالإجمالي 35 وبيوصله إشعار. ويوسف ساب الشغل، فالمسؤول بيوقف حسابه بسبب، فبيطلع من كل الأجهزة فورًا.

**الوضع الحالي (قريته 2026-12-04):**
- شغال وهنبني عليه: الدخول بالموبايل/الاسم/الإيميل، والقفل بعد 5 محاولات، والـ refresh tokens بالـ families، و`AuthAuditLogs`، و`UserSessionService.AdminRevokeSessionsAsync`، والكتالوج في الكود (`PermissionCatalog`، موديولين بس)، و`NotificationMutes` من F8.
- ناقص أو غلط: مفيش نوع مستخدم؛ السوبر أدمن = role `Admin`؛ الصلاحيات كلها في الـ JWT والـ handler بيقرا منه (D3 لسه)، ومفيش `HybridCache`/Redis؛ مفيش فئات ولا استثناءات، و`AssignPermissionsAsync` للموظفين بس وبيغيّر الـ stamp (عكس D3)؛ `LogoutAllAsync` مش بيغيّر الـ stamp؛ `LogoutAsync` مش بيتأكد إن الـ token بتاع نفس المستخدم؛ رسايل الدخول نصوص ثابتة؛ الإيقاف = `IsDeleted` من غير سبب ولا قفل جلسات؛ `must_change_password` claim مؤقت؛ مفيش نسيت كلمة المرور ولا كلمة سر مؤقتة ولا طلب صلاحية ولا تفضيلات ولا `/me/badges`؛ `ProfileController` مش على `HandleResult`.
- لقيت كمان: 195 `[Authorize(Roles=…)]` في 30 controller، منهم 18 على `Roles="HROrAccountant"`، وده role مش موجود (ولا `PayrollManager`)، فالـ endpoints دي مقفولة على الكل (`PayrollController`، `CollectionRepresentiveRateController`، `CoponCollectionRepresentiveRateController`).

**التعديلات المخططة (العقد):**
- `AspNetUsers`: `UserType`، `Status` + سبب الإيقاف ومين وإمتى، `IsSuperAdmin`، `MustChangePassword` (بدل الـ claim)، `PermissionCategoryId`، `LastLoginAt`.
- `PermissionScreens` جديد؛ `Permissions` بيزيد عليه `ScreenId` و`Action` (8 أفعال) و`IsSensitive`.
- `PermissionCategories` + `CategoryPermissions`؛ `UserPermissionOverrides` بدل `UserPermissions`؛ `UserPreferences` (و`PreferredLanguage` بيتنقل له).
- نوعين موافقات: `PermissionRequest` و`PasswordReset`.
- الـ roles بتتحول لفئات seed، والـ `Admin` بيبقى `IsSuperAdmin`.
- endpoints: `api/auth/*` (+ `forgot-password`)، `api/me/*` (البيانات، كلمة السر، التفضيلات، الصلاحيات، الـ badges)، `api/users/*`، `api/permission-catalog`، `api/permission-categories/*` (+ `preview`)، `api/permission-requests`. وبيتمسح `PermissionController` و`ProfileController` و`AuthController.RevokeSessions`.
- تعارض اتحل: الـ PLAN (M1 بند 4) بيقول تغيير الفئة يغيّر الـ stamp؛ D3 بيقول يمسح الـ cache بس من غير خروج، فماشيين على D3.

**القرارات (2026-12-04):**
- **D63 (ج):** الـ roles بتتشال خالص في M1 من غير policies مؤقتة. الـ endpoints القديمة اللي عليها `[Authorize(Roles=…)]` بتبقى للسوبر أدمن بس (handler بيعدّي `super_admin` على `RolesAuthorizationRequirement`) لحد ما موديولها يعيد كتابتها. الـ `Admin` بيبقى `IsSuperAdmin`.
- **D64 (أ):** أكواد M1 تحت موديول جديد «الإدارة» (`Admin`): `Admin.Users` (عرض، تعديل، حذف ▲، تصدير)، و`Admin.UserPermissions` (عرض، تعديل ▲)، و`Admin.PermissionCategories` (عرض، إضافة، تعديل ▲، حذف ▲)، و`Admin.PermissionRequests` (موافقة ▲)، و`Admin.PasswordResets` (موافقة ▲) — 12 كود. `HR.Employees.AssignPermissions` و`HR.Employees.RevokeSessions` بيتمسحوا (استثناء واحد قبل الـ production).
- **D65 (أ):** محدش يعدّل صلاحياته أو فئته غير السوبر أدمن؛ ومتقدرش تدّي صلاحية مش عندك، ولا تعدّل فئة فيها صلاحية مش عندك.
- **D66 (أ):** كلمة السر المؤقتة بتتعمل وبتظهر مرة واحدة من `POST /api/users/{id}/temporary-password` بس، وبتقفل طلب `PasswordReset` المعلّق في نفس الـ transaction. كارت الطلب في المركز مفيهوش زرار موافقة، فيه لينك لصفحة المستخدم.
- **D67 (أ):** «+ مستخدم جديد» بيختار النوع ويروح لفورم موديوله؛ النوع اللي موديوله لسه ماجاش بيبان disabled بالسبب. مفيش endpoint إضافة في M1.
- **D68 (أ):** Redis اختياري: من غير `ConnectionStrings:redis` الـ `HybridCache` بيبقى في الذاكرة بس؛ في Azure بيتحط Redis.

**الأجزاء:** (1) الـ section ده + الـ tracker + القرارات؛ (2) العقد: الجداول والكتالوج؛ (3) العقد: الـ endpoints؛ (4) العقد: الأخطاء والـ keys والإشعارات، وبعدها مراجعة بلال.

**تتأكد إزاي:** افتح `Docs/docs/contracts/M1.md` وراجع القسم 4 (5 نقط)، وجدول الكتالوج (1.3)، والنصوص (3.1). مفيش build ولا test هنا لأن مفيش كود اتغير.

### M1-S2 — المستخدم وكتالوج الصلاحيات وشيل الـ roles · خلص · 2026-12-04

**الـ business:** الأساس اللي شاشات المستخدمين (10) وصلاحيات مستخدم (11) والفئات (12، 13) هتتبني عليه. كل حساب بيبقى ليه نوع (موظف، مندوب، عميل، سبّاك) وحالة وفئة و«آخر دخول». والصلاحيات بقت مصفوفة: الصفوف شاشات والأعمدة 8 أفعال، والخانة اللي ملهاش سطر = «مالهاش معنى للشاشة دي». مثال: «المستخدمين · حذف ▲» = إيقاف حساب وإنهاء جلساته.

**الوضع قبلها:** `ApplicationUser` من غير نوع ولا حالة ولا سوبر أدمن (السوبر أدمن = role `Admin`). `Permission` فيه `Name`/`Description`/`ModuleId` من غير شاشة ولا فعل. فيه 15 كود، منهم `HR.Employees.AssignPermissions` و`RevokeSessions`. «لازم تغيّر كلمة السر» claim في `AspNetUserClaims`. و`Hr` في الـ seed متسجل بـ `NormalizedUserName = "H.R"`.

**القرارات:** D69 (ج) الفئات وشيل الـ roles كله هنا زي العقد §1.7. D70 (أ) الـ 4 endpoints القديمة على `Admin.UserPermissions.View/Update` و`Admin.Users.Delete`. D71 الكتالوج ثابت على مستوى السيستم، فمفيش cascade في الداتابيز على الموديول/الشاشة/الصلاحية. D72 (أ) حقول الـ role بتتشال من فورم الموظف والمندوب، والجديد بياخد فئة نوعه. D73 (أ) رد الدخول فيه `isSuperAdmin` بدل `role`.

**الأجزاء:**
1. ✅ **الكتالوج + جداول الفئات + migration `M1PermissionMatrix`:**
   - `Domain/Enums/PermissionAction.cs`، `SeedPermissionCategory.cs` (الـ 7 فئات بأرقام ثابتة).
   - `Domain/Common/PermissionDefinition.cs` (`PermissionScreenDefinition`، `PermissionActionDefinition`، `ModulePermissions` بـ `NameAr`/`NameEn`/`Screens`)، و`AdminPermissions.cs` (12 كود)، و`EmployeePermissions.cs` و`GeneralSettingsPermissions.cs` على المصفوفة، و`PermissionCatalog.cs`.
   - entities: `PermissionScreen` (جديد)، `Permission` (`ScreenId`، `Action`، `IsSensitive`؛ اتشال `Name`/`Description`/`ModuleId`)، `Module` (`NameAr`/`NameEn`)، `PermissionCategory` و`CategoryPermission` (جداد). `AppDbContext.ConfigurePermissionCatalog`، و`DisableDatabaseCascades` مبقاش بيستثني غير `UserPermission`.
   - الـ migration: بتمسح الكودين القديمين وسطورهم، وبتعمل شاشة لكل كود موجود وبتحط له `ScreenId`/`Action` (فمفيش صلاحية متدية بتضيع)، وبتعمل الـ 7 فئات، و«موظف HR» فيها `HR.Employees.*`.
   - الـ seed: upsert للموديولات ثم الشاشات ثم الصلاحيات، وأي كود بيتعمل لأول مرة بيتضاف لـ `SeedCategories` بتوعه.
   - D70: `PermissionController` و`AuthController.RevokeSessions` على أكواد `Admin`؛ و`PermissionCatalogService` بقى بيقرا المصفوفة بـ projection واحدة.
   - tests: `Tests/Application.UnitTests/Common/PermissionCatalogTests.cs` (كل كود = الشاشة + الفعل، مفيش تكرار، الـ 12 كود والـ 6 الحساسين، الكودين القديمين اتشالوا).
2. ✅ **أعمدة المستخدم + شيل الـ roles (migration `M1UsersWithoutRoles`):**
   - `Domain/Enums/UserType.cs` (`UserType`، `UserStatus`، `LoginClient`)؛ `ApplicationUser`: `UserType`، `Status`، `SuspendedReason/At/By`، `IsSuperAdmin`، `MustChangePassword`، `PermissionCategoryId` (FK `NoAction`)، `LastLoginAt`، `LastLoginClient`، وindex `(UserType, Status)`. `PreferredLanguage` لسه موجود لحد M1-S4.
   - `AppDbContext` بقى `IdentityUserContext<ApplicationUser>` (من غير roles)، و`Program.cs` بقى `AddIdentityCore<ApplicationUser>().AddSignInManager()`.
   - الـ migration بالترتيب: الأعمدة، وبعدين `UserType` و`IsSuperAdmin` والفئة من الـ role بتاع كل واحد، والـ claim بقى `MustChangePassword` واتمسح، و`Hr` اتصلح (`H.R` ← `HR`)، وفي الآخر اتمسحت `AspNetRoles` و`AspNetUserRoles` و`AspNetRoleClaims`.
3. ✅ **الكود من غير roles:**
   - الـ token: مفيهوش `role`؛ `super_admin` من `IsSuperAdmin`، و`must_change_password` من العمود (`AuthenticationService.CreateAccessTokenAsync`، `JwtService`، `TokenGenerationRequest`). `AuthResponse` فيه `isSuperAdmin` بدل `role` (D73). الدخول بيكتب `LastLoginAt`/`LastLoginClient` (`LoginDto.client` اختياري، الافتراضي Web). الدخول والتجديد بيعتبروا `Status == Suspended` زي `IsDeleted`.
   - `SuperAdminRolesHandler` (جديد): أي `[Authorize(Roles=…)]` قديم بيعدّي السوبر أدمن بس (D63).
   - `EmployeeService` و`RepresentativeService`: مفيش `AddToRole`/`GetRoles`/`RoleManager`؛ الجديد بياخد `UserType` + فئة «موظف»/«مندوب» (D72)؛ «تعديل حساب سوبر أدمن للسوبر أدمن بس» بقى على `IsSuperAdmin`. `RoleName/RoleId/RolesName/RolesId` اتشالوا من `EmployeeDTo` و`RepresentativeDTo`.
   - `DistributorsAndMerchantsService`: العميل الجديد `UserType = Customer` + فئة «عميل» + `MustChangePassword = true` في نفس الـ insert (بدل role + claim).
   - `ProfileService.ChangePasswordAsync`: بيمسح `MustChangePassword` في نفس الحفظ بتاع كلمة السر. `UserPermissionService`: «موظف بس» بقى `UserType == Employee`. `NotificationPublisher`: أصحاب الصلاحية + `IsSuperAdmin`. `PayrollController`: شرط الـ role الميت اتشال.
   - اتمسحوا: `AppRoles`، `RoleAssignmentPolicy`، `ApplicationRole`، `RoleDTo`، والـ key `Auth.InitialPasswordSetupFailed`.
4. ✅ **الـ seed + الفرونت:** `DbInitializer`: مفيش `SeedRolesAsync`/`SeedUserRolesAsync`؛ الكتالوج بيتعمل قبل المستخدمين، و`b.basal` و`m.elweswemy` بقوا `IsSuperAdmin`، و`Hr`/`accountatnt`/`stockManager` على فئاتهم، و`NormalizedUserName` بتاع `Hr` اتصلح. الفرونت (`Frontend/sadat-erp/src/app/core/auth/auth.models.ts`): `isSuperAdmin` من الرد، و`role` و`superAdminRole` اتشالوا (و4 specs).
   - tests: `SuperAdminRolesHandlerTests` (جديد). الباك 184 ✓، والفرونت 107 ✓.

**مش هنا (اتنقل):** `[Audited]` على `ApplicationUser` بييجي في M1-S4 (اتكتب في العقد §3.3). الصلاحيات الفعّالة من الفئة (`Hr` لسه صلاحياته `[]` في الـ token) بتيجي في M1-S3 مع D3.

**تتأكد إزاي (الجزء 1):** شغّل الـ API (الـ migration بتتطبق لوحدها، D20)، وبعدين:
```sql
SELECT s.Code, p.Code, p.Action, p.IsSensitive FROM Permissions p JOIN PermissionScreens s ON s.Id = p.ScreenId ORDER BY s.Code, p.Action;
SELECT c.NameAr, COUNT(cp.PermissionId) FROM PermissionCategories c LEFT JOIN CategoryPermissions cp ON cp.CategoryId = c.Id GROUP BY c.NameAr;
```
المفروض 25 كود (12 منهم `Admin.*`، و6 عليهم ▲)، و7 فئات، و«موظف HR» فيها 4.

**تتأكد إزاي (الأجزاء 2–4):**
```sql
SELECT UserName, NormalizedUserName, UserType, Status, IsSuperAdmin, MustChangePassword, PermissionCategoryId, LastLoginAt FROM AspNetUsers;
SELECT name FROM sys.tables WHERE name LIKE 'AspNet%Role%';   -- فاضي
```
وبعدين `POST /api/Auth/login` بـ `{ "email": "Hr", "password": "<seed>" }`: المفروض 200 (قبل كده كان بيفشل)، والرد فيه `isSuperAdmin: false` ومفيهوش `role`. وبـ `b.basal`: `isSuperAdmin: true`. وأي endpoint قديم عليه `[Authorize(Roles=…)]` (مثلًا `GET /api/Payroll/PreviewPayroll`) بيرجّع 403 لـ `Hr` وبيعدّي لـ `b.basal`. وفي الفرونت: ادخل بـ `b.basal` والـ Sidebar كله يبان.

### M1-S3 — الصلاحيات الفعّالة والفئات والاستثناءات (D3) · خلص · 2026-12-04 (بلال أكّد)

**الـ business:** كل مستخدم على فئة، والأدمن يقدر يزوّد أو يشيل صلاحية بعينها لمستخدم (استثناء). الفعّال = `(الفئة ∪ الزيادات ∪ الأساسية) − المشالة`. مثال: هشام شال «العملاء · تصدير» من منى → أول request ليها بعد الحفظ بيرجع 403 من غير ما تطلع؛ ولو حسابها اتوقف → 401 `Auth.SessionExpired`. وتعديل فئة «محاسب» بيوري قبل الحفظ «هتضيف 4 وتشيل 2، وده هيأثر على 7 مستخدمين»، وبعده كل واحد بيوصله إشعار. الشاشات: 11، 12، 13، 14 (الفرونت بتاعها في M1-S6 لحد M1-S8).

**الوضع قبلها:** الصلاحيات claims في الـ token (`JwtService`)، والـ handler بيقرا الـ claims بس، فصلاحية اتشالت أو حساب اتوقف بيفضل شغال لحد ما الـ token يخلص (C16). الفعّال = `UserPermissions` بس (من غير الفئة؛ `Hr` صلاحياته `[]`). `AuthenticationService` رسايله نصوص ثابتة، و`LogoutAsync` بيلغي أي token، و`LogoutAllAsync` مبيغيّرش الـ stamp. الفرونت بيخزن الـ refresh token في `localStorage`/`sessionStorage`.

**القرارات:** D74 (أ) M1-S3 = كل حاجة ليها علاقة بالصلاحيات، وM1-S4 = الحساب. D75 (أ) الفرونت `core/auth/` بيتعدل هنا علشان الدخول ميبوظش. D76 (أ) التحقق من الـ stamp والإيقاف في `OnTokenValidated` لكل request (العقد §2.7 اتعدل).

**اللي اتعمل (المسارات من `BACKEND`):**
1. ✅ **الاستثناءات** (`4c4f95e`): `Domain/Entities/Authorization/UserPermissionOverride.cs` (`Grant`/`Revoke`، `ApprovalRequestId`، `ChangedBy`/`ChangedAt`) بدل `UserPermission` (اتمسح)، و`Domain/Enums/PermissionOverrideKind.cs`، و`Infrastructure/Services/Authorization/EffectivePermissionQueries.cs` (`CodesOf`، `HoldersOf`). الـ migration `M1PermissionOverrides` بتنقل كل صلاحية قديمة كـ «زيادة»، إلا لو الفئة فيها أصلًا. `AppDbContext.DisableDatabaseCascades` مبقاش فيه أي استثناء.
2. ✅ **القاعدة + الـ cache** (`71e8baf`): `Application/Common/EffectivePermissionRules.cs` (`Effective`، `Normalize`، `SourceOf`)، و`IUserAccessService`/`UserAccessService` على `HybridCache` (`perm:{userId}`، 5 دقايق، Redis بس لو `ConnectionStrings:redis` موجود، D68).
3. ✅ **التحقق مع كل request** (`360aeb9`): الـ token = `sub` + `jti` + `stamp` بس. `AlSadat-Seram.Api/Authentication/SessionJwtBearerEvents.cs` بيقرا الـ cache، ولو الـ stamp اتغير أو الحساب اتوقف بيرجّع 401 `Auth.SessionExpired`، وده بيشمل الـ hub كمان. الـ handlers و`PasswordChangeRequiredFilter` و`CurrentUserService` و`ApprovalService` بيقروا من نفس القراية (`RequestAccess`). `Infrastructure/Data/Interceptors/UserAccessInvalidationInterceptor.cs` بيمسح الـ cache بعد الـ commit لأي تغيير في المستخدم أو استثناءاته. `GET /api/me/permissions` (`MeController`).
4. ✅ **الدخول §2.1** (`947b9d4`): `AuthController` على `api/auth`: الـ refresh token في cookie اسمها `sr_rt` (HttpOnly، Secure، SameSite=Strict، Path=/api/auth، ومدتها طويلة بس مع «افتكرني»)، والتطبيقات (`client: "app"`) بتاخده في الـ body. `LoginDto` = `identifier`/`password`/`rememberMe`/`client`. الرسايل بقت keys (`Auth.InvalidCredentials`، `Auth.AccountLocked`، `Auth.SessionExpired`). الـ logout بيلغي token بتاع نفس المستخدم بس، و«خروج من كل الأجهزة» بيغيّر الـ stamp. CORS بقى `WithOrigins + AllowCredentials`. migration `M1RefreshTokenRememberMe` (فيها كمان `LockoutEnabled = 1` لكل المستخدمين: مستخدمين الـ seed مكانوش بيتقفلوا أبدًا). اتمسحوا `LogoutDto` و`RegisterDto`.
5. ✅ **الكتالوج والفئات** (`7bd3d11`): `GET /api/permission-catalog` (`PermissionCatalogController`؛ policy `PermissionPolicies.CatalogRead` = «أي واحد من» `Admin.UserPermissions.View`/`Admin.PermissionCategories.View`؛ الأسماء بلغة الـ request؛ cache في الذاكرة). `api/permission-categories` (`PermissionCategoriesController` + `PermissionCategoryService`): list، get (فيه `editable`)، create (201)، preview، update (`rowVersion` → 409)، delete (409 `Category.InUse`). D65 في `CallerPermissions`. الصلاحيات الأساسية مبتتخزنش في الفئة. كل حفظ بيسجل حدث واحد `Audit.CategoryPermissionsChanged`، وبيبعت `Notification.PermissionsChanged` لكل اللي على الفئة، وبيمسح الـ cache بتاعهم. اتمسح `GET api/Permission/catalog` القديم.
6. ✅ **صلاحيات مستخدم (شاشة 11)**: `UsersController` (`api/users`): `GET/PUT {id}/permissions`، `GET {id}/permissions/history` (paged)، `PUT {id}/category`. `UserPermissionService` اتكتب من الأول: الخانات ومصدر كل واحدة، والملخص، و`editable` (D65 + السوبر أدمن بيتعدل من السوبر أدمن بس)، و`rowVersion` = `ConcurrencyStamp`. الحفظ بيعدّل الصفوف اللي اتغيرت بس، فالزيادة اللي جت من طلب بتفضل مربوطة بيه. وبيسجل حدث واحد `Audit.UserPermissionsChanged`/`Audit.UserCategoryChanged` (قبل ← بعد: `Category`، `Granted`، `Revoked`)، وبيبعت إشعار للمستخدم. تغيير الفئة بيمسح الاستثناءات اللي بقت مالهاش لازمة. `UserPermissionOverride` مبقاش `[Audited]` سطر سطر: السجل حدث واحد لكل حفظ. اتمسحوا `PermissionController` و`PermissionDtos.cs` والـ keys `Permission.TargetMustBeEmployee`/`NotDelegable`/`UnknownPermissionId`/`AssignedSuccessfully`.
7. ✅ **طلب صلاحية (شاشة 14)**: `POST /api/permission-requests` (`PermissionRequestsController` + `PermissionRequestService`) بيفتح `ApprovalType.PermissionRequest` بـ payload ثابت الشكل `{"permissionId":42}`. `PermissionRequestHandler` (أول handler حقيقي): بيرفض لو الصلاحية عندك (`Permission.AlreadyHeld`) أو فيه طلب معلّق لنفس الصلاحية؛ الكارت «المستخدمين · عرض» ومقفول لو اللي بيوافق مش معاه الصلاحية (D65)؛ الموافقة بتعمل `Grant` مربوط بالطلب (أو بتشيل الـ `Revoke`) وحدث في السجل بـ `note` = `#88`.
8. ✅ **الفرونت (D75)** (`03b00cf`): `Frontend/sadat-erp/src/app/core/auth/`: الـ access token في الذاكرة بس، وفي الـ storage علامة `sr.session` بس. الدخول بـ `identifier`/`rememberMe`/`client: "web"`، والتجديد والخروج بـ `{}` + `withCredentials`، و`GET /api/me/permissions` بعد كل دخول وتجديد. الـ Sidebar بيعرض اسم الدخول بدل الإيميل.

**اتجرب:** الباك 202 test ✓. الفرونت 108 test ✓، والـ lint نضيف، والـ build شغال. وعلى API حقيقي (DB تجريبية): الأجزاء 3/4/5/6/7 = 20/29/37/41/22 check ✓، ومتصفح Edge حقيقي (دخول، reload، خروج) 8/8 ✓.

**مش هنا:** `pendingPasswordReset` في رد شاشة 11، و`ApprovalCard.Link` لكارت `PasswordReset`، بييجوا في M1-S4 مع «نسيت كلمة السر» (D74).

**تتأكد إزاي:**
1. أعد تشغيل الـ API (الـ migrations بتتطبق لوحدها)، وافتح الفرونت (`npx ng serve`): ادخل بـ `Hr` مع «افتكرني»، واعمل F5: المفروض تفضل داخل. وفي DevTools → Application مفيش أي token، فيه بس `sr.session`، والـ cookie `sr_rt` عليها HttpOnly.
2. بالـ super admin: `GET /api/permission-catalog` (موديولات ← شاشات ← خانات). وبعدين `GET /api/permission-categories/2`، و`PUT` نفس الفئة بإضافة id لصلاحية مع الـ `rowVersion` اللي رجع: `GET /api/me/permissions` بـ token المحاسب **القديم** المفروض يبان فيه الكود الجديد على طول.
3. `PUT /api/users/{id}/permissions` بـ `{ "grants": [...], "revokes": [], "rowVersion": "…" }`، وبعدين `GET /api/users/{id}/permissions/history`: المفروض يبان سطر فيه مين وإمتى و`Granted` قبل ← بعد.
4. بالمحاسب: `POST /api/permission-requests` بـ `{ "permissionCode": "Admin.Users.View", "reason": "…" }` ← 201. وبالـ super admin: `POST /api/approvals/{id}/approve` ← المحاسب بياخد الصلاحية من غير ما يدخل تاني.
5. `dotnet build` و`dotnet test` (202)، و`npx ng test` (108).

### M1-S4 — الحساب: المستخدمين، الإيقاف، كلمة السر، `/me`، التفضيلات، الأرقام · خلص · 2026-12-10 (بلال أكّد)

**الـ business:** هشام (الإدارة) بيشوف كل الحسابات في شاشة 10 بتابات بالعدد، ويوقف حساب يوسف بسبب «ساب الشغل» ← يوسف بيطلع من كل الأجهزة على طول، والسطر بيتسجل في سجل التغييرات. محمد نسي كلمة السر ← بيكتب رقمه في شاشة 2 والرد دايمًا واحد، والطلب بيروح لمركز الموافقات، وهشام بيعمله كلمة سر مؤقتة من شاشة 11 بتظهر مرة واحدة، ومحمد لازم يغيّرها أول ما يدخل. أي حد بيغيّر بياناته وكلمة السر وتفضيلاته من شاشة 7، والسايدبار والتوب بار بياخدوا كل الأرقام في call واحد.

**الوضع قبلها:** مفيش قايمة مستخدمين ولا إيقاف ولا نسيت كلمة السر (النوع `PasswordReset` من غير handler). قفل الجلسات في `AuthController.RevokeSessions` القديم. `ProfileController`/`ProfileService` مش على `HandleResult` ورسايلهم عربي ثابت. اللغة عمود `PreferredLanguage` على المستخدم، والثيم والأرقام والورق مش متخزنين. `[Audited]` بيسجل كل الأعمدة، فـ `ApplicationUser` مكانش ينفع يتعلّم.

**القرارات:** D77 (ب) المستخدمين المحذوفين من الشاشات القديمة (`IsDeleted`) بيظهروا «موقوف» بسبب ثابت و«رجّع الحساب» مقفول ليهم. D78 (أ) لينك كارت الموافقة = `{ kind, id }` والفرونت بيحوّله لـ route. D79 (أ) رد «نسيت كلمة السر» بيكمّل وقت ثابت (حوالي ثانية). D80 (أ) الـ 7 أجزاء في نفس الـ session. D81 (أ) الواتساب مش في M1-S4: بييجي قناة إرسال واحدة للسيستم في session أساس قبل M13 (الرسمي مرشّح)، وساعتها زرار «ابعتها واتساب» في شاشة 11.

**اللي اتعمل (المسارات من `BACKEND`):**
1. ✅ (`4fec8c0`) **سجل التغييرات للمستخدم:** `AuditedAttribute.Only` (الأعمدة دي بس) + `AuditEntriesInterceptor`، و`ApplicationUser` بيتعلّم على `Status`، `SuspendedReason`، `PermissionCategoryId`، `UserName`، `PhoneNumber`، `Email`، `MustChangePassword` (`AuditAreas.Users`). `PermissionCategoryId` اتشال من القايمة لأن تغيير الفئة بيتسجل أصلًا كحدث واحد بأسماء الفئات (العقد §3.3 اتعدّل). tests: `AuditedColumnsTests` (8).
2. ✅ (`107e076`) **القايمة والتصدير:** `GET /api/users` (`Admin.Users.View`): الفلاتر `type`، `search` (الاسم أو الموبايل أو اسم المستخدم)، `categoryId`، `status`، ومترتبة بالاسم. الرد `UserListResult` = نفس حقول `PagedResult` + `typeCounts` (`all`، `Employee`، …) متعدّة بكل الفلاتر غير النوع. كل سطر فيه `login` (اسم المستخدم للموظف والموبايل للباقي)، والفئة باسم لغة الـ request، و`overrideCount`، و`pendingPasswordReset`، و`deleted` (D77: اللي اتمسح من الشاشات القديمة بيبان `Suspended` بسبب «اتمسح من شاشة الموظفين أو المناديب»)، و`lastLoginAt` بـ UTC. كله query واحدة (العدّادات subqueries). `GET /api/users/export` (`Admin.Users.Export`): نفس الفلاتر + `format` (`excel`/`pdf`) + `columns` (`fullName,login,userType,category,status,lastLoginAt`) + `ids` أو `page`/`pageSize`؛ عمود مش موجود ← 400 `Export.UnknownColumn`. الملفات: `Application/DTOs/Users/UserListDtos.cs`، `Application/Services.contract/Users/IUserAdminService.cs`، `Infrastructure/Services/Users/UserAdminService.cs` و`PasswordResetPayload.cs`، `UsersController`. اتجرب على API حقيقي: 30 check ✓، والـ Excel بالعناوين العربي والفلتر والصفين المختارين بس.
3. ✅ (`0fe5489`) **الإيقاف والجلسات:** `POST /api/users/{id}/suspend` `{ reason }`، و`/reactivate`، و`/revoke-sessions` (كلهم `Admin.Users.Delete`) في `UserAdminService`، وكل واحد بيرجّع سطر المستخدم الجديد. الإيقاف في save واحد: الحالة والسبب ومين وإمتى، وكل الـ refresh tokens بتتلغي، والـ stamp بيتغير (فالـ access token القديم بيرجع 401 `Auth.SessionExpired` من أول request، والدخول بيرجع 401 `Auth.InvalidCredentials`)، وسطر في `AuthAuditLogs`، والسجل بيكتب «الحالة 1 ← 2 + السبب» لوحده (الجزء 1). الرجوع بيمسح السبب. قفل الجلسات مسموح على حسابك وبيسجل حدث `Audit.SessionsRevoked`. السوبر أدمن محدش يلمسه غير سوبر أدمن (`User.CannotSuspendSuperAdmin` / `User.SuperAdminOnly`)، واللي اتمسح من الشاشات القديمة بيرجع 409 `User.DeletedInModule` (D77). اتمسحوا `AuthController.RevokeSessions` و`IUserSessionService`/`UserSessionService` والـ keys `Permission.SessionsRevoked` و`Auth.RevokeSessionsFailed`. اتجرب على API حقيقي: 32 check ✓.
4. ✅ (`630acc1`) **نسيت كلمة السر وكلمة السر المؤقتة:** `POST /api/auth/forgot-password` `{ identifier }` (من غير token؛ 5 كل 15 دقيقة لكل IP؛ الرد دايمًا 200 `Auth.ResetRequested` وبياخد ثانية على الأقل، D79): لو الحساب موجود ونشط ومفيش طلب معلّق بيفتح طلب `PasswordReset` بـ `{"userId":"…"}` من غير صاحب طلب، وأصحاب `Admin.PasswordResets.Approve` بيوصلهم «{الاسم} نسي كلمة المرور»، وسطر في `AuthAuditLogs` في كل الحالات. `PasswordResetHandler`: الكارت «{الاسم} · نسي كلمة المرور» + «بيدخل بـ {login}» + مقفول «اعمل كلمة مرور مؤقتة من صفحة المستخدم» + `link: { kind: "User", id }` (D78، والـ link بقى في كل كروت المركز)، والموافقة من المركز بترجع 409 `PasswordReset.UseUserPage` (D66). المحرك بقى يسمح للـ handler يكتب نص الإشعار بتاعه (`SubmittedNotificationAsync`). `POST /api/users/{id}/temporary-password` (`Admin.PasswordResets.Approve`): كلمة بشكل `Sd-74kq-29Wn` (من غير `0 O o 1 l I`) بتظهر مرة واحدة ومبتتكتبش في أي log، و«لازم يغيّرها»، وكل جلساته بتتقفل، والقفل بعد المحاولات الغلط بيتشال، والطلب المعلّق بيتقفل «اتوافق» في نفس الـ save، وحدث في السجل بنمرة الطلب. `GET /api/users/{id}/permissions` بقى فيه `pendingPasswordReset { requestId, requestedAt }`. tests: `TemporaryPasswordTests` (3). اتجرب على API حقيقي: 42 check ✓ (منهم إن الكلمة مش موجودة في السجل ولا `AuthAuditLogs` ولا log الـ API)، وchecks الأجزاء 2 و3 وطلب الصلاحية بتاع M1-S3 اتعادت ونجحت.
5. **ملفي والتفضيلات:**
   - ✅ 5a (`a3feced`) **التفضيلات:** جدول `UserPreferences` (سطر لكل مستخدم بيتعمل أول ما يحفظ) + migration `M1UserPreferences`: بتعمل الجدول، وبتنقل اللي كانوا مختارين `en`، وبعدين بتمسح `AspNetUsers.PreferredLanguage`. `GET /api/me/preferences` (القيم الافتراضية لو مفيش سطر: `ar`، `Dark`، `Arabic`، `A4`) و`PUT /api/me/preferences` (اللي يتبعت بس هو اللي يتغير؛ `lastPaperByDocument` مفاتيحه أسماء `DocumentType` وقيمه `A4`/`A5`؛ `dashboardLayout` JSON لحد 2000 حرف). `user.language` في رد الدخول والـ refresh بقى من الجدول، ولغة الرد بقت `Accept-Language` بس (الـ claim القديم اتشال). وكمان `HandleResult` بقى يترجم مفاتيح أخطاء الخانات اللي بترجع من الـ services (كانت بترجع الـ key نفسه، ونفس المشكلة كانت في `rowVersion` بتاع الفئات من M1-S3). اتجرب: 27 check ✓.
   - ✅ 5b (`6298470`) **ملفي وكلمة السر:** `GET /api/me` (الاسم، اسم الدخول، الموبايل، الإيميل، النوع، الفئة، القسم للموظف، آخر دخول). `PUT /api/me` `{ userName, phoneNumber, email }`: اسم أو موبايل أو إيميل مستخدم ← 409 برسالته؛ تغيير اسم الدخول أو الموبايل (اللي بيدخل بيهم) بيقفل كل الجلسات حتى الحالية ويرجع `{ signedOut: true }`، وتغيير الإيميل بس أو حالة حروف الاسم بس مش بيخرّجه. `PUT /api/me/password` `{ currentPassword, newPassword, client?, rememberMe? }`: الحالية غلط ← 400 `Auth.WrongPassword`؛ الجديدة ضعيفة ← 400 وكل قاعدة برسالة عربي/إنجليزي؛ لو تمام: «لازم يغيّرها» بيتشال، وكل الجلسات التانية بتقف، والجهاز ده بياخد جلسة جديدة زي الدخول بالظبط (cookie للويب، body للتطبيق). `client`/`rememberMe` اتزادوا على العقد لأن الـ cookie مبتوصلش لـ `/api/me`. اتمسح `ProfileController` و`ProfileService` ونصوصهم العربي الثابتة. واتنقل كود الـ cookie لـ `RefreshCookie` وكود قفل الجلسات لـ `UserSessions` علشان يتشاركوا. اتجرب: 43 check ✓، وchecks الأجزاء 3 و4 اتعادت ونجحت.
6. ✅ (`51c44f5`) **الأرقام:** `GET /api/me/badges` ← `{ approvals, notifications, groups }`. `approvals` = نفس رقم `GET /api/approvals/summary` (الطلبات اللي أقدر أقرر فيها)، و`notifications` = نفس `GET /api/notifications/unread-count`، فالـ Topbar وصفحاتها مبيختلفوش أبدًا. `groups`: كل موديول بيسجّل `IBadgeProvider` (`Group` = أول جزء في الـ URL زي `sales`، و`CountAsync` = `COUNT` واحد)، والـ providers بتوع نفس الـ group بيتجمعوا. **M1 معندوش provider:** مجموعة «الإدارة» مفيهاش رقم في الـ Sidebar mockup (الأرقام في المبيعات والسبّاكين والمناديب، وهتيجي مع موديولاتها)، فـ `groups` فاضية دلوقتي. الملفات: `Application/Services.contract/Badges/IBadgeProvider.cs` و`IBadgeService.cs`، `Infrastructure/Services/Badges/BadgeService.cs`، `MyBadgesDto` في `MeDtos.cs`. tests: `BadgeServiceTests` (2). اتجرب: 15 check ✓.
7. ✅ **tests وتوثيق:** الـ unit tests 215/215 (جديد في الـ session: `AuditedColumnsTests` 8، `TemporaryPasswordTests` 3، `BadgeServiceTests` 2). كل checks الـ session (212، ومعاهم طلب الصلاحية بتاع M1-S3) اتعادت ورا بعض على API واحد جديد: 211 نجحوا، وواحد في الجزء 6 وقع بسبب الترتيب بس (الجزء 4 كان خلّص حد «نسيت كلمة السر» 5 في 15 دقيقة من نفس الـ IP، فطلب الجزء 6 رجع 429)؛ الجزء 6 لوحده نجح 15/15. العقد `Docs/docs/contracts/M1.md` اتحدّث بكل اللي اتغيّر عنه.

**اتمسح في الـ session:** `AuthController.RevokeSessions`، `IUserSessionService`/`UserSessionService`، `ProfileController`، `IProfileService`/`ProfileService`، `Application/DTOs/Profile/*`، `ProfileMappings`، عمود `AspNetUsers.PreferredLanguage`، والـ claim `PreferredLanguage` في `LocalizationService`.

**اختلافات عن العقد (اتسجلت فيه):** `PUT /api/me/password` بياخد `client`/`rememberMe` اختياريين (الـ cookie مسارها `/api/auth`)؛ `PermissionCategoryId` مش في أعمدة سجل المستخدم (حدث الفئة بيغطيه)؛ `PUT /api/me` الإيميل فيه مطلوب (`RequireUniqueEmail`).

**إزاي تتأكد (بلال):**
1. `dotnet build AlSadat-Seram.slnx` و`dotnet test AlSadat-Seram.slnx` من `BACKEND` ← 0 errors و215 test.
2. شغّل الـ API: الـ migration `M1UserPreferences` بتتطبق لوحدها (D20). في الـ DB: جدول `UserPreferences` موجود و`AspNetUsers.PreferredLanguage` مش موجود.
3. من Swagger (`http://localhost:5036/swagger`) بحساب سوبر أدمن:
   - `GET /api/users?type=Employee&status=Active` ← القايمة و`typeCounts`. `GET /api/users/export?format=excel&columns=fullName,login,status` ← ملف Excel بالعربي.
   - `POST /api/users/{id}/suspend` `{ "reason": "تجربة" }` على حساب تجربة ← الدخول بيه بيرجع 401، وأي token قديم ليه 401. بعدين `POST /api/users/{id}/reactivate`.
   - من غير token: `POST /api/auth/forgot-password` `{ "identifier": "<username>" }` ← 200 دايمًا. `GET /api/approvals?type=PasswordReset` ← الكارت ومعاه `link`. `POST /api/users/{id}/temporary-password` ← الكلمة مرة واحدة، والدخول بيها بيقول `mustChangePassword: true`.
   - بالـ token ده: `PUT /api/me/password` `{ "currentPassword": "<المؤقتة>", "newPassword": "…", "client": "app" }` ← جلسة جديدة و`mustChangePassword: false`.
   - `GET /api/me`، `PUT /api/me/preferences` `{ "theme": "Light" }`، `GET /api/me/badges`.

### M1-S5 — فرونت: الدخول ونسيت كلمة المرور وملفي وتفضيلاتي · خلص · 2026-12-10 (بلال أكّد)

**الـ business:** محمد نسي كلمة المرور ← بيكتب موبايله في شاشة 2 والطلب بيوصل لمركز الموافقات. ولما يدخل بالكلمة المؤقتة بيلاقي شاشة يغيّرها ويكمّل شغله. هشام بيغيّر بياناته وكلمة المرور وتفضيلاته (اللغة، الثيم، الأرقام، الورق، الإشعارات) من شاشة 7 وبيلاقيهم على أي جهاز.

**الوضع قبلها (المسارات من `Frontend/sadat-erp/src/app/`):** «نسيت كلمة المرور» كانت جملة بس في شاشة الدخول. `features/auth/change-password-page.ts` كانت صفحة مؤقتة فيها خروج بس، فاللي داخل بكلمة مؤقتة مكانش يقدر يكمّل. «ملفي» كانت «لسه بتتبني». الثيم واللغة والأرقام كانوا على المتصفح بس. و`TopCounts` كان بيعمل طلبين مع كل صفحة.

**القرارات:** D82 (أ) أزرار الثيم واللغة في الـ Topbar بتتحفظ على الحساب فورًا. D83 (ب) لحد أول حفظ اختيار الجهاز يفضل (`isSaved`). D84 (أ) الفورمات كلها Signal Forms. D85 (ب) تغيير اسم المستخدم أو الموبايل محتاج كلمة المرور الحالية.

**قرارات اتوافق عليها واتنفذت في M1-S6:** D86 (أ) حد الـ 100 طلب في الدقيقة لكل مستخدم، ولكل IP للي مدخلش. D87 (أ) كلمة المرور الجديدة متبقاش هي الحالية.

**اللي اتعمل (المسارات من `Frontend/sadat-erp/src/app/`):**
1. ✅ (`efbb907`) **أساس الجلسة:** `core/auth/*`: `forgotPassword()` من غير token، و`changePassword()` بيفضّل «افتكرني» زي ما هي.
2. ✅ (`306b989`) **نسيت كلمة المرور:** `features/auth/forgot-password-page.*` على `/forgot-password`، والإطار المشترك `auth-layout.*` + `auth-page.scss` (فـ `login-page.scss` اتمسح)، وشاشة الدخول على Signal Forms. جديد مشترك: `shared/forms/forms.ts` (`errorOf`، `serverErrors`) و`shared/ui/password/` (`sr-password`).
3. ✅ (`632f0db`) **كلمة المرور:** `features/me/password-form.ts` (فورم واحد) في `change-password-page.ts` وفي تاب «ملفي».
4. ✅ (`4f17382`) **التفضيلات على الحساب:** `core/preferences/*`، والـ Topbar بيحفظ على الحساب. في الباك: `isSaved` في `GET /api/me/preferences` و`currentPassword` في `PUT /api/me` (`MeService.cs`، `MeDtos.cs`)، والعقد §2.2 اتحدّث.
5. ✅ (`eb84a0b`) **شاشة 7 «ملفي»:** `features/me/profile-page.*` (الكارت والتابات، والتاب في اللينك `?tab=`)، و`profile-details.ts`، و`profile-preferences.*`، و`me.service.ts` + `me.models.ts`. في `app.routes.ts` بقى فيه `screens`: أي موديول بيضيف شاشته فيها بدل «لسه بتتبني».
6. ✅ (`e9abea2`، `de28993`) **الأرقام والمراجعة:** `TopCounts` بيقرا `GET /api/me/badges` في طلب واحد، والـ Sidebar بيعرض رقم المجموعة (فاضي لحد ما الموديولات تسجّل `IBadgeProvider`). وتصليح 3 حاجات بانت في المتصفح: عنوان كارت جوه كارت كان داخل لجوه (`card.ts`)، وعين تانية بتاعة Edge في خانة كلمة المرور (`password.ts`)، والقايمة كانت بتخطف الـ focus مع كل تحميل ومبتاخدوش لما تتفتح على الموبايل (`shell.html`).

**اتفاقات صغيرة:** جملة اللغة في شاشة 7 بقت «لما تحفظ، الصفحة هتتحمّل باللغة الجديدة» (D48). الثيم والأرقام بيبانوا فورًا وبيتحفظوا بالزرار، ولو خرجت من غير حفظ بيرجعوا. سطر «المعاينات» اتزاد في الإشعارات.

**اتجرب إزاي:** الفرونت 141 test ✓ والـ lint نضيف والـ build باللغتين (297 نص مترجم). الباك 0 errors و215 test ✓. وفي متصفح Edge حقيقي على API حقيقي و DB مؤقتة (اتمسحت): الدخول الغلط والصح، ونسيت كلمة المرور لحد رقم الأدمن في الـ Topbar، والكلمة المؤقتة لحد الدخول، وتغيير الإيميل، والموبايل المستخدم، وD85 بكلمة غلط وصح، وتغيير كلمة المرور، والتفضيلات بعد F5 وعلى جهاز تاني، والموبايل 390px — كله نجح.

**إزاي تتأكد (بلال):**
1. شغّل الـ API من `BACKEND` بـ `dotnet run --project AlSadat-Seram.Api --launch-profile http`، والفرونت من `Frontend/sadat-erp` بـ `npx ng serve --port 4300`، وافتح `http://localhost:4300` (4200 ممكن يكون عليه مشروع تاني).
2. من شاشة الدخول ← «نسيت كلمة المرور؟» ← اكتب اسم مستخدم تجربة ← رسالة «اتبعت». ادخل بالأدمن ← الرقم فوق جنب «مستني موافقتك».
3. من Swagger (`http://localhost:5036/swagger` في نافذة InPrivate علشان الـ cookie) بالأدمن: `POST /api/users/{id}/temporary-password` ← ادخل بالكلمة دي ← شاشة «لازم تغيّر كلمة المرور الأول» ← غيّرها وهتكمّل.
4. من «مساحتي» ← «ملفي وتفضيلاتي»: غيّر الإيميل (من غير سؤال)، وبعدين الموبايل (كلمة المرور + تأكيد + خروج).
5. من تاب «التفضيلات»: غيّر الثيم (بيبان فورًا)، واخرج من غير حفظ (بيرجع)، وبعدين احفظ وادخل من متصفح تاني.
6. **تغيير اللغة مبيبانش على `ng serve`** لأن فيه لغة واحدة بس، والزرار هناك بيفتح لينك غلط (هيتصلح في M1-S6). للتجربة: `npm run start:en -- --port 4301`.

### M1-S6 — فرونت: المستخدمين وصلاحيات مستخدم وصفحة الممنوع · خلص · 2026-12-10 (بلال أكّد)

**الـ business:** هشام (مسؤول النظام) بيفتح «المستخدمين» ويدوّر على يوسف، ويديله صلاحية زيادة عن فئته أو يشيل منه واحدة، أو يوقف حسابه لو ساب الشغل. ولو محمد نسي كلمة المرور، هشام بيعمله كلمة مؤقتة من صفحته. ويوسف لو فتح لينك مش من حقه بيلاقي صفحة تقوله ناقصه إيه ويطلبه منها.

**اللي اتغير:**
1. (`9169cb9`) **D86 وD87:** حد الطلبات لكل مستخدم (`Infrastructure/Authorization/RateLimitKey.cs`)، وكلمة المرور الجديدة لازم تبقى غير الحالية (`Password.SameAsCurrent`).
2. (`4ca38cd`) **التجهيز.** الباك: `PermissionPolicies.CategoryListRead` (D89) على `GET /api/permission-categories`، و`department` في `GET /api/users/{id}/permissions`. الفرونت: أكواد الصلاحيات في `layout/nav/nav-items.ts`، و`AuthService.reloadAccess()` + `permissionGuard` (D90)، وزرار اللغة مقفول بالسبب لما مفيش نسخة تانية (`LanguageService.canSwitch`)، و`sr-menu-button` و`sr-page-header`.
3. و4. (`727cde1`) **قايمة المستخدمين (شاشة 10) والإجراءات:** `features/users/users-page.*`، و`user-actions.ts` (إيقاف بسبب، رجوع، خروج من كل الأجهزة، كلمة مرور مؤقتة)، و`temporary-password.ts`. الفلاتر والصفحة في الـ URL. `createListQuery` بقى بيرجّع `result` (أعداد التابات)، و`srWhen` («النهارده ٧:٠١ م»).
5. و6. (`710a3dd`) **صلاحيات مستخدم (شاشة 11):** `features/users/user-permissions-page.*`، والمصفوفة `shared/permissions/permission-matrix.*` (مشتركة، M1-S7 هتستخدمها)، والكتالوج `core/permissions/permission-catalog.ts`، والسجل `user-history.ts`، والفئة بتتحفظ لوحدها (D88)، وسؤال قبل الخروج من غير حفظ (`shared/forms/unsaved-changes.ts`)، وتعديلين في نفس الوقت → 409 وعرض «حمّل النسخة الجديدة».
7. (`3932415`) **صفحة الممنوع (شاشة 14):** `features/status/forbidden-page.ts` بالطلب و«جرّب تاني»؛ و`not-found-page.ts`. اتمسح `status-page.ts`.
8. **المراجعة في متصفح حقيقي (Edge، قاعدة بيانات مؤقتة اتمسحت):** صلّحت وقت السجل (كان UTC من غير علامة، فكان بيبان ناقص ساعتين)، والخانة الإجبارية الفاضية كانت بتبان حمرا من أول ما الصفحة تفتح (كمان في الدخول ونسيت كلمة المرور؛ `srInput` جوّه `sr-field` بيمشي ورا نص الخطأ بس)، وراس الصفحة على الموبايل.
9. **من تجربة بلال:** مربعات الصلاحيات بقت بألوان صريحة في الوضعين (`--sr-cell-*` في `styles/_tokens.scss`)، والمربع الفاضي إطاره أتقل. وتحت الملخص سطر «لسه متحفظش: هتدّيله … · هتشيل منه …» (`pending` في `user-permissions-page.ts`)، لأن الملخص بيعدّ الاستثناءات عن الفئة: شيل صلاحية متضافة بينقّص «متضافة ليه»، و«متشالة منه» للي جاي من الفئة بس. إن العداد بيزيد مع الشيل ماتكررش لا في التجربة ولا في الكود.

**مفيش migration.** الاختبارات: باك 224، فرونت 175، والـ lint نضيف، والنسختين (عربي وإنجليزي) بيتبنوا.

**مش في الجلسة دي:** الموافقة على طلب الصلاحية من الشاشة (M1-S8، لحد ساعتها من Swagger)، وشاشة الفئات (M1-S7)، و«+ مستخدم جديد» أنواعه مقفولة لحد موديول كل نوع (D67). واسم الفئة في السجل بيتحفظ بالعربي، فبيبان عربي في النسخة الإنجليزي كمان.

**إزاي تتأكد** (شغّل الـ API من جديد، وادخل بحساب مسؤول النظام):
1. «الإدارة» ← «المستخدمين»: التابات بالأعداد، وابحث باسم، وفلتر بالفئة، واعمل Refresh: نفس النتيجة.
2. «⋯» على مستخدم ← «أوقف الحساب» بسبب ← بيبقى «موقوف» والسبب تحته ← «رجّع الحساب».
3. «الصلاحيات» على موظف: دوس خانة من الفئة (بتحمرّ) وخانة فاضية (بتخضرّ)، والملخص بيتغير ← دوس «المستخدمين» فوق: بيسألك ← «كمّل تعديل» ← «احفظ».
4. تاب «السجل»: التغيير باسمك والوقت الصح.
5. غيّر الفئة من فوق: بيسألك ويحفظ على طول.
6. «نسيت كلمة المرور» بحساب الموظف من نافذة خاصة ← علامة «نسي كلمة المرور» في القايمة ← من صفحته «اعمل كلمة مرور مؤقتة» ← ادخل بيها: هيطلب تغييرها.
7. ادخل بموظف مفيش معاه صلاحيات وافتح `/admin/users`: صفحة الممنوع ← «اطلب الصلاحية» ← ادّيها له من حسابك ← «جرّب تاني»: الصفحة بتفتح.

### M1-S7 — فرونت: فئات الصلاحيات · خلص · 2026-12-11 (بلال أكّد)

**الـ business:** هشام بيعمل فئة «مسؤول مشتريات» مرة واحدة، وكل موظف مشتريات جديد ياخدها. ولو الفئة ناقصها صلاحية، يضيفها من مكان واحد فتوصل لكل اللي عليها، والشاشة بتقوله قبل الحفظ «هتضيف ٤ وتشيل ٢، وده هيأثر على ٧ مستخدمين».

**الباك:**
- **D91:** حفظ الفئة بيمسح استثناءات مستخدميها اللي بقت زيها (`PermissionCategoryService.DropRedundantExceptionsAsync`)، ومعاها سطر في سجل كل مستخدم. الحساب نفسه في `Application/Common/PermissionExceptionChanges.cs`، ومستخدم في صلاحيات المستخدم وطلبات الصلاحيات كمان.
- **قفل مسح الفئات الأساسية:** «موظف» و«مندوب» و«عميل» و«سبّاك» الحسابات الجديدة بتبدأ بيها (D72)، فمسحها كان هيكسر إضافة أي حساب جديد. دلوقتي المسح بيرجع 409 `Category.ForNewAccounts`، والقايمة فيها `forNewAccounts`.

**الفرونت:**
- **المصفوفة المشتركة** (`shared/permissions/`): بحث، و«حدد المجموعة كلها»، وعلامة ▲ للحساسة، وحالتين «هتتضاف» و«هتتشال». صفحة صلاحيات المستخدم بتستخدم نفسها.
- **شاشة 12** (`features/categories/categories-page.*`): الفئة المختارة في الـ URL (`?id=`). التعديل بيظهر شريط بعدد اللي هيتضاف ويتشال والمستخدمين المتأثرين. لو حد تاني حفظ قبلك بتعرض النسخة الجديدة. بتسأل قبل ما تسيب تعديل، حتى لو رايح لفئة تانية. فئتك إنت، أو فئة فيها صلاحيات مش معاك: قراية بس.
- **الاسم والمسح (D92، D93)** من «⋯»: `category-names-modal.ts`. المسح مقفول بالسبب لو عليها مستخدمين أو من الفئات الأساسية.
- **شاشة 13** (`new-category-page.*`، `/admin/permission-categories/new?copy=ID`): فاضية أو نسخة، وملخص فيه الصلاحيات الحساسة. لو المنسوخة فيها صلاحيات مش معاك، مبتتنسخش والصفحة بتقول.

**فروق عن التصميم:** خانات ملوّنة بدل الـ checkbox، و«⋯» وخانة الاسم الإنجليزي زيادة (D92، D93). و`POST /permission-categories/{id}/preview` مش مستخدم: الأعداد بتتحسب في المتصفح عشان كل ضغطة متبقاش طلب. `userCount` بيعدّ الموقوفين كمان.

**الـ commits:** `6600ec3`، `7a684f1`، `9a2949e`، `18d6cbc`.

**اتجرب:** 227 اختبار باك، 203 فرونت، و`lint` والـ build باللغتين، وتجربة في Edge على database مؤقتة (عربي وإنجليزي، فاتح وغامق، موبايل 390px، تعديلين في نفس الوقت، أدمن صلاحياته محدودة).

**إزاي تتأكد** (بحساب مسؤول النظام):
1. «الإدارة» ← «فئات الصلاحيات»: علّم خانة وشيل خانة ← الشريط بيقول هيضيف ويشيل كام وعلى كام مستخدم ← «احفظ الفئة».
2. ادّي مستخدم صلاحية زيادة من صفحته، وبعدين ضيفها لفئته: الاستثناء بيختفي من «المستخدمين»، وفي «السجل» سطر بيقول ليه.
3. «⋯»: غيّر الاسم. وجرّب تمسح «موظف»: مقفولة بالسبب.
4. «انسخ الفئة» ← عدّل ← «احفظ الفئة»، وبعدين امسحها من «⋯».

### M1-S8 — فرونت: مركز الموافقات · خلص (Belal جرّبه) · 2026-12-11

**الـ business:** أي حاجة محتاجة قرار بتيجي في صفحة واحدة، الأقدم الأول. يوسف طلب «فواتير الشراء · عرض»: هشام بيوافق بضغطة، أو يرفض بسبب. ومحمد نسي كلمة المرور: هشام بيعمل له واحدة مؤقتة.

**الباك:**
- `GET /api/approvals?view=Decided` (D95): اللي اتوافق عليها أو اترفضت، الأحدث الأول، ومعاها مين ردّ وإمتى والسبب. من غير الطلبات اللي صاحبها سحبها.
- كارت طلب الصلاحية بقى «{الاسم} عايز «{الصلاحية}»» وتحته الفئة، بدل كود الصلاحية (`PermissionRequestHandler`). و`isSensitive` للحساسة (D96)، و`link.name` لاسم صاحب كلمة المرور.
- `GET /api/approvals/summary` بيرجع كل الأنواع اللي المستخدم بيقرر فيها حتى لو صفر، والأوقات بقت بـ UTC (`Z`). التفاصيل في `contracts/M1.md` §2.6.1.

**الفرونت** (`features/approvals/`):
- «مستنية» و«اتردّ عليها»، وتابات بالأعداد، والصفحة، كلهم في الـ URL. التابات اللي فيها طلبات بس.
- الرفض بسبب إجباري في نفس السطر. ولو حد تاني ردّ قبلك: رسالة والقايمة تتحدّث. والعدد اللي فوق بيتحدّث بعد كل قرار (`TopCounts.refresh`).
- كلمة المرور المؤقتة بزرار في السطر (D94)، بنفس `UserActions` بتاعة المستخدمين.
- الموافقة الجماعية جوه التاب، والتأكيد بيسمّي الصلاحيات الحساسة (D96)، واللي منفعش بيتقال ليه.
- في المشترك: `sr-table` فيه `rowLock` (صف مينفعش يتعلّم، بالسبب) و`rowName`، و`shared/text/ago.ts` («من ٥ ساعات»).

**حدود معروفة:** رد الطلب بيوصل لصاحبه في الإشعارات، وشاشتها في M13. ورفض «نسي كلمة المرور» مبيوصلش لحد، لأن الطلب ملوش صاحب داخل السيستم. وعلى الموبايل الجدول بيتسحب بالعرض لحد أزرار القرار.

**الـ commits:** `c5a800f`، و`2c11fde`.

**اتجرب:** 227 اختبار باك، 215 فرونت، و`lint` والـ build باللغتين، وتجربة في Edge على database مؤقتة (عربي وإنجليزي، فاتح وغامق، موبايل، طلب اتردّ عليه من حد تاني، موافق صلاحياته محدودة).

**إزاي تتأكد:**
1. بموظف من نافذة خاصة: افتح `/admin/users` ← «اطلب الصلاحية». وبحساب مسؤول النظام: «مستني موافقتك» ← «اديله الصلاحية» ← الموظف يدوس «جرّب تاني».
2. طلب تاني ← «رفض» ← السبب ← «ارفض بالسبب ده» ← هتلاقيه في «اتردّ عليها».
3. «نسيت كلمة المرور» ← «اعمل كلمة مرور مؤقتة» من السطر.
4. كذا طلب في تاب «صلاحيات وكلمات مرور» ← علّم عليهم ← «وافق عليهم».

### M2-S1 — تفصيص وعقد الإعدادات · خلص (Belal وافق على العقد) · 2026-12-11

**الهدف:** عقد `Docs/docs/contracts/M2.md` (ورق بس، مفيش كود): المناطق (76)، وبيانات الشركة (75)، والإجازات والعطلات (77)، والأقسام، وسجل التغييرات (78).

**الـ business:** البيانات اللي باقي الموديولات بتقرا منها. هشام يضيف «سمنود» فتظهر وإحنا بنضيف عميل؛ ويغيّر تليفون الشركة مرة فيظهر في كل فاتورة؛ ومنى تسجل عيد الفطر من 20 لـ 22 مارس مرة واحدة فميتحسبش غياب.

**الوضع الحالي (قريته 2026-12-11):**
- المناطق: `Governrate.Name` و`City.Name` إنجليزي بس من `DbInitializer` (22 محافظة)؛ ناقص كفر الشيخ ودمياط وبورسعيد ومطروح والوادي الجديد، ومدينة السادات.
- بيانات الشركة: `company.json` عن طريق `ConfigCompanyProfileProvider`.
- `PublicHoliday.Date` يوم واحد، وبيتقارن بـ `Date == day` في `EmployeeService` و`RepresentativeService` و`EmployeeLeaveService` و`EmployeeWorkingDaysCalculate`.
- `DepartmentController` من غير أي `[Authorize]` (أي مستخدم يمسح)، وبياخد الـ entity نفسها هو و`PublicHolidayController` (C11، C12).
- `AuditEntries` شغال من F3 ومفيش endpoint عام يقراه.
- الأقسام ملهاش شاشة في الديزاين (D100).

- `PayrollDeductionService.cs:121` بيعدّ العطلات الممسوحة في حساب الخصم (غلطة، بتتصلح مع D98).

**اللي اتعمل:** `Docs/docs/contracts/M2.md`، ورق بس:
1. **الجداول والصلاحيات:** الاسم باللغتين و`IsActive` و`IAuditedEntity` للمحافظات والمدن وأنواع الإجازات والأقسام؛ `CompanyProfile` سطر واحد بدل `company.json`؛ العطلة من/لحد (14 سطر قديم في 5 ملفات)؛ الـ 27 محافظة و90 مدينة؛ 16 كود صلاحية جديد، والـ 6 القدام بيتنقلوا لـ `Admin.Regions`.
2. **الـ endpoints:** `api/regions` (+ الاستيراد)، `api/company-profile` (+ اللوجو والمعاينة)، `api/leave-types`، `api/holidays`، `api/departments`، `api/lookups`، `api/change-log` (+ التصدير).
3. **الرسايل** ونصوص سجل التغييرات، و6 نقط لمراجعة Belal (القسم 4).

**بيتشال في M2-S2:** `GovernrateController`، `CityController`، `LeaveTypeController`، `PublicHolidayController`، `DepartmentController` وخدماتهم.

**القرارات:** D97 أ، D98 أ، D99 أ، D100 أ، D101 أ، وD102 (نقط المراجعة: كلها أ إلا البطاقة الضريبية ب، بتفضل `14`) (2026-12-11).

**الـ commits:** `16a1f76`، `6dea03b`، `118d500`.

**إزاي تتأكد:** العقد في `Docs/docs/contracts/M2.md`. مفيش كود يتجرب.

### M2-S2 — الباك إند كله للإعدادات · خلص · 2026-12-12 (بلال أكّد)

**الهدف:** كود العقد `Docs/docs/contracts/M2.md` في الباك.

**الـ business:** زي M2-S1: بيانات باقي الموديولات بتقرا منها (المناطق، بيانات الشركة، الإجازات والعطلات، الأقسام)، وسجل يقول مين غيّر إيه.

**اللي اتعمل:**
1. **الصلاحيات** (`6f5b447`): 16 كود جديد. «المناطق» شاشة واحدة (`Admin.Regions`) بدل كودات المحافظات والمدن الـ 6، واللي كانوا معاهم اتنقلوا (migration `M2RegionPermissions`). فئة «موظف HR» خدت الأقسام والإجازات (D102). `Domain/Common/AdminPermissions.cs`، `DepartmentPermissions.cs`، `nav-items.ts`.
2. **المناطق** (`882449c`): `Governrate`/`City` باللغتين و`IsActive` على base جديد `Domain/Entities/Commonitems/ReferenceEntity.cs`؛ الـ 27 محافظة والـ 90 مدينة في `Infrastructure/Data/RegionSeed.cs`؛ `RegionsController` (`api/regions`) والاستيراد (مدن بس). migration `M2Regions`.
3. **بيانات الشركة** (`3663670`): جدول `CompanyProfile` سطر واحد بـ `RowVersion`؛ `CompanyProfileController` (`api/company-profile`) للحفظ واللوجو ومعاينة رأس الورقة. رأس كل PDF بقى من الداتا بيز. migration `M2CompanyProfile`.
4. **الإجازات والعطلات** (`0cbf6ad`): `LeaveType` باللغتين و`AnnualDays`؛ العطلة سطر واحد من/لحد (D98)؛ `LeaveTypesController` و`HolidaysController`. واتصلّح إن العطلات الممسوحة كانت بتتعدّ في الخصم (`PayrollDeductionService.cs`). migration `M2LeaveTypesAndHolidays`.
5. **الأقسام والقوايم** (`37caba2`): `DepartmentsController` (`api/departments`) بصلاحيات، و`LookupsController` (`api/lookups`: المناطق وأنواع الإجازات والأقسام، الشغالين بس + القيمة المحفوظة في الفورم). العمود اليتيم `AspNetUsers.DepartmentId` اتشال. migration `M2Departments`. بيقفل C11 وC12.
6. **سجل التغييرات:** `ChangeLogController` (`api/change-log`): السطور بالفلاتر، قوايم الفلاتر، والتصدير. القيم المتخزنة JSON بتتقرا من `Application/Common/AuditChangeReader.cs`، واليوم بتوقيت الشركة من `CompanyClock.StartOfDayUtc`. أسماء 11 شاشة والحقول باللغتين في `LocalizationResources.cs`. `ApprovalRequest.DecidedBy`/`DecidedAt` مبقوش يتكتبوا في التغييرات (السطر نفسه فيه مين وإمتى). وعمود الوقت في تصدير PDF اتوسّع (`ExportPdfDocument.cs`) عشان التاريخ كان بيتكسر على 3 سطور.

**اللي اتشال:** `GovernrateController`، `CityController`، `LeaveTypeController`، `PublicHolidayController`، `DepartmentController` وخدماتهم والـ DTOs بتاعتهم، و`company.json` و`ConfigCompanyProfileProvider`.

**القرارات:** مفيش جديد (D97–D102).

**الاختبارات:** الـ build ‏0 errors، و249/249، وكل migration اتجرّب Up/Down على LocalDB، وكل endpoint اتجرّب.

**الـ commits:** `6f5b447`، `882449c`، `3663670`، `0cbf6ad`، `37caba2`، `7519e55`.

**غلطة قديمة لقيتها ومصلّحتهاش (M9):** `Application/Helper/EmployeeWorkingDaysCalculate.cs` بيحوّل يوم الإجازة الأسبوعية غلط: «السبت» كإجازة أولى مش بيتحسب، وأي يوم كإجازة تانية بيتحسب اليوم اللي بعده. بيأثر على أيام الشغل في المرتبات.

**إزاي تتأكد:**
- الباك لما يقوم بيعمل الـ migrations لوحده على الداتا بيز بتاعتك.
- الإدارة ← فئات الصلاحيات ← «موظف HR»: الأقسام والإجازات متعلّمين، و«المناطق» سطر واحد.
- المستخدمين ← تصدير PDF: رأس الورقة من جدول بيانات الشركة.
- من Swagger (`http://localhost:5036/swagger`): `GET /api/change-log`، `GET /api/lookups/regions`.
- شاشاتهم في M2-S3 وM2-S4.

### M2-S3 — فرونت: المناطق وبيانات الشركة والإجازات والعطلات · خلص · 2026-12-12

**الهدف:** شاشات 76 و75 و77 شغالة على الـ endpoints بتاعة M2-S2 (`Docs/docs/contracts/M2.md` §2.1–2.3).

**الـ business:** هشام بيضيف «سمنود» تحت الغربية فتظهر وإحنا بنضيف عميل، ويوقف مدينة مبقاش ليها شغل. بيغيّر تليفون الشركة ويشوف راس الفاتورة قبل ما يحفظ. ومنى بتسجل عيد الفطر من 20 لـ 22 مارس وتشوف السنة كلها متلوّنة.

**الوضع الحالي:** الـ 3 شاشات بتفتح «لسه بتتبني» (`features/placeholder`). «بيانات الشركة» و«الإجازات والعطلات» و«سجل التغييرات» في `nav-items.ts` من غير صلاحية، فبيظهروا لأي حد. `shared/import` مبني من FE-S4 ومستخدم في صفحة `dev/lists` بس.

**الأجزاء (commit لكل جزء):**
1. **الصلاحيات في الفرونت:** كودات M2 في `core/permissions/permission-codes.ts`، والصلاحية على الـ 3 سطور في `nav-items.ts`.
2. **المناطق** (`features/regions/`): المحافظات على جنب، ومدن المختارة في جدول (المختارة في الـ URL). إضافة وتعديل المدينة في السطر نفسه زي الديزاين؛ المحافظة في modal صغير. الإيقاف والمسح من «⋯» في السطر، والمسح مقفول بالسبب لو عليها عملاء أو مناديب. والاستيراد من Excel (D103).
3. **بيانات الشركة** (`features/company/`): فورم بـ Signal Forms، وتغيير اللوجو ورجوع الأصلي، ومعاينة A4 وA5 من السيرفر بعد 600ms من آخر حرف، وتعارض الحفظ (409)، وسؤال قبل ما تسيب تعديل.
4. **خانة التاريخ** `sr-date` (D104) **ثم الإجازات والعطلات** (`features/leave-types/`): جدول الأنواع (تعديل في السطر، «مفتوح»، مدفوعة)، وعطلات السنة بأسهم لسنة قبل وبعد، والعطلة تتضاف وتتعدل في modal، و«السنة على بعضها» 12 شهر.

**فروق عن الديزاين:** «⋯» للإيقاف والمسح (الديزاين فيه «تعديل» بس)، والأسهم بين السنين، والسطر الموقوف باهت وعليه «موقوفة».

**اللي اتعمل (الملفات تحت `Frontend/sadat-erp/src/app/`):**
1. الصلاحيات (`8b69e58`): كودات M2 في `core/permissions/permission-codes.ts`، وصلاحية كل سطر في `layout/nav/nav-items.ts`.
2. المناطق (`326fbd9`): `features/regions/*` (المحافظات على جنب، المدن في جدول بتعديل في السطر، «⋯» للإيقاف والمسح، الاستيراد `regions-import-page.ts` على `shared/import/import-flow.ts`)، و`shared/forms/names.ts`، و`ApiClient.downloadPost`. وتصليح الطباعة (`ea1dba5`): `+` التليفون بيفضل قدام في PDF.
3. بيانات الشركة (`29f412b`): `features/company/*` (الفورم، اللوجو، معاينة A4/A5، تعارض 409، سؤال قبل ما تسيب تعديل).
4. أ. خانة التاريخ `sr-date` (`5083946`، D104): `shared/ui/date/days.ts` (أيام `yyyy-MM-dd` على UTC، النهارده بتوقيت القاهرة، شهور من السبت، كتابة التاريخ والمدة بلغة السيستم) و`shared/ui/date/date-input.*` (خانة + تقويم CDK overlay، الأسهم والـ PageUp/Down، `minDate`/`maxDate`/`openAt`، «✕» لو مش إجبارية، شغالة مع Signal Forms). معروضة في `dev/components`.
4. ب. الإجازات والعطلات (`120c8cf`): `features/leave-types/` — `leave-types-page.*` (جدول الأنواع بتعديل في السطر: الأيام فاضية = «مفتوح» وبتقبل الأرقام العربي، «مدفوعة» switch، «⋯» وقّف/رجّع/امسح والمسح مقفول بالسبب؛ العطلات بسنة في الـ URL `?year=` وأسهم، و12 شهر صغيرين متلوّنين باسم العطلة في الـ tooltip)، و`holiday-modal.ts` (الاسمين، من/لحد بـ `sr-date`، أخطاء المدة قبل السيرفر، «امسح العطلة» جوه، وبعد الحفظ بيروح لسنة العطلة)، و`leave-types.service.ts`/`.models.ts`. Route `admin/leave-types` في `app.routes.ts` مع سؤال قبل ما تسيب سطر بتعدّله. `countDays` في `shared/text/counts.ts` و`latinDigits` في `shared/text/fold.ts`.

**التحقق:** فرونت 255/255 tests، باك 249/249، `lint` نضيف، build عربي وإنجليزي. بلال جرّب كل السيناريوهات وأكّد إنها تمام (2026-12-12). للتجربة تاني: `ng serve --port 4400` + الـ API على 5036 → «الإدارة ← الإجازات والعطلات»: ضيف نوع بـ «٤٠٠» يوم (يرفض تحت الخانة)، ضيف عطلة من 20 لـ 22 مارس وشوف مارس متلوّن، جرّب ‹ › للسنة الجاية، افتح العطلة وامسحها.

**القرارات:** D103 أ: استيراد المدن من Excel مع شاشة المناطق هنا، مش في M2-S4 (2026-12-12) · D104 ب: خانة تاريخ بتاعتنا `sr-date` في `shared/ui` (تقويم بالعربي والإنجليزي، الأسبوع بيبدأ السبت) بدل خانة المتصفح، عشان شكل التاريخ ميتلخبطش على جهاز إنجليزي (2026-12-12).

### M2-S4 — فرونت: سجل التغييرات والأقسام · خلص · 2026-12-12

**الهدف:** شاشة 78 (سجل التغييرات) وصفحة «الموارد البشرية ← الأقسام» (D100) شغالين على الـ endpoints بتاعة M2-S2 (`Docs/docs/contracts/M2.md` §2.4 و§2.6). الباك متغيرش.

**الـ business:** هشام عايز يعرف مين غيّر سعر «نايل»: بيفتح سجل التغييرات، يختار «المنتجات» وآخر 7 أيام، يلاقي «منى · سعر البيع 490 ← 520» ويدوس «افتح». ومنى من الـ HR بتضيف قسم «الجودة»، وتوقف قسم اتقفل من غير ما الموظفين القدام يتأثروا.

**الوضع قبلها:** «سجل التغييرات» بيفتح «لسه بتتبني»، و«الأقسام» ملهاش سطر في القايمة، ومفيش فلتر تواريخ مشترك.

**اللي اتعمل (الملفات تحت `Frontend/sadat-erp/src/app/`):**
1. **الأقسام** (`867b35a`): `features/departments/*` — جدول بالاسمين وعدد الموظفين، إضافة وتعديل في السطر (D107، Enter يحفظ وEsc يلغي)، «⋯» وقّف (بسؤال) / رجّع / امسح، والمسح مقفول بالسبب لو عليه موظفين؛ سؤال قبل ما تسيب سطر بتعدّله. `HrPermissions` و`changeLogExport` في `core/permissions/permission-codes.ts`، سطر «الأقسام» بعد «الموظفين» في `layout/nav/nav-items.ts` (عدد سطور القايمة في `layout.spec.ts` بقى 54)، والـ route `hr/departments` في `app.routes.ts`.
2. **فلتر التواريخ** (`be46e94`، D105): `sr-filter-dates` في `shared/ui/filters/filters.ts` — «من» و«لحد» بـ `sr-date`، كل واحدة بـ «✕»، «لحد» مينفعش قبل «من» والعكس، و`maxDate` اختياري. `sr-date` بقى عنده `compact` (ارتفاع 36 زي الفلاتر). مثال في `dev/lists`.
3. **سجل التغييرات** (`2616ec0`): `features/change-log/*` — الفلاتر (المستخدم و«السيستم»، الشاشة، من/لحد لحد النهارده، البحث) في الـ URL؛ أول ما تفتح الصفحة من غير فلاتر بتبدأ بآخر 7 أيام (`defaultFiltersGuard` في `shared/list/list-query.ts` + `startingFilters` في `app.routes.ts`)؛ الوقت «النهارده 11:42 ص» / «امبارح» / التاريخ (`formatWhen` الموجود) والوقت كامل في الـ tooltip؛ القديم أحمر مشطوب والجديد أخضر، واسم الحقل قدام كل تغيير لو السطر فيه أكتر من واحد؛ أول تغييرين + «و N كمان» (D106)؛ الملاحظة تحت التغييرات؛ «افتح» من `change-log-links.ts` (المستخدم، الفئة، المحافظة/المدينة، بيانات الشركة، الإجازات والعطلات، القسم، الموافقات) لو معاك صلاحية الشاشة، والمنتجات والموردين والقيود من غير «افتح» لحد ما شاشاتهم تتبني؛ «تصدير Excel / PDF» بـ `Admin.ChangeLog.Export` (الأعمدة + «ملاحظة»). السهم بين القديم والجديد بيتقلب في الإنجليزي.

**فروق عن الديزاين:** فلتر التواريخ خانتين بدل chip «آخر ٧ أيام ✕» (D105)؛ التاريخ القديم بيظهر بالسنة («١٧ أكتوبر ٢٠٢٦») زي باقي الشاشات؛ الوقت فيه ص/م. لو مسحت كل الفلاتر وعملت refresh، الصفحة بترجع لآخر 7 أيام.

**التحقق:** فرونت 272/272 tests، `lint` نضيف، build عربي وإنجليزي؛ باك 249/249 (متغيرش). بلال جرّب كل السيناريوهات وأكّد إنها تمام (2026-12-12). للتجربة تاني: «الموارد البشرية ← الأقسام» ضيف قسم ووقّفه وامسحه، وبعدها «الإدارة ← سجل التغييرات» هتلاقيهم فوق، وجرّب «و N كمان» على سطر من بيانات الشركة.

**القرارات:** D105 ب: فلتر الفترة خانتين «من» و«لحد» بـ `sr-date` مش chip بقايمة جاهزة (2026-12-12) · D106 أ: سطر فيه أكتر من حقل بيوري أول اتنين + «و N كمان» (2026-12-12) · D107 أ: القسم بيتضاف ويتعدل في السطر نفسه (2026-12-12).

### M3-S1 — تفصيص وعقد الحسابات + D10 · خلص (بلال وافق على العقد) · 2026-12-12

**الهدف:** عقد `Docs/docs/contracts/M3.md` (ورق بس، مفيش كود): شجرة الحسابات (39)، والقيد اليدوي (38)، وقايمة القيود وكشف الحساب (مش في الديزاين، D108)، والحسابات النظامية اللي الموديولات الجاية هتقيد عليها، وقرار الضريبة D10.

**الـ business:** الدفتر اللي كل الموديولات الجاية بتكتب فيه. منى تسجل مصاريف شحن وصيانة عربيات بتاريخ 19 أكتوبر في قيد يدوي (مدين المصروفات، دائن الخزنة الرئيسية)، ومتقدرش ترحّله لو مش متوازن. والمحاسب من الشجرة يدوس «عرض الحركة» على «عهد المناديب» فيلاقي الحركة من تاريخ لتاريخ برصيد أول المدة ورصيد متراكم، وكل سطر بيفتح مستنده. ومع كل مندوب جديد بيتعمله حساب عهدة لوحده.

**الوضع الحالي (قريته 2026-12-12):**
- `SystemAccountCode` فيه 15 قيمة بس (مفيش ضريبة ولا خزنة وبنوك ولا عهد ولا قروض ولا رواتب مستحقة ولا مرتجعات ولا فروقات جرد)، و`DbInitializer.SeedAccountsAsync` بيشتغل «لو الجدول فاضي» بس.
- القروض والرواتب بيدوّروا على `"1011"` و`"5011"` و`"1013"` اللي مش موجودين (C9): `EmployeeLoanService.cs:212`، `EmployeePayrollService.cs:165`؛ والعميل بيتعمل تحت `parentAccountId = 8` (`DistributorsAndMerchantsService.cs:130`).
- القيد اليدوي بيتسجل بـ `DateTime.UtcNow` (`JournalEntryService.cs:123`)، وحالته `IsPosted` (bool)، و`ReferenceType` فيه 5 قيم.
- كشف الحساب غلط (C14): `JournalEntryDetailsService.cs:59-79`.
- `JournalEntryController` و`TreeAccountsController` على `[Authorize(Roles=…)]`، وفيهم add/edit/delete للقيود و`by-user/{userId}` نصي.
- مفيش كود صلاحية للحسابات، ومفيش حساب ضريبة.

**اللي اتعمل:** `Docs/docs/contracts/M3.md`، ورق بس:
1. **§1 الجداول:** `ChartOfAccounts` (اسم إنجليزي، `CodeSortKey` للترتيب الرقمي، `Kind` خزنة/بنك/عادي، `IsLeaf` من السيرفر، الاسم بس بيتعدل في النظامي)، ربط العميل والمورد والمندوب بـ FK (و`UserId` بيفضل لحد M5/M6)، 13 حساب نظامي جديد (`SystemAccountCode` من 30 لـ 42) بـ seed upsert من غير ما الـ ids القديمة تتغير، القيد (`Status` مسودة/مرحّل، التاريخ من المستخدم، الرقم وقت الترحيل، `ManualType`، `RowVersion`)، `PostDraftAsync` في المحرك، `CompanyProfile.VatRate` (D10 ب)، 9 أكواد `Accounting.*` (D109)، والحقول اللي بيتغير اسمها بس في الكود القديم.
2. **§2 الـ endpoints:** `api/accounts` (الشجرة flat بالأرصدة والبحث، التفاصيل بأسباب الزراير المقفولة، إضافة حساب فرعي، تعديل الاسم، إيقاف/تشغيل، تصدير)، كشف الحساب (paged بالرصيد المتراكم في SQL، تصدير، طباعة A4)، `api/journal-entries` (قايمة بفلاتر، تفاصيل، مسودة إضافة/تعديل/مسح، ترحيل، عكس D110، تصدير)، قوايم الحسابات للموديولات التانية، `IAccountService` لحسابات الأطراف، و`vatRate`. واللي بيتمسح.
3. **§3 الرسايل** بالعربي والإنجليزي، و**§4 تسع نقط مراجعة** لبلال.

**بيتمسح في M3-S2/M3-S3:** `JournalEntryController`، `TreeAccountsController`، `JournalEntryService`، `JournalEntryDetailsService`، وكل `ITreeAccounts` ما عدا `AddNewAccount`.

**ملحوظة:** الديزاين بيكتب الأكواد من غير نقط (`1101`)، وبنكمّل على D9 (بالنقط، ترتيب رقمي).

**القرارات (2026-12-12):** D10 ب: نسبة ضريبة واحدة في بيانات الشركة (تبدأ 14٪) والفاتورة بتاخدها كقيمة أولى وتتعدّل فيها، بحساب ضريبة مشتريات وحساب ضريبة مبيعات · D108 أ: قايمة القيود وكشف الحساب يتعملوا على شكل الجداول بتاعنا من غير ديزاين · D109 أ: أكواد `Accounting.Accounts` (View, Create, Update, Export) و`Accounting.JournalEntries` (View, Create, Post, Reverse▲, Export) · D110 أ: القيد اليدوي المرحّل بيتعكس على طول بصلاحية Reverse▲ وسبب، من غير مركز الموافقات · D111: نقط مراجعة العقد التسعة كلها أ (مفيش مسح للحساب، «محاسب» من غير العكس، رقم القيد وقت الترحيل، مفيش إضافة بإيدك تحت حسابات الأطراف، الإيقاف برصيد صفر، الشهر الحالي، خانة الضريبة في شاشة 75، `5.3`/`5.4` للمصروفات، الرواتب والقروض لحد M9).

**الـ commits:** `d0c4f2c`، `ebe52bf`، `4b12b2b`، `d5b23af`، وcommit القفل.

**إزاي تتأكد:** العقد في `Docs/docs/contracts/M3.md`. مفيش كود يتجرب.

### M3-S2 — الحسابات النظامية والشجرة (باك) · خلص · 2026-12-12

**الهدف:** العقد `Docs/docs/contracts/M3.md` §1.1–§1.3 و§1.7–§1.9 و§2.1 و§2.4–§2.7: الصلاحيات، والحسابات النظامية الجديدة بـ upsert، ونوع الحساب (خزنة/بنك/عادي)، وربط الأطراف بـ FK، والترتيب الرقمي، والأرصدة في query واحدة، وقواعد التعديل، و`api/accounts`، وقوايم الحسابات، ونسبة الضريبة. القيود وكشف الحساب في M3-S3.

**الـ business:** المحاسب يفتح الشجرة يلاقي «النقدية والبنوك» وتحتها «الخزنة الرئيسية» و«عهد المناديب» والضرايب، كل حساب برصيده وبترتيب رقمي؛ يضيف «البنك الأهلي» نوعه بنك؛ يغيّر اسم حساب نظامي من غير ما يقدر يوقفه.

**المخطط (الأجزاء):** 1) الصلاحيات · 2) الجداول والـ migration `M3Accounts` والـ seed · 3) `api/accounts` · 4) القوايم وحسابات الأطراف و`vatRate` وسجل التغييرات · 5) التسليم (Swagger).

**اللي اتعمل لحد دلوقتي:**
1. **الصلاحيات (D109، D111):** `Domain/Common/AccountingPermissions.cs` (موديول «الحسابات» `SortOrder` 50، شاشتين، 9 أكواد، «محاسب» بياخدهم ما عدا `Reverse`▲)، في `PermissionCatalog.Modules`. فعلين جداد في `PermissionAction`: `Post = 9` (ترحيل) و`Reverse = 10` (عكس) بترجمتهم في `LocalizationResources` وفي الفرونت (`core/permissions/permission-catalog.ts` + `locale/messages*.xlf`) عشان عمودين الجدول في شاشة الصلاحيات. tests في `PermissionCatalogTests.cs`. مفيش migration: الـ seed بيضيف الأكواد وقت التشغيل.
2. **الجداول والـ migration `M3Accounts` (`20261212200829`):** `SystemAccountCode` من 30 لـ 42، و`Domain/Enums/AccountKind.cs`. `ChartOfAccounts` بقى `ILocalizedName` + `IAuditedEntity` + `[Audited]`، فيه `NameAr` (كان `AccountName`، اتعمله rename مش drop) و`NameEn` و`CodeSortKey` و`Kind`. `ChartOfAccountsConfiguration` **مكانش متطبق خالص** (الأعمدة كانت `nvarchar(max)` والكود مش unique)، فاتطبق في `AppDbContext` ومعاه FK الأب على نفسه، و`AccountCode` و`CodeSortKey` بقوا unique. `AccountId` للعميل والمورد و`CustodyAccountId` للمندوب (FK + unique filtered، `PartyAccountLinks`). `CompanyProfile.VatRate` (`decimal(5,2)`، 14، CHECK من 0 لـ 100). داتا الـ migration: «النقدية والبنوك» `1.1.1` جديد والحساب 7 بقى «الخزنة الرئيسية» `1.1.1.1` تحته، «المدينون» ← «العملاء»، الأسامي الإنجليزي، `CodeSortKey` بـ recursive CTE، والـ FKs من `UserId`. `DbInitializer.SeedAccountsAsync` بقى upsert بالـ `SystemCode` (`Infrastructure/Data/SystemAccountSeed.cs`: 27 حساب، قاعدة جديدة بـ ids ثابتة). `Application/Common/AccountCodes.cs` (`SortKey`، `NextChildCode`) + `AccountCodesTests`. `AccountName` ← `NameAr` في الكود القديم بس، و`AddNewAccount` القديم بيحط `CodeSortKey`. اتجربت على داتابيز التطوير: الـ migration عدّت، والـ seed ضاف الـ 12 حساب بأكواد العقد. تعديل في العقد §1.2: الاسم مبيتكررش تحت نفس الأب = فحص في الـ service مش unique index (عميلين ممكن نفس الاسم).
3. **`api/accounts` (شاشة 39، العقد §2.1):** `Application/Services.contract/Finance/IAccountService.cs` + `Infrastructure/Services/FinanceService/AccountService.cs` (متسجل في `Program.cs`) + `AlSadat-Seram.Api/Controllers/AccountsController.cs`. الـ DTOs في `Application/DTOs/FinanceDtos/AccountDtos.cs`. القواعد pure في `Application/Common/AccountRules.cs` (+ `AccountRulesTests`): مين ينفع يبقى تحته حساب، ومين ينفع يتوقف. `AccountTypes.Nature(systemCode)` بيخلّي «مرتجعات المبيعات» مدين. الشجرة: query للحسابات + query واحدة لمجاميع السطور المرحّلة، والرصيد بيطلع لفوق في الذاكرة. الكود الجديد بـ `AccountCodes.NextChildCode` ولو اتنين ضافوا في نفس اللحظة بيعيد لحد 3 مرات. 43 key جديد (`Account.*`) و`Audit.Area.Accounting` بقى «الحسابات». **اتمسح:** `TreeAccountsController` كله، و`ITreeAccounts` ما عدا `AddNewAccount` (بقى بالقواعد الجديدة: ورقة دايمًا، والأب بيبطل ورقة)، و`TreeAccountDto`/`AccountDto`/`DisAndMerchAccountDto`/`AccountTotals`/`FilterationAccountsDto`، و`EnsureCanModifyAsync`/`EnsureEditIsAllowed` من `SystemAccountGuard` (ملهمش مستخدم؛ الرسايل العربي المكتوبة في الكود راحت معاهم). `AccountDetailsDto*` فاضلين لحد M3-S3 لأن `JournalEntryDetailsService` لسه بيستخدمهم. ملحوظة: العميل/المورد الجديد من الشاشات القديمة حسابه مش بيتربط بـ `AccountId` لحد M5/M6 (الـ migration ربطت القدام بس).
4. **القوايم والطرف والضريبة:** `GET /api/lookups/accounts?purpose=Posting|Payment|Expense&search=&includeId=` في `LookupsController` (أي حد عامل login؛ الحسابات الفرعية الشغالة بس، بترتيب الكود، لحد 50؛ Payment = خزنة أو بنك؛ Expense = اللي تحت «مصروفات تشغيل» و«مصروفات بيع وتوزيع»؛ `includeId` بيرجّع الحساب المختار حتى لو موقوف). `IAccountService.CreatePartyAccountAsync` / `RenamePartyAccountAsync` / `SetPartyAccountActiveAsync` (لسه محدش بيناديهم: M5/M6/M11). الإضافة وكود الحساب في `InsertChildAsync` واحدة للشاشة وللطرف. `vatRate` في `GET`/`PUT /api/company-profile` (`CompanyProfile.IsValidVatRate`: من 0 لـ 100 ورقمين عشريين، وإلا 400 `Company.InvalidVatRate` على `vatRate`). **فرق مؤقت عن العقد §2.5:** `vatRate` في الـ `PUT` اختياري دلوقتي (لو مبعتهوش النسبة المحفوظة بتفضل)، لأن شاشة 75 الحالية مبتبعتهوش وكانت هتقع؛ بيبقى مطلوب لما فرونت M3 يضيف الخانة. سجل التغييرات: `ChartOfAccounts` بيتسجل فيه `NameAr`/`NameEn`/`IsActive` بس (`Only`)، و`Audit.Field.ChartOfAccounts.*` و`Audit.Field.VatRate`. 287/287.

**الـ commits:** `4d8cad6` (الصلاحيات)، `2714a84` (الـ migration والـ seed)، `26eba12` (`api/accounts`)، `8a3768d` (القوايم والطرف والضريبة)، وقفل الجلسة. Build 0 errors و287/287 tests.

**تتأكد منه إزاي:** بلال قرر (2026-12-12) إن جلسات الباك لوحدها مش بتتجرب في Swagger؛ هتتجرب من شاشة 39 (شجرة الحسابات) وشاشة 75 (خانة الضريبة) لما فرونت M3 يخلص. السيناريوهات المكتوبة (الشجرة والبحث، اللوحة وأسباب الزراير المقفولة، الإضافة بالكود التلقائي، تعديل الاسم، الإيقاف والتشغيل، القوايم، التصدير، الضريبة) هي نفسها اللي هتتجرب من الشاشة.


### M3-S3 — القيود وكشف الحساب (باك) · خلص · 2026-12-13

**الهدف:** العقد `Docs/docs/contracts/M3.md` §1.4–§1.6 و§2.2 و§2.3 و§2.6 و§2.7: القيد بحالة (مسودة/مرحّل) ورقم `JE-` وقت الترحيل وتاريخ بيختاره المستخدم، القيد اليدوي مسودة ← ترحيل ← عكس، قايمة القيود وتصديرها، وكشف الحساب برصيد متراكم صح في SQL (C14).

**الـ business:** منى تكتب «مصاريف شحن وصيانة عربيات» بتاريخ 19 أكتوبر وتحفظه مسودة حتى لو مش متوازن، ولما يتوازن ترحّله فياخد `JE-0093` ويأثر على الأرصدة. لو طلع غلط، صاحب صلاحية «عكس»▲ يكتب السبب فيتعمل قيد عكسي بالنهارده. والمحاسب يفتح «عرض الحركة» على «عهد المناديب» فيلاقي رصيد أول المدة وكل حركة برصيد متراكم صح في أي صفحة، ويصدّره أو يطبعه A4.

**الوضع قبلها:** `IsPosted` (bool، default في الداتابيز `true`)؛ القيد اليدوي بيتسجل بتاريخ النهارده مش اللي المستخدم اختاره، والترحيل من غير رقم ومن غير المحرك (`JournalEntryService` القديم)؛ كشف الحساب غلط (`JournalEntryDetailsService.cs:59-79`)؛ الحارس مش بيمنع إضافة سطر لقيد مرحّل؛ `JournalEntryController` على `Roles`.

**اللي اتعمل (الملفات تحت `New folder (5)/AlSadat-Seram/AlSadat-Seram-Project/AlSadat-Seram/`):**
1. **الجدول والـ migration** (`6b5f1d6`): `Domain/Enums/JournalEntryStatus.cs` (`Draft = 1`، `Posted = 2`) و`ManualJournalType.cs`. `JournalEntries`: `Status` (قيمته الأولى `Posted` عشان الخدمات القديمة اللي كانت معتمدة على الـ default)، `PostedAt` (كان `PostedDate`)، `PostedBy` (id المستخدم، 450 زي `CreatedBy`)، `ManualType`، `[Timestamp] RowVersion`، `EntryDate` بقى `date`، `ReferenceNo` لحد 50، و`[Audited(Only = Status, EntryDate, Desc, ReferenceNo, ManualType)]`. الـ migration `20261212204034_M3JournalEntries`: بتمسح كل قيد ملوش رقم `JE-` بسطوره (وأي قيد بيعكسه) وبتفضّي روابط فواتير البيع والشراء ليه (D113)، وبعدين `IsPosted = 1` ← `Posted` والباقي ← `Draft`. اتطبقت على داتابيز التطوير. كل اللي كان بيقرا `IsPosted` (الشجرة، التقارير المالية، العملاء، المحرك) بقى `Status == Posted`. الحارس `PostedJournalGuardInterceptor` بقى بيمنع كمان إضافة سطر لقيد مرحّل (D112). **اتمسح:** `JournalEntryController`، `JournalEntryService` القديم + `IJounalEntryContract`، `JournalEntryDetailsService` + `IjournalEntryDetails`، الـ properties بتاعتهم في `IServiceManager`/`ServiceManager`، `JournalEntriesDto.cs`، و`AccountDetailsDto*`/`AccountMovementDto`.
2. **القيد اليدوي** (`908b3fc`): المحرك فيه `PostDraftAsync(entryId, rowVersion)` (متوازن، سطرين، حسابات فرعية شغالة، تاريخ مش في المستقبل، الرقم، `PostedAt`/`PostedBy`، وحدث `Audit.JournalPosted`)، و`JournalDraft` فيه `ManualType`/`ReferenceNo` والقيد العكسي بياخدهم من الأصلي. القواعد pure في `Application/Common/ManualJournalRules.cs` (+ `ManualJournalRulesTests`). `IJournalEntryService` + `Infrastructure/Services/FinanceService/JournalEntryService.cs` + `AlSadat-Seram.Api/Controllers/JournalEntriesController.cs` (`api/journal-entries`): القايمة بالفلاتر (`from`، `to`، `status`، `source`، `manualType`، `accountId`، `search`)، التفاصيل بـ `canEdit`/`canPost`/`canReverse` وأسبابها (من الحالة والصلاحيات)، إضافة مسودة أو حفظ وترحيل في transaction واحدة (`post: true` من غير صلاحية الترحيل ← 403)، تعديل مسودة بـ `rowVersion` (السطور بتتبدل)، مسح مسودة، ترحيل، عكس بسبب (بتاريخ النهارده، وحدث `Audit.JournalReversed` والسبب في الملاحظة). الـ DTOs في `Application/DTOs/FinanceDtos/JournalEntryDtos.cs`. رسايل `Journal.*` و`Common.InvalidDateRange` وحقول وقيم السجل بالعربي والإنجليزي. عنوان الحدث في سجل التغييرات بقى بياخد المرجع كـ `{0}` (`ChangeLogService`)، ورقم القيد العكسي بيظهر كحقل «اتعكس بالقيد» (العقد §2.6 اتعدّل).
3. **التصدير** (`3fd2455`): `GET /api/journal-entries/export` بنفس الفلاتر (`IJournalEntryFilter` مشترك مع القايمة) + `format` + `columns` + `layout` (`Entries` سطر لكل قيد، `Lines` سطر لكل سطر ومعاه الحساب والمدين والدائن) + `page` اختياري، والحد 5000.
4. **كشف الحساب** (`08317a4`): `IAccountService.GetStatementAsync` / `ExportStatementAsync` / `PrintStatementAsync` و3 endpoints في `AccountsController`: `GET /api/accounts/{id}/statement` (من غير تواريخ = أول الشهر لحد النهارده، و`to` قبل `from` ← 400 `Common.InvalidDateRange`)، `/statement/export` (أول سطر «رصيد أول المدة» وآخر سطر الإجماليات)، `/statement/print` (A4، `Infrastructure/Printing/AccountStatementDocument.cs`، بيتسجل في `PrintLogs` بـ `PrintTemplate.AccountStatement` و`DocumentType.AccountStatement` الجديدين؛ أكتر من 5000 سطر ← 400). رصيد أول المدة = السطور المرحّلة قبل «من»؛ السطور برصيد متراكم بـ `SUM(...) OVER (...)` في `Database.SqlQuery` بـ parameters، والترتيب (التاريخ، رقم القيد بالطول وبعدين النص، السطر)؛ الحساب الأب بيجمع كل اللي تحته بالـ `CodeSortKey`. `link` القيد اليدوي = `JournalEntry`، والنظامي = مستنده. الـ DTOs في `Application/DTOs/FinanceDtos/AccountStatementDtos.cs`. كده C14 اتقفلت.

**فروق عن العقد (اتكتبت فيه):** `PostedBy` بيشيل id المستخدم (450) مش الاسم؛ حدث العكس «عكس القيد {0}» ورقم العكسي في حقل؛ نوع طباعة ونوع مستند جديدين للكشف.

**التحقق:** Build 0 errors، 305/305 tests، ومفيش model changes من غير migration. اتأكدت من الـ SQL بتاع الكشف على داتابيز التطوير (قرايه بس، وتجربة بقيدين جوه transaction اترجعت): الرصيد المتراكم بيكمّل صح من صفحة للتانية، و`JE-10000` بييجي بعد `JE-9999`. الـ endpoints نفسها هتتجرب من الشاشات لما فرونت M3 يخلص (M3-S4 / M3-S5)، حسب قاعدة جلسات الباك.

**القرارات (2026-12-12):** D112 ج: الحارس بيمنع إضافة سطر لأي قيد مرحّل زي العقد، والشاشات القديمة اللي بتكتب القيد وبعدين سطوره (فواتير البيع والشراء، مرتجع البيع، القروض، المرتبات) بتقع لحد موديولاتها · D113 أ: الـ migration بتمسح كل قيد ملوش رقم `JE-` بسطوره وبتفضّي روابط الفواتير ليه، والكود الجديد ملوش معاملة خاصة للقيود القديمة.

**الـ commits:** `60ac0c0` (الخطة والقرارات)، `6b5f1d6`، `908b3fc`، `3fd2455`، `08317a4`، `5f63c21`، `add47b5`، وcommit القفل. بلال وافق على القفل (2026-12-13).

### M3-S4 — فرونت: شجرة الحسابات وخانة الضريبة · خلص · 2026-12-13

**الهدف:** شاشة 39 «شجرة الحسابات» على `api/accounts` (العقد `Docs/docs/contracts/M3.md` §2.1)، وخانة «نسبة الضريبة ٪» في شاشة 75 (§1.7، §2.5)، ولينك الحساب في سجل التغييرات (§2.6). فيها بيتجرّب باك M3-S2 من الشاشة. «عرض الحركة» (كشف الحساب) في M3-S5 (D114).

**الـ business:** هشام يفتح الشجرة يلاقي كل حساب برصيده وبترتيب رقمي، والحسابات النظامية عليها قفل؛ يدوّر بـ «عهد» فيتفتح الطريق لـ «عهد المناديب»؛ يختار «النقدية والبنوك» ويضيف «البنك الأهلي · جاري» نوعه بنك فياخد كود `1.1.1.2` لوحده؛ يوقّف حساب مصروف رصيده صفر؛ ويغيّر نسبة الضريبة من بيانات الشركة.

**الوضع قبلها:** الباك جاهز (`AccountsController`)؛ سطر «شجرة الحسابات» من غير صلاحية وبيفتح «لسه بتتبني»؛ مفيش `AccountingPermissions` في الفرونت ولا route ولا `features/accounts`؛ شاشة 75 من غير خانة الضريبة فـ `vatRate` كان اختياري في الـ `PUT` مؤقتًا؛ `ChartOfAccounts` ملوش «افتح» في سجل التغييرات؛ تفاصيل الحساب مكانتش بتقول إمتى ينفع خزنة/بنك.

**اللي اتعمل:**
1. **الباك** (`056478f`): `AccountRules.AllowsCashOrBank` (على `KindAllowed`) + `AccountDetailDto.AllowsCashOrBank` في `AccountService.GetAsync` + test + سطر في العقد §2.1 (D116). وفي `c76e9d7`: `UpdateCompanyProfileRequest.VatRate` بقى `[Required]` و`CompanyProfileService.UpdateAsync` بطّل يحتفظ بالنسبة القديمة لو مجاتش (+ test في `CompanyVatRateTests`). اتنقل للجزء 6 عشان شاشة 75 متقعش بين الـ commits.
2. **الأساس** (`c76e9d7`، الملفات تحت `Frontend/sadat-erp/src/app/`): `AccountingPermissions` في `core/permissions/permission-codes.ts`؛ سطر «شجرة الحسابات» بـ `Accounting.Accounts.View` في `layout/nav/nav-items.ts`؛ route `accounts/chart` في `app.routes.ts`؛ `features/accounts/accounts.models.ts` و`accounts.service.ts`.
3. **الشجرة** (`features/accounts/chart-page.*` + `account-tree.ts`): الـ flat list بتتحول لشجرة من `parentId`؛ ▾/▸، «افتح الكل» / «اقفل الكل»؛ أول ما تفتح: الجذور مفتوحة + الطريق للحساب المختار؛ البحث على السيرفر في `?q=` والطريق للنتايج مفتوح والآباء اللي مش مطابقين باهتين؛ المختار في `?id=` (وأي اختيار من برّه، زي سجل التغييرات، بيفتح الطريق ليه)؛ قفل على النظامي؛ الموقوف باهت ومعاه «موقوف»؛ الرصيد من المليون «٢٫٨٤ مليون» والرقم كامل في الـ tooltip، والسالب أحمر؛ كيبورد (WAI-ARIA tree: فوق/تحت، Home/End، الشمال يفتح والـ يمين يقفل في العربي، Enter يختار).
4. **اللوحة:** الكود والاسم و«نظامي»/«موقوف»، الرصيد، النوع (مدين/دائن · أصول/…)، تحت إيه، خزنة/بنك، عدد الفرعي (و«بتتعمل لوحدها مع أصحابها»)، صاحبه لو حساب طرف، والـ `systemNote`. «تعديل الاسم» (modal بالاسمين، `features/accounts/account-modals.ts`) مقفول بسبب لو حساب طرف؛ «⋯» فيها «وقّف الحساب» بسؤال أو «رجّع الحساب»، والمقفول بسبب السيرفر (D115).
5. **الإضافة والتصدير:** «+ حساب فرعي» تحت المختار (D117) ومقفول بسبب لو مفيش اختيار أو `canAddChild: false`؛ الـ modal فيه «تحت: …» والاسمين، و«عادي / خزنة / بنك» لو `allowsCashOrBank` (D116)؛ بعد الإضافة toast بالكود والحساب الجديد بيتختار. «تصدير Excel / PDF» بالـ export dialog المشترك، اللي اتضافله `whole` (مفيش اختيار «الصفحة / الكل / المحددين» لأن الشجرة كلها ملف واحد) في `shared/export/export-dialog.ts`.
6. **الضريبة وسجل التغييرات:** خانة «نسبة الضريبة ٪» (مطلوبة، من 0 لـ 100، رقمين عشريين) جنب «البطاقة الضريبية» في `features/company/*`، مش بتأثر على معاينة الطباعة؛ `ChartOfAccounts` في `features/change-log/change-log-links.ts` ← `/accounts/chart?id=`.
7. 67 جملة إنجليزي في `locale/messages.en.xlf`.
8. **بعد تجربة بلال (2026-12-13):** كل السيناريوهات عدّت. طلب إن أنواع الحسابات متبقاش سايحة في بعض: كل جذر (أصول، خصوم، …) بقى بلوك لوحده بخط فاصل فوقه ومسافة، وكل صف فيه خط رأسي لكل مستوى فوقه (`TreeRow.guides` في `account-tree.ts`، `.guides`/`.guide` في `chart-page.scss`)، والمجموعة اللي تحت الحساب المختار ليها خط دهبي أعرض. زرار EN مقفول في الـ dev بقصد (كل لغة build لوحدها)، فالإنجليزي بيتجرّب على `npx ng serve --configuration=en --port 4401`.

**فروق عن الديزاين:** الكود بالنقط (D9)؛ «عرض الحركة» مش ظاهر لحد M3-S5 (D114)؛ زرار «تصدير» زيادة (العقد §2.1)؛ «⋯» في اللوحة (D115)؛ مفيش كارت «عرض الحركة بيفتح…» تحت اللوحة لحد M3-S5.

**التحقق:** باك build 0 errors و311/311؛ فرونت 295/295، `lint` نضيف، build عربي وإنجليزي. السيناريوهات في رد Claude يوم 2026-12-13 (`claude-reply/index.html`). داتابيز التطوير فيها حسابات نظامية بس (مفيش حسابات عملاء/موردين، والقيود فاضية بعد D113)، فالأرصدة كلها صفر وحساب الطرف بيتجرّب في M5/M6.

**القرارات (2026-12-13):** D114 أ: «عرض الحركة» مستخبي لحد M3-S5 · D115 أ: وقّف/رجّع في «⋯» في اللوحة · D116 أ: `allowsCashOrBank` في تفاصيل الحساب · D117 أ: الحساب الفرعي تحت المختار في الشجرة.

**الـ commits:** `8016a3e` (الخطة والقرارات)، `056478f`، `c76e9d7`، `c0c464c`، `005447f` (شكل الشجرة)، وcommit القفل. بلال جرّب كل السيناريوهات في المتصفح ووافق على القفل (2026-12-13).

**إزاي تتأكد تاني:** شغّل الباك (`dotnet run --project AlSadat-Seram.Api --launch-profile http`) والفرونت (`npx ng serve --port 4400`)، وافتح «الحسابات ← شجرة الحسابات»: دوّر، اختار «النقدية والبنوك» وضيف بنك، وقّف حساب ورجّعه، صدّر؛ وفي «بيانات الشركة» غيّر نسبة الضريبة. الإنجليزي على `npx ng serve --configuration=en --port 4401`.


### M3-S5 — فرونت: قيد اليومية وقايمة القيود وكشف الحساب · خلص · 2026-12-14 → 2026-12-15

**الهدف:** شاشة 38 «قيد يدوي جديد» على `api/journal-entries`، قايمة القيود، وصفحة «عرض الحركة» على `api/accounts/{id}/statement` (العقد `Docs/docs/contracts/M3.md` §2.2، §2.3، §2.6). فيها بيتجرّب باك M3-S3 من الشاشات.

**الـ business:** منى بتكتب قيد مصاريف شحن بـ 3 سطور، كارت «الميزان» بيوريها الفرق وهي بتكتب، تحفظه مسودة وترجعله، ولما يتوازن ترحّله فياخد `JE-`. هشام (معاه «عكس»▲) بيعكس قيد مرحّل بسبب فيتعمل قيد عكسي بتاريخ النهارده. المحاسب يفتح أي حساب من الشجرة ويشوف حركته برصيد متراكم ويصدّرها أو يطبعها A4.

**اللي اتعمل (الملفات تحت `Frontend/sadat-erp/src/app/`):**
1. **الأساس** (`852e403`): أكواد `Accounting.JournalEntries.*` في `core/permissions/permission-codes.ts`؛ «القيود اليومية» في الـ nav بـ `…View`؛ routes `accounts/journal`، `accounts/journal/new`، `accounts/journal/:id`، `accounts/statement/:id` (القايمة بتبدأ بأول الشهر، `firstOfMonth` في `shared/ui/date/days.ts`)؛ `features/journal/journal.models.ts` و`journal.service.ts`؛ `AccountsService.lookup/statement/printStatement`؛ `JournalEntries` في `change-log-links.ts`.
2. **`sr-combobox`** (`5a8d103`، `shared/ui/combobox`، D118): خانة بتدوّر على السيرفر وانت بتكتب (250ms)، CDK overlay، ARIA combobox/listbox، ↑/↓/Enter/Esc، Signal Forms، «✕» لو مش مطلوبة، رسالة «مفيش نتايج» و«ماقدرناش نجيب القايمة». هتتستخدم للعميل والمورد والمنتج في M5–M7.
3. **شاشة 38** (`903e665`، `features/journal/entry-page.*` + `journal-form.ts`): التاريخ (مش بعد النهارده)، نوع المرجع، رقم المرجع، البيان؛ السطور بسطرين فاضيين و«+ سطر جديد» لحد 200، الحساب بالـ combobox، كتابة مبلغ في ناحية بتفضّي التانية، المبالغ بالأرقام العربي أو الإنجليزي، الحساب بالقرش عشان الجمع ميغلطش؛ كارت الميزان بالفرق بس (D121)؛ «رحّل القيد» مقفول بسببه (صلاحية / أقل من سطرين / مش متوازن)؛ السطر الفاضي خالص مبيتبعتش؛ نقص الحساب أو المبلغ بيظهر من أول حفظ بس؛ أخطاء السيرفر على سطرها؛ 409 بيقول «حد غيّر القيد» ويحمّل الجديد؛ «امسح المسودة» بتأكيد؛ تحذير لو خرجت من غير حفظ. المرحّل والنظامي على نفس الصفحة للقراية (D119) بمين عمله ورحّله وإمتى ولينكات العكس، و«اعكس القيد» بسبب مطلوب (D110) أو مقفول بسبب السيرفر.
4. **قايمة القيود** (`ef2e969`، `features/journal/journal-list-page.*`، D108): فلاتر في الـ URL (التاريخ، الحالة، المصدر، نوع المرجع، الحساب بالـ combobox، البحث)؛ الرقم أو «مسودة» لينك للقيد؛ «غير متوازن» و«اتعكس»؛ «+ قيد جديد» و«تصدير» بصلاحياتهم؛ التصدير بيختار «قيد / سطر قيد» في كل سطر (`ExportChoice` جديد اختياري في `shared/export`).
5. **كشف الحساب** (`5aef990`، `features/accounts/statement-page.*`، D120): خانة تغيير الحساب، الفترة والصفحة في الـ URL، 4 كروت (أول المدة، المدين، الدائن، الأخير)، الجدول برصيد متراكم وعمود الحساب لو الحساب أب، رقم القيد لينك؛ تصدير Excel/PDF و«اطبع A4» (PDF في تاب جديد). وفي شاشة 39 زرار «عرض الحركة» ظاهر في اللوحة (خلص D114).
6. 140 جملة إنجليزي تقريبًا في `locale/messages.en.xlf`.
7. **D122 ب (بعد سؤال بلال «ليه مصروفات التشغيل مش ظاهر»، 2026-12-15):** «مصروفات تشغيل» حساب أب، والقيد على الفرعي بس. الباك (`23e2533`): `AccountService.LookupAsync` لو البحث طابق أب نشط (لحد 10) بيرجّع كمان الحسابات المسموحة اللي تحته، والأب سطر `isPostable: false` (`AccountRules.IsUnder` / `ParentsToShow` + 2 tests، العقد §2.4). الفرونت (`7e1628f`): `ComboboxOption.lockedReason` في `sr-combobox` (السطر رمادي بسببه «حساب أب · اختار حساب تحته»، مبيتختارش، والأسهم بتعدّيه)، و`AccountsService.choices` للخانات التلاتة.

**فروق عن الديزاين:** الكود بالنقط (D9)؛ القايمة والكشف مش في الديزاين (D108)؛ «امسح المسودة» و«اعكس القيد» وبيانات الترحيل زيادة؛ كارت الميزان مبيخمّنش السطر الغلط (D121).

**القرارات:** D122 ب (2026-12-15): البحث باسم الأب · D118 أ (2026-12-14): `sr-combobox` مشترك، وحساب لكل عميل/مورد/مندوب يفضل زي العقد · D119 أ · D120 أ · D121 أ (2026-12-13).

**التحقق:** بلال جرّب السيناريوهات في المتصفح ووافق (2026-12-15). باك build 0 errors و313/313؛ فرونت 324/324، `lint` نضيف، build عربي وإنجليزي. السيناريوهات في رد Claude يوم 2026-12-14 (`claude-reply/index.html`).

**إزاي تتأكد:** شغّل الباك والفرونت (4400)، وافتح «الحسابات ← القيود اليومية ← + قيد جديد»، اكتب قيد مش متوازن وشوف الكارت، احفظه مسودة، وازنه ورحّله، اعكسه، وبعدين افتح «شجرة الحسابات» ← الحساب ← «عرض الحركة».

### M4-S1 — تفصيص وعقد المنتجات والمخازن · خلص (بلال وافق على العقد) · 2026-12-15

**الهدف:** عقد `Docs/docs/contracts/M4.md` (ورق بس، مفيش كود) للشاشات 30–35: مصفوفة المخزون، والمنتجات والتصنيفات، وملف المنتج وكارت الصنف، والتحويل على التابلت، والجرد، والمخازن.

**الـ business:** أمين مخزن القاهرة يعمل تحويل `TR-0094` بـ 20 خلاط من السادات: الرصيد بيقل هناك ويزيد عنده بنفس التكلفة، وبيطبع الإذن، والسطر بيظهر في كارت الصنف برصيد متراكم. وآخر الشهر جرد `CNT-0013`: المخزن بيتقفل للحركة، يكتب الفعلي، والاعتماد بيظبط الرصيد ويعمل قيد تسوية على «فروقات الجرد».

**الوضع الحالي (قريته 2026-12-15):**
- `Products`: `Name` بس، مفيش إنجليزي ولا تصنيف ولا صورة، والحد الأدنى `TheSmallestPossibleQuantity`.
- `Store`: `StoreName` و`isDeleted` بس. `StoreService.DeleteStore` بينقل الرصيد بتكلفة صفر (C13) وبياخد المستخدم من الفرونت.
- `Stock.Quantity` decimal، وفي البيع والمعاينة int. التحويل (`StoreTransactionService`) من غير رقم ولا فحص مخزن مقفول، والمستخدم من الفرونت.
- مفيش سجل حركة غير التحويلات، ومفيش جرد. `Stock` بيتعدل مباشرة من الشراء والبيع والمخازن والتحويل.
- `ProductController` و`StockController` و`StoreController` و`TransactionController` على `[Authorize(Roles=…)]`، ومفيش كود صلاحية للمخازن.
- قاعدة التطوير فيها 0 منتجات و0 مخازن.

**اللي اتعمل:** `Docs/docs/contracts/M4.md`، ورق بس:
1. **§1 الجداول:** `ProductCategories` (مستوى واحد)، المنتج (اسمين، كود مبيتغيرش بعد أول حركة، تصنيف، صورة بـ `IAttachmentService`، `MinStockPerWarehouse`، `IsActive`)، `Warehouses` (اسمين، أمين، افتراضي واحد، حالة، والإيقاف بتحويل عادي يقفل C13)، `StockMovements` append-only بـ `BalanceAfter`، `IStockLedger` (الوارد بتكلفته، الصادر بالمتوسط، يرفض المخزن الموقوف واللي عليه جرد D127، وتنبيه الحد الأدنى)، التحويل `TR-` من غير قيد، الجرد `CNT-` بقيد تسوية على «فروقات الجرد»، الرصيد الافتتاحي (D125)، 6 أكواد `Inventory.*` (D123)، والكود القديم اللي بيتلمس (D124، D126).
2. **§2 الـ endpoints:** `api/products`، `api/product-categories`، `api/warehouses` (والإيقاف والرصيد الافتتاحي)، `api/stock/matrix` بالحالات و«متوزعة غلط»، `api/stock/card`، `api/stock-transfers`، `api/stock-counts`، قوايم الاختيار، سجل التغييرات، واللي بيتمسح (5 controllers وخدماتهم).
3. **§3 الرسايل** بالعربي والإنجليزي، و**§4 أربعتاشر نقطة مراجعة** (D128: بلال وافق على كلها أ).

**الـ commits:** `68a198b` (القرارات)، `5565dda` (§1)، `33e073c` (§2)، و§3–§4.

**إزاي تتأكد:** العقد في `Docs/docs/contracts/M4.md`. مفيش كود يتجرب.

**القرارات (2026-12-15):** D123 أ: موديول `Inventory` بستة شاشات صلاحيات، والتكلفة ورا `Stock.ViewCost`، والاعتماد وإيقاف المخزن ▲ · D124 ب: الكمية `decimal(18,3)` في كل مكان، والبيع والمعاينة بيتحولوا · D125 أ: الرصيد الافتتاحي باستيراد Excel لكل مخزن بالتكلفة وقيد على «أرصدة افتتاحية» · D126 أ: الشراء والبيع القديمين بيحرّكوا `Stock` عن طريق `IStockLedger` من M4-S3 · D127 ب: المخزن اللي عليه جرد شغال مبيقبلش أي حركة لحد الاعتماد أو الإلغاء، والفرق = الفعلي − الدفتري (بيغيّر سطر في ديزاين شاشة 34) · D128: نقط مراجعة العقد الأربعتاشر كلها أ (قرّب من الحد لحد 125٪، الكود مقفول بعد أول حركة، تصنيف مستوى واحد، المحاسب عرض + تكلفة والأمين بيعدّل، التكلفة بس اللي بتستخبى، ورقة عدّ عمياء، الاعتماد بعد عدّ الكل، اللي بدأ يعتمد، التحويل بيتأكد على طول، قوايم على شكلنا، الافتتاحي بتعديل المخازن، التنبيه للأمين، سطر الكوبون لحد M12، الجرد من غير صفحات).

### M4-S2 — المنتجات والتصنيفات والمخازن (باك) · خلص · 2026-12-16 → 2026-12-18

**الهدف:** العقد `Docs/docs/contracts/M4.md` §1.1–§1.5، §1.11، §2.1–§2.3، §2.8، §2.9: تصنيفات المنتجات، والمنتج باللغتين بتصنيف وصورة وحد أدنى، والمخزن بأمين وافتراضي وحالة، وصلاحيات `Inventory.*`.

**الـ business:** أمين المخزن بيعمل تصنيف «خلاطات» ومنتج `NL-200` بسعر 520 و8 نقط وحد أدنى 20 ويرفع صورته، ويعمل «مخزن المصنع · السادات» افتراضي بأمينه. المحاسب بيشوف من غير ما يعدّل. البيع والشراء بعدين بيختاروا الشغالين بس.

**الوضع الحالي:** `Products` بـ `Name` و`productCode` و`IsDeleted`؛ `Store` بـ `StoreName` و`isDeleted`؛ `Stock.StoreId` و`decimal(18,2)`؛ 5 controllers قديمة على `Roles` وخدماتهم.

**التعديلات المخططة (5 أجزاء):**
1. الجداول (`ProductCategories`، أعمدة `Products` الجديدة، `Stores` ← `Warehouses`، `Stock.WarehouseId` `decimal(18,3)`)، `InventoryPermissions` + الـ seed، `AuditAreas.Inventory`، migration، ومسح الكود القديم (D130).
2. `api/product-categories`.
3. `api/products` (الصورة، التصدير، الاستيراد).
4. `api/warehouses` من غير الإيقاف (D129).
5. قوايم الاختيار في `LookupsController`، حقول سجل التغييرات، tests.

**مش هنا:** `StockMovements`/`IStockLedger`/الافتتاحي/كارت الصنف و`int` ← `decimal` في البيع والمعاينة (M4-S3)؛ التحويل والجرد والمصفوفة وإيقاف المخزن (M4-S4).

**القرارات (2026-12-16):** D129 أ: إيقاف المخزن وتشغيله ومعاينة الإيقاف في M4-S4 مع التحويل · D130 أ: الـ 5 controllers والـ 6 خدمات القديمة بيتمسحوا في M4-S2.

**D131 أ (2026-12-18):** الاستيراد مبيعملش حاجة ناقصة. التصنيف اللي مش موجود في شيت المنتجات بيطلع سطر غلط (`Products.Import.UnknownCategory`)، والتصنيف الموقوف كمان (`ProductCategory.Inactive`)، فالتصنيف لازم يتضاف من تابه الأول. وأي استيراد بيشاور على منتج (زي الرصيد الافتتاحي في M4-S3) بيرفض المنتج اللي مش موجود.

**الجزء 3 — `api/products` (اتعمل 2026-12-18):**
- `AlSadat-Seram.Api/Controllers/ProductsController.cs` (جديد): القايمة، والتفاصيل، والإضافة، والتعديل، والإيقاف والتشغيل، والصورة (قراءة بـ `[Authorize]` بس، ورفع، ومسح)، والتصدير، والاستيراد (template / preview / import / errors). كل endpoint عليه صلاحية `Inventory.Products.*` بتاعته.
- `Infrastructure/Services/Inventory/ProductService.cs` + `IProductService` + `Application/DTOs/Inventory/ProductDtos.cs`: الكود بيتخزن upper-case وبيتقفل أول ما يبقى للمنتج سطر `Stock` أو سطر فاتورة (لحد ما `StockMovements` تيجي في M4-S3). التكلفة بتبقى `null` لمن مالوش `Inventory.Stock.ViewCost`. والتصنيف الموقوف مينفعش لمنتج جديد.
- الصورة لحد 2 ميجا (`Product.ImageTooLarge`، لأن رسالة `File.TooLarge` بتقول 10). الصورة الجديدة بتتضاف الأول وبعدين القديمة بتتمسح، فلو الرفع فشل الصورة القديمة بتفضل.
- `Infrastructure/Services/Inventory/ProductImportDefinition.cs` (جديد): بيضيف بس. الكود أو الاسم الموجود قبل كده، أو المتكرر في نفس الشيت، بيطلع سطر غلط. والتصنيف بيتقري بالاسم العربي أو الإنجليزي (D131).
- `Application/Common/ProductCodes.cs` و`StockLevels.cs`: قواعد الكود، وحالة الرصيد (نفد / حرج / قرّب، لحد 125% من الحد الأدنى / سليم).
- التصدير: نوع عمود جديد `ExportColumnKind.Quantity`، بيظهر `1,164` ولو فيه كسر بيظهر `12.5`.
- مفاتيح جديدة في `LocalizationResources`: `Common.NotNegative`، و`Product.ImageTooLarge`، و`Product.Status.*`، و`Products.Title`، و`Products.Column.*`، و`Products.Import.*`.
- Tests: `InventoryRulesTests` و`ProductImportDefinitionTests`. الـ build نجح والـ tests كلها عدّت (337/337).
- **التجربة:** الجلسة دي باك بس، فالتجربة هتبقى من شاشة 31 لما جلسة الفرونت بتاعة M4 تخلص.

**الجزء 4 — `api/warehouses` (اتعمل 2026-12-18):**
- `AlSadat-Seram.Api/Controllers/WarehousesController.cs` (جديد): `GET /api/warehouses?includeInactive=` (`…Warehouses.View`)، و`POST` (`…Create`)، و`PUT /{id}` (`…Update`).
- `Infrastructure/Services/Inventory/WarehouseService.cs` + `IWarehouseService` + `Application/DTOs/Inventory/WarehouseDtos.cs`:
  - القايمة: الافتراضي الأول وبعده بالاسم. `productCount` = الأصناف اللي رصيدها أكبر من صفر. `totalValue` بيبقى `null` لمن مالوش `ViewCost`.
  - أول مخزن بيتعمل بيبقى افتراضي لوحده. لما مخزن يبقى افتراضي، الافتراضي القديم بيتحفظ «مش افتراضي» الأول، في نفس الـ transaction، فالـ filtered unique index عمره ما بيشوف اتنين افتراضي. والـ `RowVersion` بيمنع اتنين يغيّروا الافتراضي في نفس اللحظة (409).
  - إنك تشيل الافتراضي ← `Warehouse.DefaultRequired`. مخزن موقوف تخليه افتراضي ← `Warehouse.Inactive`.
  - الأمين: مستخدم شغال، ومش ممسوح، ومش عميل ولا سبّاك (`Warehouse.InvalidKeeper`). الأمين بيتشيك بس لو اتغيّر، فأمين اتوقف بعد ما اتعيّن ميمنعش تعديل اسم المخزن.
- **مش هنا:** `canDeactivate` و`deactivateBlockedReason` و`runningCountId` في القايمة بييجوا مع الإيقاف والجرد في M4-S4 (D129). والرصيد الافتتاحي في M4-S3. واختيار الأمين (`lookups/users?purpose=keeper`) في الجزء 5.
- الـ build نجح والـ tests عدّت (337/337).

**الجزء 5 — قوايم الاختيار وسجل التغييرات (اتعمل 2026-12-18):**
- `LookupsController` (`[Authorize]` بس، لحد 50، و`includeId`): `GET /api/lookups/products?purpose=Sale|Purchase|Transfer|Any&search=&warehouseId=&includeId=`، و`GET /api/lookups/product-categories?includeId=`، و`GET /api/lookups/warehouses?purpose=Movement|Any&includeId=` (فيها `isMine` = أنا أمينه)، و`GET /api/lookups/users?purpose=Keeper&search=&includeId=` (فيها اسم الفئة).
- `Infrastructure/Services/Inventory/InventoryLookupService.cs` + `IInventoryLookupService` + `Application/DTOs/Inventory/InventoryLookupDtos.cs`. التحويل من غير `warehouseId` بيرجع 400 `Common.Required`. قايمة المنتجات بترجع دايمًا نفس الأعمدة (`sellingPrice` و`pointsPerUnit` و`isActive`، و`available` بس لو فيه مخزن).
- سجل التغييرات (§2.9): مكانش فيه حاجة تتعمل. `NameEn` و`IsActive` و`Status` بياخدوا الاسم العام (`Audit.Field.NameEn`، …)، وقيم `Audit.Value.WarehouseStatus.*` موجودة من الجزء 1.
- **اتجرّب على SQL Server:** test مؤقت (اتمسح) شغّل كل الاستعلامات الجديدة على قاعدة بيانات التطوير قراءة بس: قايمة المنتجات وتفاصيله، وقايمة المخازن، وقوايم الاختيار الأربعة بكل الأغراض. كلهم اتترجموا SQL واشتغلوا من غير أخطاء.
- الـ build نجح والـ tests عدّت (337/337).

**القفل (2026-12-18):** الـ commits: `f871578` (الجزء 1)، و`7a3b7ba` (2)، و`12822b9` (3 + D131)، و`531007e` (4)، و`615848f` (5). بلال أكد إن الـ build والـ tests عدّوا. **التجربة:** من الشاشات 31 و32 و35 في جلسة فرونت M4 (M4-S5)، لأن الجلسة دي باك بس.

### M4-S3 — دفتر حركة المخزون والرصيد الافتتاحي وكارت الصنف (باك) · خلص · 2026-12-18

**الهدف:** العقد `Docs/docs/contracts/M4.md` §1.5–§1.7، §1.10، §1.12، §2.3 (الافتتاحي)، §2.5: جدول حركات append-only، و`IStockLedger` اللي هو المكان الوحيد اللي بيغيّر `Stock`، والرصيد الافتتاحي بالاستيراد، وكارت الصنف.

**الـ business:** أمين المخزن بيرفع شيت الرصيد الافتتاحي لكل مخزن («`NL-200` · 24 قطعة · تكلفة 400») ← حركات + قيد واحد مدين «المخزون» دائن «أرصدة افتتاحية». المحاسب بيأكد فاتورة ← القطع بتطلع بمتوسط التكلفة وسطر بيتكتب في الكارت. الرصيد لو نزل تحت الحد، الأمين بيوصله إشعار. أي حد معاه `Inventory.Stock.View` بيشوف كارت الصنف ويطبعه ويصدّره.

**القرارات (2026-12-18):** D132 أ: قيد الرصيد الافتتاحي `SourceId` = رقم المخزن · D133 أ: كود المنتج بيتقفل بعد أول حركة أو أول سطر فاتورة، حتى المسودة.

**الجزء 1 — الجدول (`c8fb8a0`):**
- `Domain/Entities/StockMovement.cs` + `Domain/Enums/StockMovementType.cs` (التسع أنواع)، indexes (`ProductId`, `WarehouseId`, `Id`) و(`SourceType`, `SourceId`).
- `Infrastructure/Data/Interceptors/StockMovementGuardInterceptor.cs`: أي تعديل أو مسح لحركة بيرمي exception (500 ورجوع الـ transaction). متسجل في `Program.cs`.
- `JournalSourceType.OpeningStock = 14` (+ `Journal.Source.OpeningStock`).
- D124: الكمية `decimal(18,3)` في `SalesInvoiceItems` و`SalesInvoiceItemStoresQuantities` و`PreviewItems` و`PurchaseInvoiceItems` و3 DTOs. النقاط = floor(نقاط القطعة × الكمية).
- Migration `M4StockMovements`. Tests: `StockMovementGuardTests`.

**الجزء 2 — `IStockLedger` (`de26590`):**
- `Application/Services.contract/Inventory/IStockLedger.cs` + `Application/DTOs/Inventory/StockLedgerDtos.cs` + `Infrastructure/Services/Inventory/StockLedger.cs`.
- بيشيك كل السطور الأول على أرصدة متراكمة، فالـ batch المرفوض مبيغيّرش حاجة. بعدين: الوارد بتكلفته والمتوسط المرجّح، والصادر بالمتوسط الحالي. بيحفظ جوه transaction المتصل (من غير transaction ← exception).
- بيرفض: `Warehouse.Inactive`، `Warehouse.Counting` (ما عدا `CountDifference`؛ رقم الجرد في الرسالة بييجي في M4-S4)، `Stock.InsufficientQuantity`.
- إشعار `StockLow` مرة لكل نزول (`StockLevels.DroppedBelowMinimum`: من «قرّب/سليم» لـ «حرج/نفد») للأمين، ولو مفيش أمين لأصحاب `Inventory.Warehouses.Update`؛ بيفتح المنتج (`NotificationLinks.Product`).

**الجزء 3 — الخدمات القديمة (`c524436`):**
- `PurchaseInvoiceService` (الإضافة المتسكّنة ← `Purchase` بتكلفة السطر الصافية؛ المسح ← `Cancellation` بالمتوسط) و`salesInvoiceService` (التأكيد ← `Sale`، وتكلفة البضاعة المباعة من اللي رجع من الـ ledger؛ العكس ← `Cancellation` بتكلفة حركات البيع الأصلية). الـ ledger بييجي من `ServiceManager`. تأكيد البيع بطّل يصدّق «المتاح» اللي جاي من الفرونت.
- `Result<T>.FailureFrom` بينقل الفشل من نوع لنوع.
- `ProductService`: `OutSince` = يوم آخر حركة صفّرت الرصيد؛ قفل الكود = حركة أو سطر فاتورة (D133).
- **تنبيه:** الأماكن القديمة دي لسه بتقع عند كتابة القيد بتاعها (D112) لحد M6/M7؛ اللي اتغيّر هنا هو حركة المخزون بس.

**الجزء 4 — الرصيد الافتتاحي (`fdcc181`):**
- `IOpeningStockService`/`OpeningStockService` + `OpeningStockImportDefinition` (بيتعمل لكل مخزن). السطر الغلط: المنتج مش موجود (`Product.NotFound`) أو موقوف (`Product.Inactive`) أو عليه حركة في المخزن (`OpeningStock.HasMovements`) أو متكرر في الملف.
- التأكيد: القيد الأول (`JE-`، مدين 21 دائن 36، `SourceId` = المخزن) وبعده الحركات برقمه. لو كل التكاليف صفر: مفيش قيد و`SourceNumber` = «—».
- `WarehousesController`: `GET {id}/opening-stock/template`، `POST {id}/opening-stock/preview`، `POST {id}/opening-stock` (← `{ added, skipped, journalEntryNumber }`)، `POST {id}/opening-stock/errors`، كلهم بـ `Inventory.Warehouses.Update`. المخزن الموقوف أو اللي عليه جرد ← 409.
- Tests: `OpeningStockImportDefinitionTests`.

**الجزء 5 — كارت الصنف (`b922879`):**
- `AlSadat-Seram.Api/Controllers/StockController.cs` + `IStockCardService`/`StockCardService` + `Infrastructure/Printing/StockCardDocument.cs`.
- `GET /api/stock/card` (`…Stock.View`): من غير فترة = الشهر الحالي؛ `openingBalance`/`closingBalance` من `BalanceAfter`؛ السطور بالـ `Id`؛ `document.kind` (`StockTransfer` للتحويل، `JournalEntry` للافتتاحي)؛ `unitCost` = `null` من غير `ViewCost`.
- `GET /api/stock/card/print` (A4، لحد 5000، من غير تكلفة) و`GET /api/stock/card/export` (`…Stock.Export`، عمود التكلفة بيتشال من غير `ViewCost`).
- `PrintTemplate.StockCard = 4`، `DocumentType.StockCard = 11`، `PrintContext.FormatQuantity`، ومفاتيح `StockCard.*` و`StockMovement.Type.*`.

**اتجرّب على SQL Server:** test مؤقت لكل جزء (اتمسح بعد ما عدّى) شغّل الكود الحقيقي على قاعدة التطوير جوه transaction ورجّعها: المتوسط المرجّح والصادر بالمتوسط، والرفض من غير ما يتغيّر حاجة، والمخزن الموقوف، والـ guard، والإشعار، والاستيراد الافتتاحي كله لحد القيد، والكارت والطباعة والتصدير. الـ build من غير errors والـ tests 350/350.

**التجربة:** الجلسة باك بس، فالتجربة من الشاشات 32 و35 في جلسة فرونت M4.

**للفرونت (M4-S5):** `journal.models.ts` و`journal-list-page.ts` لسه مش عارفين مصدر `OpeningStock`.

**القفل (2026-12-18):** الـ commits: `070f57c` (الخطة + D132/D133)، و`c8fb8a0` (1)، و`de26590` (2)، و`c524436` (3)، و`fdcc181` (4)، و`b922879` (5). الـ build من غير errors والـ tests 350/350 على جهاز بلال (Claude شغّلهم بطلبه). **التجربة:** من الشاشات 32 و35 في جلسة فرونت M4 (M4-S5)، لأن الجلسة دي باك بس.

### M4-S4 — التحويل والجرد والمصفوفة وإيقاف المخزن (باك) · خلص · 2026-12-18

**الهدف:** العقد `Docs/docs/contracts/M4.md` §1.4 (الإيقاف)، §1.8، §1.9، §2.3، §2.4، §2.6، §2.7.

**الـ business:** أمين مخزن السادات بيحوّل 24 خلاط للقاهرة ← `TR-0001` وإذن مطبوع وإشعار لأمين القاهرة. الجرد بيقفل المخزن، وبعد العدّ المدير بيعتمد ← حركات «فرق جرد» وقيد تسوية. المصفوفة بتوري كل منتج في كل مخزن بحالته. وإيقاف مخزن بينقل كل اللي فيه لمخزن بديل بتكلفته (بيقفل C13).

**القرارات (2026-12-18):** D134 أ: الست أجزاء في الجلسة دي · D135 أ: قفل صف المخزن بين الحركات وبدء الجرد · D136 ب: إشعار «مستني الاعتماد» مرة واحدة للجرد · D137 أ: مسح جداول التحويل القديمة وعمل جداول جديدة.

**الجزء 1 — التحويلات (`88e6a15`):**
- `StockTransfer`/`StockTransferLine`، migration `M4StockTransfers` (بتمسح `StoresTransaction` و`transactionProducts`)، `IStockTransferService`/`StockTransferService`، `StockTransfersController` (قايمة، تفاصيل، إضافة).
- الخروج والدخول بنفس التكلفة في batch واحد، والنقص بيرجع لكل سطر بالمتاح، والرقم `TR-` مبيضيعش لو اترفض. إشعار `StockTransferReceived` لأمين المخزن المستقبل. مفيش قيد ولا إلغاء.

**الجزء 2 — إذن التحويل (`8c0d411`):** `StockTransferDocument` A4 بخانتين توقيع ومن غير تكلفة، `GET /api/stock-transfers/{id}/print`.

**الجزء 3 — إيقاف المخزن وتشغيله (`0ea79ca`)، بيقفل C13:**
- `WarehousesController`: `GET {id}/deactivate-preview`، `POST {id}/deactivate`، `POST {id}/activate`. الإيقاف = تحويل واحد بكل الرصيد (حتى المنتج الموقوف) بتكلفته، وبعده `Inactive` من غير أمين. المخزن الفاضي مش محتاج بديل.
- `WarehouseLocks` (D135): الـ ledger بياخد shared lock على صف المخزن، والجرد والإيقاف exclusive.
- حالة المخزن بطّلت تتسجل كحقل في سجل التغييرات: الإيقاف والتشغيل أحداث.

**الجزء 4 — الجرد (`cc7466a`):**
- `StockCount`/`StockCountLine`، migration `M4StockCounts` (جرد شغال واحد لكل مخزن بـ unique index)، `StockCountRules`، `IStockCountService`/`StockCountService`، `StockCountsController`: قايمة، تفاصيل، بدء، حفظ السطور، إضافة منتج، إلغاء بسبب.
- رقم الجرد الشغال بقى في كل رسالة `Warehouse.Counting`، و`runningCountId` في قايمة المخازن. إشعار `StockCountReady` مرة واحدة للجرد (D136).

**الجزء 5 — الاعتماد والملفات (`7a9d3e6`):**
- `POST {id}/approve`: حركة `CountDifference` لكل فرق + قيد واحد بالصافي بين «فروقات الجرد» (42) و«المخزون» (21)، والمخزن يرجع شغال. صافي = صفر ← مفيش قيد.
- `IStockCountFileService`: `GET {id}/sheet` (ورقة عدّ عمياء)، `GET {id}/export` (الجرد أو الفروقات)، و`import/template`، `import/preview`، `import`، `import/errors`.
- محرك الاستيراد: `ImportRowDto.Note` للصف السليم («هيتغير من 58 لـ 60»)، و`Import.TooManyDecimals` (هنا وفي الرصيد الافتتاحي).

**الجزء 6 — المصفوفة (`95bb376`):** `GET /api/stock/matrix` و`/export`، `StockMatrixService` + `StockMatrixRules`. فلتر المنتجات مشترك مع قايمة المنتجات (`ProductQueries.Matching`)، ومعادلة المتوسط `StockMovementCalculator.AverageCostAfter`.

**اتجرّب على SQL Server:** برنامج مؤقت بره الـ repo شغّل الخدمات الحقيقية على قاعدة مؤقتة (اتمسحت): 105 فحص من غير فشل، ومنهم التزامن: الجرد والإيقاف بيستنوا الحركة الشغالة، وبدئين مع بعض واحد بس بينجح، واعتمادين مع بعض واحد بس بينجح. والـ API نفسه اشتغل على قاعدة مؤقتة والـ endpoints الجديدة ردّت 401 من غير دخول. **متجربش:** الـ endpoints بالـ HTTP بمستخدم داخل (الصلاحيات الفعلية)، فده من الشاشات. الـ build من غير errors والـ tests 380/380.

**قاعدة التطوير:** الـ migrations التلاتة بتوع M4 (`M4StockMovements` لو مش متطبقة، و`M4StockTransfers` و`M4StockCounts`) بيتطبقوا لوحدهم أول ما الـ API يشتغل.

**التجربة:** الجلسة باك بس؛ السيناريوهات من الشاشات 30 و33 و34 و35 في فرونت M4.

**للفرونت:** أنواع الإشعارات 10 و11 ولينكاتها (`StockTransfer`، `StockCount`) مش في `me.models.ts`/`profile-preferences.ts`؛ ومصدر القيد `OpeningStock` لسه مش معروف هناك؛ و`note` في صف الاستيراد محتاج يظهر في شاشة المراجعة.

**القفل (2026-12-18):** بلال وافق على القفل. تحديث حزمتين الأمان (NU1903 `Microsoft.Bcl.Cryptography`، NU1902 `Microsoft.AspNetCore.Identity.EntityFrameworkCore`) أول حاجة في الجلسة الجاية، في commit لوحده.

### M4-S5 — فرونت: المنتجات والتصنيفات وملف المنتج · خلص · 2026-12-18

**الهدف:** الشاشات 31 و32 على عقد `Docs/docs/contracts/M4.md` §2.1، §2.2، §2.5.

**الـ business:** أمين المخزن بيعمل تصنيف ومنتج بصورته أو يستورد شيت منتجات. وأي حد معاه `Inventory.Stock.View` بيفتح ملف المنتج ويشوف رصيده في كل مخزن وكارت الصنف، ويطبعه.

**التعديلات المخططة (8 أجزاء):** 1. حزم الأمان · 2. الأساس (الأكواد، القايمة الجانبية، الـ routes، مصدر `OpeningStock`، نوعين الإشعارات) · 3. تاب التصنيفات · 4. قايمة المنتجات · 5. لوحة المنتج والصورة · 6. الاستيراد · 7. ملف المنتج وكارت الصنف · 8. سجل التغييرات والترجمة والـ tests والتسليم.

**القرارات (2026-12-18):** D138 أ: صور المنتجات بتظهر في القايمة؛ المتصفح بيصغّرها قبل الرفع (800px)، و`GET /api/products/{id}/image` برّه حد الـ 100 طلب (لسه بـ login) · D139 أ: Claude بيعمل داتا تجربة بالـ API على قاعدة التطوير.

**مش هنا:** «حوّل لمخزن تاني» مخفي لحد M4-S7؛ لينكات `StockTransfer`/`StockCount` مع شاشاتها؛ سطر الكوبون لحد M12.

**الجزء 1 — حزم الأمان:** كل حزم Microsoft من `10.0.15` لـ `10.0.16` (و`dotnet-ef`)، و`Microsoft.Bcl.Cryptography` `10.0.16` سطر صريح في `Infrastructure.csproj`. بيقفل CVE-2026-136581 وCVE-2026-133289 وCVE-2026-128145. فحص الثغرات نضيف، والـ build 0 errors والـ tests 380/380.

**الأجزاء 2–8 (`61b69d6`) — اللي اتعمل فعلًا** (تحت `Frontend/sadat-erp/src/app/`):
- `features/products/products-page`: القايمة (بحث، تصنيف، حالة، في الـ URL)، وتاب التصنيفات على `?tab=categories`، والتصدير، و«⋯» تعديل/وقّف/رجّع. `product-categories`: إضافة وتعديل في نفس السطر.
- `product-drawer` + `product-form`: لوحة الإضافة والتعديل. الكود بيتقفل بسببه بعد أول حركة. المنتج بيتحفظ الأول وبعده الصورة؛ لو الصورة فشلت المنتج بيفضل محفوظ والرسالة بتقول كده. «احفظ وضيف تاني» بيسيب التصنيف. القفل بيسأل لو فيه كلام مكتوب.
- `products-import-page`: على `ImportFlow` زي المناطق. `product-actions`: المشترك بين القايمة وملف المنتج.
- `product-file-page` + `stock-card-table`: كارت لكل مخزن (`?warehouse=`)، وكارت الصنف بالفترة (الشهر الحالي)، وصف «رصيد أول المدة» في أول صفحة، وطباعة وتصدير. التكلفة بتظهر مع `Inventory.Stock.ViewCost` بس. رقم القيد لينك؛ رقم التحويل من غير لينك لحد شاشته.
- مشترك: `shared/products/` (تحميل الصور وقت ما تظهر، وتصغيرها لـ 800px)، `shared/export/open-pdf.ts`، `shared/text/numbers.ts`، و`leave` في `DialogHeader`.
- كمان: مصدر القيد `OpeningStock`، ونوعين الإشعارات 10/11، ولينكات سجل التغييرات للمنتج والتصنيف.
- باك: `[DisableRateLimiting]` على `GET /api/products/{id}/image` (D138)، ولسه بـ login.

**زيادة عن التصميم:** زرار «وقّف المنتج/رجّع المنتج» في ملف المنتج جنب «عدّل المنتج».

**الفحص:** الفرونت 339/339 test، والـ lint نضيف، والـ build باللغتين. الباك 0 errors و380/380. كارت الصنف وطباعته اتجربوا بالـ API على الداتا التجريبية.

**الداتا التجريبية (D139):** `NL-200` و`SF-110`، ومخزني السادات والقاهرة، ورصيد افتتاحي `JE-0002`، وتحويل `TR-0001`، بحساب `stockManager`.

**تتأكد إزاي:** شغّل الباك (5036) والفرونت (4400)، وافتح `/stores/products` ← «خلاط نايل»: السادات وارد 80 وصادر 24 والرصيد 56، والقاهرة 24.

**القفل (2026-12-18):** بلال جرّب الشاشات ووافق (`ok`). الـ commits: `0713c03` (الجزء 1)، و`61b69d6` (2–7)، و`1e088f5` (8). build وtests اتعادوا وقت القفل: الباك 0 errors و380/380، والفرونت 339/339. الجاية M4-S6.

### M4-S6 — فرونت: مصفوفة المخزون والمخازن · خلص · 2026-12-19

**الهدف:** الشاشات 30 و35 على عقد `Docs/docs/contracts/M4.md` §1.10، §2.3، §2.4.

**الـ business:** المصفوفة بتوري كل منتج في كل مخزن بحالته، وبتقول «محتاج شراء» ولا «محتاج تحويل». وشاشة المخازن بتضيف مخزن وتعدّله وترفع رصيده الافتتاحي وتوقفه بنقل رصيده لمخزن بديل.

**التعديلات المخططة (6 أجزاء):** 1. الأساس (الأكواد، القايمة الجانبية، الـ routes، سجل التغييرات، `rows` في `createListQuery`) · 2. كروت المخازن والإضافة والتعديل · 3. الإيقاف والتشغيل · 4. الرصيد الافتتاحي · 5. المصفوفة · 6. التصدير والترجمة والـ tests والتسليم. مفيش تعديل في الباك.

**القرارات (2026-12-18):** D140 أ: الإيقاف والرصيد الافتتاحي جوه «⋯» على كارت المخزن · D141 أ: خانة بحث فوق المصفوفة (مش في الديزاين) · D142 أ: Claude بيضيف داتا تجربة بالـ API على قاعدة التطوير.

**مش هنا:** «تحويل بين مخزنين» ولينك الجرد الشغال لحد M4-S7.

**اللي اتعمل فعلًا (`0b6be6b`)** (تحت `Frontend/sadat-erp/src/app/`):
- `features/warehouses/`: `warehouses-page` (الكروت، و«الموقوفة كمان» على `?inactive=true`)، و`warehouse-modal` (الاسمين، والأمين بـ `sr-combobox`، والافتراضي مقفول بسببه)، و`deactivate-modal` (المعاينة، والمخزن البديل، وبعدها رقم التحويل و«اطبع الإذن»)، و`opening-stock-page` على `/stores/warehouses/:id/opening-stock` (بيعرض رقم القيد في الآخر).
- `features/stock/stock-matrix-page`: الفلاتر والصفحة في الـ URL، والخانة بتفتح `/stores/products/{id}?warehouse=`. من غير `Inventory.Products.View` الخانات من غير لينك.
- مشترك: `pageOf` في `createListQuery`، و`pinned` لعمود الجدول، و`doneNote` في `sr-import-flow`، و`whole` في `sr-export-button` (الشكل بس؛ الأعمدة من السيرفر)، و`countWarehouses`.
- القايمة الجانبية بأكواد `Inventory.Stock.View` و`Inventory.Warehouses.View`، ولينك المخزن في سجل التغييرات.

**مختلف عن الديزاين:** خانة البحث (D141)، و«⋯» على الكارت (D140)، ونص تنبيه الأمين (ممكن يبقى أمين لمخزن تاني).

**الفحص:** الفرونت 352/352 test، والـ lint نضيف، والـ build باللغتين. الباك متغيّرش.

**D142 متنفذش:** إضافة الداتا محتاجة login بكلمة مرور الـ seed، ودي محتاجة إذن بلال. الداتا الموجودة والسيناريوهات كفّوا.

**تتأكد إزاي:** شغّل الباك (5036) والفرونت (4400)، وافتح `/stores/warehouses`: ضيف مخزن، وارفعله رصيد افتتاحي من «⋯»، وبعدين أوقفه ← رقم `TR-` وإذن. وافتح `/stores/stock` ← الألوان، و«محتاج شراء/تحويل»، والخانة بتفتح كارت الصنف.

**القفل (2026-12-19):** بلال جرّب الشاشات ووافق (`ok`). الـ commits: `0b6be6b` (الأجزاء 1–6)، و`4aa4cfe` (التوثيق). build وtests اتعادوا وقت القفل: الباك 0 errors و380/380، والفرونت 352/352. الجاية M4-S7.

### M4-S7 — التحويل بين مخزنين (تابلت) · خلص · 2026-12-19

**الهدف:** الشاشة 33 على عقد `Docs/docs/contracts/M4.md` §1.8، §2.6، ومعاها القايمة والتفاصيل.

**الـ business:** أمين المخزن بينقل بضاعة من مخزنه ويطبع الإذن. قاعدة بلال (2026-12-19): مينفعش أمين مخزن يسحب لنفسه من مخزن غيره؛ بتبقى طلب لأمين المخزن المصدر والأدمن. ده بيغيّر D128 («بيتأكد على طول») ومحتاج شغل باك.

**الوضع الحالي:** `POST /api/stock-transfers` بينفّذ لأي حد معاه `Inventory.Transfers.Create` من أي مخزن. ومحرك الموافقات بيحدد مين يقرر بالصلاحية بس، مش بمخزن معيّن.

**القرارات (2026-12-19):** D143 أ: القايمة والتفاصيل مع الشاشة · D144 أ: تغيير «من» بيسيب السطور ويقرا المتاح تاني · D145 أ: نفس إطار السيستم على التابلت. D146 أ: أمين المصدر أو صاحب `Inventory.Transfers.Approve`▲، واحد يكفي · D147 أ: من غير حجز · D148 ب: اللي بيوافق يقدر يقلّل الكميات (لحد صفر للسطر، ومش أكتر من المطلوب).

**الجزء 1 — الباك (خلص):**
- جدولين `StockTransferRequests` و`StockTransferRequestLines` (migration `M4StockTransferRequests`)؛ الحالة والسبب على `ApprovalRequests` (النوع `StockTransfer = 9`، التاب `StockTransfers = 6`).
- `ApprovalService`: النوع يقدر يسمح لمستخدم من غير الصلاحية يقرر طلبات بعينها (`IApprovalHandler.DecidableWithoutPermission`)، و`ApproveWithAsync` بيمرّر اللي الموافق غيّره. كمان رسايل الفشل بقت شايلة قيمها (كانت `{0}`).
- `POST /api/stock-transfers` بيرجّع 403 `Transfer.NeedsApproval` من مخزن مش بتاعك. وجديد: `GET/POST /api/stock-transfers/requests`، و`GET …/requests/{id}`، و`POST …/requests/{id}/approve`.
- **الفحص:** 0 errors و392/392. والدورة كلها اتجربت على قاعدة مؤقتة واتمسحت: المنع، والطلب، ومين بيشوفه ومين بيوصله إشعار، والموافقة بكمية أقل، والرصيد اللي اتسحب قبل الموافقة (بيترفض وبيفضل مستني)، وسحب الطلب.

**الأجزاء 2–6 — الفرونت (`6fa9e5f`، مستني تجربة بلال)** (تحت `Frontend/sadat-erp/src/app/`):
- `features/transfers/transfer-page` على `/stores/transfers/new`: من مخزني (أو مع `Approve`▲) بيحوّل على طول ويفتح الإذن؛ من مخزن غيري بيبعت طلب بسبب. `?from=` و`?product=` بيجهّزوا الشاشة. بعد رفض السيرفر السطور بتفضل والمتاح بيتقرا تاني.
- `transfers-page` (القايمة و«طلباتي» على `?tab=requests`)، و`transfer-details-page` (الطباعة تاني)، و`request-modal` (الموافقة بالكميات، وسحب الطلب).
- مركز الموافقات: تاب «تحويل بضاعة»، و«راجع ووافق» بيفتح `request-modal`. الموافقة الجماعية بتوافق بالكميات المطلوبة كاملة.
- لينكات: المصفوفة، وملف المنتج، ورقم التحويل في كارت الصنف. وطباعة الإذن بقت في `TransfersService` بس.
- مشترك: `quantityOf`، و`countItems`، و`countUnits`.

**الفحص:** الفرونت 366/366 test، والـ lint نضيف، والـ build باللغتين. الـ migration اتطبقت على قاعدة التطوير. الشاشات متجربتش في المتصفح لسه.

**تتأكد إزاي:** خلّي `Stock Manager` أمين القاهرة، وابعت بيه طلب من السادات من `/stores/transfers/new`، ووافق عليه بحساب super_admin بكمية أقل من مركز الموافقات ← التحويل بيتعمل بالكمية الأقل.

**تعديل D149 (2026-12-19، طلب بلال):** الموافق يقدر يبعت أكتر من المطلوب لحد المتاح في المخزن المصدر. اتشال `TransferApprovalRules.IsValidApproved`، والكمية بتتراجع بـ `Quantities.IsValidCount`، والمتاح بيتراجع وقت النقل في `IStockLedger`. الفرونت 367/367 والباك 385/385.

**تعديل D150 (2026-12-19، طلب بلال):** المخزن ليه أكتر من أمين بنفس الحقوق.
- جدول `WarehouseKeepers` بدل `Warehouse.KeeperUserId`؛ الـ migration `M4WarehouseKeepers` بتنقل الأمين الحالي قبل ما تشيل الخانة.
- `WarehouseService` بياخد `keeperUserIds`، وتغيير الأمناء بيتسجل بالأسماء (`Audit.WarehouseKeepersChanged`). التحويل والطلبات والتنبيهات بتشوف كل الأمناء (`WarehouseKeeperQueries`). اتشال `TransferApprovalRules`.
- الفرونت: إضافة وشيل أمناء في `warehouse-modal`، وأساميهم على الكارت وفي رسالة الإيقاف.
- **الفحص:** الباك 0 errors و380/380، والفرونت 368/368. والدورة كلها على قاعدة مؤقتة واتمسحت: نقل الأمين القديم، وأمينين بيحوّلوا ويشوفوا نفس الطلب، والتنبيهات للاتنين، وشيل أمين، والإيقاف، والرجوع للـ migration القديمة.

**القفل (2026-12-19):** بلال جرّب الشاشات ووافق (`s7 ok`). الـ commits: `47e68d4` (الباك)، `6fa9e5f` (الفرونت)، `92747a8` (D149)، `e795cca` (D150). على `e795cca`: الباك 0 errors و380/380، والفرونت 368/368.

### M4-S8 — الجرد · خلص · 2026-12-19

**الهدف:** الشاشة 34 على عقد `Docs/docs/contracts/M4.md` §1.9 و§2.7.

**الـ business:** أمين المخزن بيعدّ البضاعة ويقارنها بالدفتري، والمسؤول يعتمد فالرصيد يتظبط وقيد التسوية يتسجل. المخزن مقفول لأي حركة من البدء للاعتماد أو الإلغاء (D127).

**الوضع الحالي:** الباك خلص في M4-S4، بس أي حد معاه `Inventory.StockCounts.Create` يقدر يجرد أي مخزن. ومفيش شاشة.

**القرارات (2026-12-19):** D151 أ: أمناء المخزن أو صاحب `Inventory.StockCounts.Approve`▲ بس يبدأوا ويعدّوا ويلغوا · D152 أ: العدّ بيتحفظ لوحده بعد الخروج من الخانة، والسطور اللي اتغيرت بتتبعت مع بعض.

**اللي اتعمل:**
- **الباك (`c002feb`):** `WarehouseKeeperQueries.MayCountAsync` في البدء والعدّ والإضافة والاستيراد والإلغاء ← 403 `StockCount.NotAllowed`، و`canCount` في رد الجرد. من غير migration.
- **الفرونت (`6cae3f0`)، `features/stock-counts/`:** القايمة (`stock-counts-page`)، البدء (`start-count-modal`)، الشاشة 34 (`stock-count-page`)، الحسابات والدمج مع السيرفر (`count-sheet.ts`، بنفس تقريب `StockCountRules`)، والاستيراد (`stock-count-import-page`).
- **الحفظ (D152):** ثانية بعد الخروج من الخانة، والسطور مع بعض، والطلبات ورا بعض. لو فشل المكتوب بيفضل مع «حاول تاني». `saveBeforeLeavingGuard` بيحفظ الباقي قبل الخروج، وبيسأل بس عن اللي متحفظش.
- **مشترك:** عمود «هيحصل إيه» في مراجعة الاستيراد (`ImportRow.note`)، و`countOf`، ولينكات من كارت المخزن وكارت الصنف. «الجرد» في القايمة الجانبية بقى بصلاحيته.

**الفحص:** الباك 0 errors و380/380، والفرونت 379/379، والـ lint والـ build باللغتين. دورة الجرد كلها على قاعدة مؤقتة واتمسحت. الشاشات متشافتش في المتصفح من Claude.

**تتأكد إزاي:** ابدأ جرد القاهرة من `/stores/count` بأمينه، عدّ، واعتمد بـ super admin: الرصيد يبقى الفعلي، والقيد `JE-` يفتح من الجرد.

**القفل (2026-12-19):** بلال جرّب الشاشات ووافق (`s8 ok`).

### M5-S1 — تفصيص وعقد العملاء والموردين والسبّاكين والولاء · خلص (بلال وافق على العقد) · 2026-12-19

**الهدف:** عقد `Docs/docs/contracts/M5.md` (ورق بس) للشاشات 26–29 و74 والجزء الأساسي من 46، وقرار D11.

**الوضع الحالي:** رصيد النقاط ليه مصدرين (`Distributor_Merchant_Agent.Balance` و`PointTransactions`)، وحركة النقاط من غير سبب ولا مستند، والسبّاك متقسم بين `Plumbers` و`AspNetUsers`، والعميل مفتاحه رقم المستخدم. الجداول فاضية على قاعدة التطوير.

**القرارات (2026-12-19، كلها أ):** D11 محفظة + دفتر حركات · D153 `Customers` برقم خاص · D154 أرصدة أول التشغيل باستيراد Excel وقيد واحد · D155 التابات اللي متبنتش مخفية · D156 `Sales.Customers` و`Purchases.Suppliers` و`Loyalty.Plumbers` مع `ViewBalance` · D157 إيقاف العميل بيقفل دخوله.

**اللي اتعمل:** `Docs/docs/contracts/M5.md`، ورق بس: الجداول والصلاحيات (§1)، الـ endpoints (§2)، الرسايل (§3)، و12 نقطة مراجعة (§4).

**حاجات طلعت من قراءة الكود وغيّرت العقد:**
- محرك الترحيل بيرفض أي قيد على حساب موقوف، فإيقاف العميل أو المورد مبيقفلش حسابه في الشجرة (بيعدّل M3 §2.4)، وإلا التحصيل منه هيقف.
- القيد النظامي لازم ليه `SourceId`، فقيد الأرصدة الافتتاحية بياخد رقم الحساب الأب.
- `PUT /api/me` بيطلب إيميل حقيقي، والعميل معندوش؛ فبقى اختياري للعميل والسبّاك.
- تأكيد نفس ملف الأرصدة مرتين في نفس اللحظة كان هيضاعف الديون، فالحفظ بياخد قفل ويفحص تاني.

**إزاي تتأكد:** العقد في `Docs/docs/contracts/M5.md`، ونقط المراجعة في §4. مفيش كود يتجرب.

**القفل (2026-12-19):** بلال وافق على العقد كله (D158، الـ12 نقطة أ). الـ commit: `a308fe3`.

### M5-S2 — العملاء والموردين (باك) · خلصت · 2026-12-19

**الهدف:** العقد `Docs/docs/contracts/M5.md` §1.1–§1.3، §1.5، §1.9، §2.1، §2.2، §2.6، §2.7، ما عدا النقاط والاستيراد (M5-S3، D159 ب).

**اللي اتعمل:**
1. **الصلاحيات والموبايل** (`2d0215a`): `SalesPermissions`، `PurchasesPermissions`، و`Application/Common/PhoneNumbers.cs` (تنضيف الرقم، موبايل، موبايل أو أرضي، ونص البحث).
2. **الجداول** (`73b5ddb`): `Customers` و`Suppliers` الجديد، migration `M5CustomersSuppliers` (بترفض تشتغل لو الجداول القديمة فيها صفوف)، `SalesInvoices.CustomerId` و`Previews.CustomerId`، `Accounts.UserId` اتمسح، وindex على `journalEntriesDetails (AccountId)` بيخدم الأرصدة.
3. **العملاء والموردين** (`abf0adb`، الأجزاء 3 و4 و5 في commit واحد لأن الاتنين بيشتركوا في نفس الملفات):
   - `CustomersController` + `CustomerService`: قايمة، ملف، إضافة، تعديل، إيقاف وتشغيل، `phone-owner`، كشف حساب بطباعته وتصديره، وتصدير القايمة.
   - `SuppliersController` + `SupplierService`: نفس الشكل، وفوق القايمة عدد الموردين واللي علينا ليهم.
   - المشترك في `Infrastructure/Services/Parties/PartyQueries.cs`.

**السلوك:**
- إضافة العميل (مستخدم + حساب + عميل + سطر في السجل) في transaction واحدة. 4 إضافات بنفس الموبايل في نفس اللحظة: واحدة بتنجح و3 بيرجعوا 409.
- كلمة المرور الأولى بتمشي مع الموبايل أو الاسم المتصلّح طول ما العميل مدخلش ولسه مغيّرهاش؛ الكلمة المؤقتة من الأدمن بتفضل.
- من غير `ViewBalance`: الرصيد والإجمالي `null`، فلتر الرصيد 403، وعمود الرصيد بيتشال من التصدير.
- الإيقاف بينادي كود شاشة المستخدمين نفسه، فبيظهر في سجل التغييرات سطرين: واحد في «العملاء» وواحد في «المستخدمين». الحساب في الشجرة بيفضل شغال.

**تعديل في Identity:** `RequireUniqueEmail` كان بيرفض أي حفظ لمستخدم من غير إيميل، حتى تسجيل الدخول. بقى مكانه `OptionalEmailUserValidator`: الإيميل مش بيتكرر لو مكتوب، وإجباري لكل الأنواع ما عدا العميل والسبّاك. و`PUT /api/me` بقى الإيميل فيه اختياري ليهم، واسم الدخول بيمشي مع الموبايل.

**اتمسح:** `DistAndMerchController`، `SupplierController`، `DistributorsAndMerchantsService`، `SupplierService` القديم، `TreeAccountsService`، وواجهاتهم والـ DTOs. وزيادة عن العقد: `ExcelReaderService` و`ExcelDtos` لأن محدش بقى بيستخدمهم.

**اتلمس من الموجود:** `ChangeLogService` (اسم قيمة الـ enum في الأحداث بيتترجم)، `AccountService` (فحص التكرار بقى في `SqlErrors.IsUniqueViolation`)، `MeService`، `Program.cs`.

**إزاي اتأكدنا:** build 0 errors و457 test. الـ migration اشتغلت على قاعدة فاضية وعلى نسخة من قاعدة التطوير. كل الخدمات اتجربت على النسخة بـ test مؤقت اتمسح (إضافة، تعديل، قيد، كشف، طباعة، تصدير، إيقاف، `/me`، ومن غير صلاحية الرصيد). والـ API اشتغل على النسخة: كل المسارات الجديدة موجودة وبترد 401 من غير دخول. **متجربش:** طلب حقيقي بدخول مستخدم؛ ده بيتجرب مع الشاشات في M5-S4 وM5-S5 (2026-12-12). الـ migration بتتطبق على قاعدة التطوير أول ما الـ API يشتغل (D20).

### M5-S3 — السبّاكين ودفتر النقاط والاستيراد (باك) · خلصت · 2026-12-20

**الهدف:** العقد `Docs/docs/contracts/M5.md` §1.4، §1.6–§1.9، §2.1 (النقاط)، §2.3، §2.4.

**اللي اتعمل (المسارات من `BACKEND`):**
1. **المحافظ والدفتر** (`99a034e`): `LoyaltyPermissions`، `LoyaltyWallets` و`LoyaltyLedgerEntries`، و`ILoyaltyLedger` هو الوحيد اللي بيغيّر الرصيد ومبيسمحش بالسالب. `LoyaltyLedgerGuardInterceptor` بيمنع تعديل أو مسح الحركات. migration `M5Loyalty`.
2. **السبّاك الجديد** (`6b30fc6`): جدول `Plumbers` واحد، `Previews.PlumberId`، وmigration `M5Plumbers` (بتقف لو الجداول القديمة فيها صفوف). تأكيد فاتورة البيع وإلغاؤها بقوا بالدفتر. اتمسح `PointTransactions` و`PlumberController` والخدمة والـ DTOs القديمة.
3. **`api/plumbers`** (`a9f7d7e`): `PlumberService`، «اعمله حساب»، و`PlumberAccountSync` بيخلي السبّاك وحسابه متطابقين لو اتعدّل من شاشته أو من المستخدمين أو من `/me`.
4. **النقاط** (`cc04f5f`): `GET /api/{customers,plumbers}/{id}/points`، و`points` في قايمة العملاء وملفهم وتصديرهم.
5. **الاستيراد** (`5fad86b`): عملاء وموردين وسبّاكين. الأعمدة المشتركة في `PartyImport.cs` والمدن في `PartyRegions.cs`. محرك الاستيراد بقى يدعم عمود بقايمة كلمات ثابتة (`ImportField.OptionKeys`) وبيطلع dropdown في النموذج.
6. **الأرصدة الافتتاحية** (`9021e60`): `OpeningBalanceService` و`OpeningBalanceImportDefinition`، قيد واحد `JournalSourceType.OpeningBalance`، وبيتعكس من شاشة القيود.
7. **قفل الحساب الأب** (`c11fc2c`): وهو بيضيف حسابات جوه transaction. اتصال التطوير شغال بـ MARS، وEF ساعتها مفيهوش savepoints، فإعادة المحاولة القديمة مكنتش مضمونة.

**القياس (جهاز بلال):** استيراد 1000 عميل = 25 ثانية، منهم 17 تشفير كلمات مرور. 5000 = 113 ثانية. مراجعة 5000 كانت 18 ثانية وبقت أقل من ثانية بعد ما استعلام الموبايل اتقسم اتنين. أرصدة 4000 عميل = 7 ثواني.

**إزاي اتأكدنا:** build 0 errors و552 test. كل الـ migrations اشتغلت على قاعدة فاضية. الخدمات اتجربت على قاعدة تجربة بـ tests مؤقتة اتمسحت: 4 إضافات بنفس الموبايل في نفس اللحظة (واحدة بتنجح)، المزامنة من الناحيتين، تأكيد نفس ملف الأرصدة مرتين مع بعض (قيد واحد)، وعكس القيد.

**متجربش:** طلب حقيقي بدخول مستخدم (مع الشاشات في M5-S4 لحد M5-S6)، وتأكيد وإلغاء فاتورة بيع فعلية على قاعدة بيانات؛ شاشات الفواتير القديمة بتقف أصلًا عند القيد لحد M7 (D112). الـ migrations هتتطبق على قاعدة التطوير أول ما الـ API يشتغل (D20).

### M5-S4 — العملاء وملف العميل (فرونت) · خلص، بلال جرّبه · 2026-12-22

**الهدف:** شاشتين 26 و27 واستيراد العملاء وأرصدتهم (74)، على العقد `Docs/docs/contracts/M5.md` §2.1 و§2.4 و§2.5.

**اللي اتعمل (الفرونت من `Frontend/sadat-erp/src/app/`):**
1. **باك** (`e676d46`): `GET /api/lookups/general-discounts` في `LookupsController` و`LookupService`، بصلاحية إضافة أو تعديل عميل، عشان حساب عميل ميقراش الخصم العام.
2. **القايمة** (`features/customers/customers-page.*`): بحث وفلاتر في الـ URL وتصدير. تغيير المحافظة بيشيل المدينة. الرصيد وفلتره بـ `ViewBalance`.
3. **اللوحة** (`customer-drawer.*`، `customer-form.ts`، `customer-actions.ts`): إضافة وتعديل، وإيقاف بسبب، وتشغيل. الخروج من خانة الموبايل بينادي `phone-owner` و«افتح ملفه» بيفتح في تاب جديد. النوع مبيبدأش باختيار جاهز.
4. **الملف** (`customer-file-page.*`): كشف الحساب، حركة النقاط، البيانات، وكارت «النقاط الشهر ده». المشترك للجلسات الجاية: `features/accounts/party-statement.*` (المورد) و`features/loyalty/points-history.ts` (السبّاك).
5. **الاستيراد**: `customers-import-page.ts` و`opening-balances-page.ts`. `sr-import-flow` بقى بياخد محتوى `srImportReview` فوق المراجعة (الإجماليات).
6. **الربط:** لينك العميل من سجل التغييرات ومن شجرة الحسابات، ومصدر «أرصدة افتتاحية» في فلتر القيود، و`shared/text/phone.ts` بنفس قواعد `PhoneNumbers`.

7. **بعد تجربة بلال (2026-12-22):** «زفتي» في الملف كانت بتترفض لأن المسجل «زفتى». `PartyRegions` بقى يقبل الحروف اللي بتتلخبط (`NameMatching.Fold`) بعد ما ميلاقيش تطابق حرفي. والنموذج وملف الأخطاء فيهم قوايم من قاعدة البيانات: `ImportList` و`IImportDefinition.ListsAsync`، و`ExcelImportWriter` بيكتبها في شيت مخفي `Lists`، والمدينة بتتبع المحافظة. شغالة في العملاء والموردين والسبّاكين، والمناطق (المحافظة بس). `IImportService.Template` بقت `TemplateAsync`. باك 557 test، والقوايم اتجربت في Excel.

**مخفي لحد موديوله (D155):** الفواتير، المرتجعات، «عمر الدين»، «فاتورة جديدة»، «سند قبض»، «تحويل نقاط».

**إزاي اتأكدنا:** باك build 0 errors و552 test؛ فرونت 397 test وlint وproduction build بالعربي والإنجليزي. بعد المراجعة: كشف حساب العميل بـ «لحد» من غير «من» بيبدأ من أول شهر «لحد» بدل ما السيرفر يرفضه (398 test). الـ migrations بتاعة M5 اتطبقت على قاعدة التطوير. **متجربش:** أي طلب بدخول مستخدم؛ ده في تجربة بلال.

**إزاي تتأكد:** سيناريوهات التجربة في صفحة الرد: `/sales/customers` على `http://127.0.0.1:4400`.

### M5-S5 — الموردين وملف المورد (فرونت) · خلص، بلال جرّبه · 2026-12-22

**الهدف:** شاشتين 28 و29 واستيراد الموردين وأرصدتهم، على العقد `Docs/docs/contracts/M5.md` §2.2 و§2.4. الباك جاهز من M5-S2 وM5-S3، ومتغيرش فيه حاجة.

**اللي اتعمل (من `Frontend/sadat-erp/src/app/`):**
1. **القايمة** (`features/suppliers/suppliers-page.*`): بحث، فلاتر المحافظة والمدينة والحالة، «علينا ليهم بس»، وتصدير. السطر اللي فوق (العدد وإجمالي علينا) على كل الموردين مهما كانت الفلاتر. القايمة بتفتح من غير فلتر، والتصميم راسمه شغال.
2. **اللوحة** (`supplier-drawer.*`، `supplier-form.ts`، `supplier-actions.ts`): إضافة وتعديل، والأرضي بكود المحافظة مقبول (`isMobileOrLandline` في `shared/text/phone.ts`). الإيقاف والتشغيل بتأكيد من غير سبب.
3. **الملف** (`supplier-file-page.*`): كشف الحساب والبيانات. من غير `ViewBalance` مفيش مبالغ ولا كشف حساب.
4. **الربط:** لينك المورد من سجل التغييرات ومن شجرة الحسابات. وكشف حساب الشجرة (`statement-page.ts`) بـ «لحد» من غير «من» بيبدأ من أول شهر «لحد».
5. **الاستيراد** (D161): `suppliers-import-page.ts` و`supplier-balances-page.ts` بإجمالي علينا ولينا قبل التأكيد.

`RegionChoice` اتنقل من العملاء لـ `shared/regions/region-choice.ts` عشان الاتنين بيستخدموه.

**القرارات:** D160 b، D161 a. **مخفي لحد موديوله (D155):** فواتير الشراء، المرتجعات، سندات الصرف، «بيورّد»، «آخر فاتورة»، «مشتريات السنة»، «أكتر حاجة بنشتريها منه».

**إزاي اتأكدنا:** فرونت 413 test وlint وproduction build بالعربي والإنجليزي. **متجربش:** أي طلب بدخول مستخدم؛ ده في تجربة بلال.

**إزاي تتأكد:** سيناريوهات التجربة في صفحة الرد: `/purchases/suppliers` على `http://127.0.0.1:4400`. بلال جرّبها وتمام (2026-12-22).

### M5-S6 — السبّاكين (فرونت + endpoint) · خلص، بلال جرّبه · 2026-12-23

**الهدف:** قايمة السبّاكين (مش في الديزاين)، والجزء الأساسي من شاشة 46، واستيراد السبّاكين (74)، على العقد `Docs/docs/contracts/M5.md` §2.3 و§2.4.

**القرارات:** D162 a (الحساب بزرار من الملف)، D163 b (حسابات للمتحددين من القايمة).

**الباك:** `POST /api/plumbers/accounts` بـ `Loyalty.Plumbers.Update`، لحد 500 سبّاك: `PlumberService.CreateAccountsAsync`، و`PhoneLogins.UsedAsync` بيشوف الأرقام المستخدمة مرة واحدة. قاعدة الرفض بقت في مكان واحد (`AccountRefusal`) للواحد وللمجموعة. مفيش `migration`.

**الفرونت (من `Frontend/sadat-erp/src/app/`):**
1. **القايمة** (`features/plumbers/plumbers-page.*`): بحث، محافظة، مدينة، الحساب، الحالة، وتصدير. التحديد بيطلّع «اعملهم حسابات»، واللي متعملهمش بيظهروا بأسبابهم.
2. **اللوحة والإجراءات** (`plumber-drawer.*`، `plumber-form.ts`، `plumber-actions.ts`): الاسم والموبايل بس إجباريين. الإيقاف بسبب لو ليه حساب، وبتأكيد بس لو ملوش.
3. **الملف** (`plumber-file-page.*`): «اعمله حساب» (مقفول بسببه لو مينفعش)، البيانات، وحركة النقاط.
4. **الاستيراد** (`plumbers-import-page.ts`).
5. **الربط:** الـ routes، `LoyaltyPermissions`، القايمة الجانبية، سجل التغييرات، و«+ مستخدم جديد» للعميل والسبّاك (`shared/list/open-new.ts`، `?new=1`). العميل كان لازم يتفتح في M5-S4.

**مخفي لحد M12 (D155):** المعاينات، الكوبونات، الهدايا، النجوم، التسويات، «لو اتصل وسأل»، «بيشتغل مع»، «ابعت رسالة»، وشريط «كام نقطة ويطلع كوبون».

**إزاي اتأكدنا:** باك build 0 errors و561 test؛ فرونت 425 test وlint وproduction build بالعربي والإنجليزي. الحسابات الجماعية اتجربت على قاعدة مؤقتة اتمسحت: 200 حساب في حوالي 5 ثواني، والموقوف واللي ليه حساب واللي رقمه مستخدم اترفضوا بأسبابهم. بلال جرّب الشاشات بدخول مستخدم وأكّد إنها تمام. **Commit:** `da8b361`.

**إزاي تتأكد:** سيناريوهات التجربة في صفحة الرد: `/loyalty/plumbers` على `http://127.0.0.1:4400`.

## M6 — المشتريات

### M6-S1 — التفصيص والعقد · خلص، بلال وافق على العقد · 2026-12-23

**الهدف:** الاتفاق على قواعد الشراء وكتابة `Docs/docs/contracts/M6.md`. مفيش كود.

**الـ business:** مسودة بفاتورة المورد الورقية ← تأكيد واستلام في مخزن (مخزون + قيد + إشعار لأمين المخزن) ← مرتجع، أو إلغاء بموافقة وبقيد عكسي. الشاشات 22–25، ومعاهم التفاصيل وقايمة المرتجعات (مش مرسومين).

**الوضع الحالي:** `Infrastructure/Services/PurchaseInvoiceService.cs`: مفيش مسودة، والإضافة بتقف عند حارس القيود المرحّلة (D112)؛ التعديل مبيحركش القيد ولا المخزون (C5)؛ الحذف بيمسح القيد (C10)؛ الضريبة داخلة في التكلفة؛ مفيش رقم ولا تاريخ لفاتورة المورد؛ `SettledStatus` الافتراضي = `Settled` حتى من غير مخزن. قاعدة التطوير فيها صفر فواتير شراء.

**القرارات (بلال، 2026-12-23):**
1. D15 أ: المشتريات الأول.
2. D164 ب: رقم `PUR-` وقت التأكيد بس، والمسودة بتتمسح فعليًا.
3. D165 أ: فرق السعر عن المتوسط على حساب «فروقات مرتجعات الشراء».
4. D166 أ: التأكيد ▲ مش عند أي فئة من البداية.
5. D167 أ: M6-S3 اتقسمت، فجلسات M6 بقت 7.
6. D168: رقم فاتورة المورد اختياري، والمتكرر تنبيه مش منع.
7. D169: الفاتورة تتسكّن على أكتر من مخزن، والناقص يتصلح بتعديل المسودة.

**اللي اتعمل:** `Docs/docs/contracts/M6.md` (الجداول، الحساب، التأكيد، الإلغاء، المرتجع، الصلاحيات، الـ endpoints، الرسايل)، و6 نقط مراجعة في §4 (D170–D173). ونموذج شغال لشاشة المرتجع: `Docs/docs/ui/added/PurchaseReturn.html`. مفيش كود. **Commit:** `afaacef` واللي بعده.

**قاعدة جديدة في `CLAUDE.md`:** بعد أي كود، الرد فيه كل ملف اتغير وسببه، عشان بلال يراجعه.

### M6-S2 — الجداول والمسودة (باك) · خلصت · 2026-12-23

**الـ business:** المحاسب يسجّل فاتورة المورد مسودة، يعدّلها أو يمسحها، ويشوف كل الفواتير. مفيش مخزون ولا قيد بيتحرك هنا.

**اللي اتعمل (العقد §1.1–§1.4، §1.9، §2.1، §2.2، §2.6، §2.9، §2.11):**
1. **الجداول:** `PurchaseInvoices`، `PurchaseInvoiceLines`، `PurchaseInvoiceReceipts` (`Domain/Entities/Purchases`، `PurchaseConfiguration.cs`)، و migration `M6PurchaseInvoices` بتقف لو الجداول القديمة فيها صفوف. صلاحيات `Purchases.Invoices` (7 أكواد؛ `Confirm`▲ و`Approve`▲ من غير فئة، D166).
2. **الحساب:** `PurchaseTotals` (الأرقام) و`PurchaseDraftRules` (الرفض) في `Application/Common`، pure.
3. **المسودة والقايمة:** `PurchaseInvoicesController` + `PurchaseInvoiceService` + `PurchaseInvoiceQueries`: قايمة بملخصها، تصدير، إضافة، تعديل بـ `rowVersion`، مسح، تنبيه رقم المورد، آخر أسعار.
4. **الاستيراد:** `PurchaseLineImportDefinition`، بيقرا بس ومبيحفظش.
5. **الموردين:** `GET /api/lookups/suppliers` في `ISupplierService.LookupAsync`.
6. **اتمسح:** `PurchaseInvoiceController`، `IPurchaseInvoiceContract`، `PurchaseInvoiceService` و`PurchaseInvoiceDtos` القدام، `PurchaseInvoicePdfDocument`، الـ entities القديمة، و enum `PurchaseInvoivceStoresStatus`.

**اللي اتغير عن العقد (اتعدل فيه):** توزيع قروش خصم الفاتورة، الأربع حالات مبيتداخلوش في الملخص، آخر سعر بيتجاهل الهدايا، 3 رسايل جديدة، وحدث `Audit.PurchaseDraftEdited`.

**معروف:** مسح مسودة بيكتب سطرين في السجل: حدث باسم المورد، وسطر المسح العام بتاع `[Audited]` من غير مرجع لأن المسودة ملهاش رقم.

**إزاي اتأكدنا:** build 0 errors و618 test. الـ migration اشتغلت على قاعدة التطوير مع تشغيل الـ API، والخدمة كلها اتجربت عليها بـ test مؤقت جوه transaction اتلغت (اتمسح بعدها، ومفيش صفوف فضلت). مسكت غلطة: `page` و`pageSize` كانوا متبدلين في القايمة. الـ endpoints من غير دخول بترد 401؛ التجربة بالدخول مع شاشات M6-S5.

### M6-S3 — التأكيد والإلغاء والتفاصيل (باك) · خلصت · 2026-12-23

**الـ business:** المدير يوزّع الفاتورة على المخازن ويأكدها، فالبضاعة تدخل والدين يتسجل للمورد في نفس اللحظة. ولو الفاتورة غلط، تتلغي مباشرة أو بطلب موافقة. وأمين المخزن يشوف اللي داخل مخزنه من غير أسعار.

**اللي اتعمل (العقد §1.5، §1.6، §1.8، §2.3–§2.5):**
1. **الحساب:** `PurchaseReceiving` في `Application/Common`، pure، والمعاينة والتأكيد بيستخدموه هو نفسه.
2. **التأكيد:** `PurchaseConfirmationService`: `confirm-preview` مبيكتبش حاجة، و`confirm` بيقفل صف الفاتورة وبعدها رقم `PUR-` وحركات وقيد وإشعارات في transaction واحدة.
3. **الإلغاء:** `PurchaseCancellationService` (مباشر وجوه الموافقة)، و`PurchaseCancelRequests.cs` فيه إرسال الطلب والـ handler بتاع مركز الموافقات.
4. **التفاصيل وإذن الاستلام:** `PurchaseInvoiceDetailsService`.
5. **حساب جديد** `5.7` «فروقات مرتجعات الشراء» (`PurchaseReturnDifferences = 43`)، بيتضاف للقاعدة الموجودة مع أول تشغيل للـ API. نوع إشعار `PurchaseReceived = 12`. مفيش migration.

**اللي اتغير عن العقد (اتعدل فيه):** القروش الباقية بتروح للي خسر أكتر في التقريب مش لأكبر نصيب؛ رسالة `Purchase.CancelInsufficient` بدل `Stock.InsufficientQuantity` عشان تقول «اعمل مرتجع»؛ الإلغاء المباشر بيترفض لو فيه طلب مستني؛ `Purchase.HasReturns` و`canReturn` مع M6-S4. وسجل التعديلات مبقاش بيكتب تغيير `Status` لأن الحدث بيقوله.

**إزاي اتأكدنا:** build 0 errors و630 test. الدورة كلها اتجربت بـ commit حقيقي على نسخة مؤقتة من قاعدة التطوير (اتمسحت بعدها): المعاينة طابقت النتيجة، تأكيدين في نفس اللحظة واحد بس نجح، الرفض مبيحرقش رقم، إلغاء بمكسب وبخسارة، وموافقة على طلب بعد ما البضاعة نقصت اترفضت والطلب فضل مستني. الـ API اشتغل على النسخة والـ endpoints من غير دخول ردّت 401. التجربة بالدخول مع شاشات M6-S5.

### M6-S4 — المرتجع والطباعة وملخص المورد (باك) · خلصت · 2026-12-23

**الـ business:** بضاعة طلعت تالفة أو غلط، فالمحاسب يجهّز مرتجع على الفاتورة، والمدير يأكده: البضاعة تطلع من المخازن، والمبلغ يتخصم من دين المورد. ولو المورد رفض، المرتجع يتلغي والبضاعة ترجع. وكل ورقة من دول بتتطبع.

**اللي اتعمل (العقد §1.7، §2.7–§2.10):**
1. **الجداول:** `PurchaseReturns` و`PurchaseReturnLines`، والرقم `RET-P-`. الـ migration `M6PurchaseReturns` بتضيف بس.
2. **الحساب:** `PurchaseReturning` في `Application/Common`، pure: آخر كمية من السطر بتاخد باقي قيمته وضريبته، فمجموع المرتجعات = الفاتورة بالقرش.
3. **المسودة والتأكيد:** `PurchaseReturnService`، و`PurchaseReturnChecks` فيه الفحص اللي بيستخدمه الحفظ والمعاينة والتأكيد وزرار «أكّد».
4. **القايمة والتفاصيل وإذن الصرف:** `PurchaseReturnReadService` و`PurchaseReturnQueries`.
5. **الإلغاء:** `PurchaseReturnCancellationService` (مباشر وجوه الموافقة) و`PurchaseReturnCancelRequests.cs`.
6. **تكملة M6-S3:** فاتورة عليها مرتجع مؤكد مبتتلغيش (`Purchase.HasReturns`)، و`canReturn` وقايمة المرتجعات في تفاصيلها.
7. **الطباعة:** `PurchasePrintService` و`PurchaseDocuments.cs`: فاتورة، إذن استلام، مرتجع، إذن صرف.
8. **المورد:** `SupplierPurchasesService`: ملخص الملف، وعمودين «بيورّد» و«آخر فاتورة» في القايمة والتصدير.
9. **المشترك اللي طلع من M6-S3:** `PurchaseHistory`، `PurchaseEntryPreview`، `PurchaseExportFilters`.

**اللي اتغير عن العقد (اتعدل فيه):** حفظ المسودة بيعمل نفس فحص التأكيد؛ `PurchaseReturn.CancelPending`؛ سببين قفل `NothingLeft` و`NoStock`؛ التكلفة وفرقها مخفيين عن اللي معندوش `Confirm` ولا `ViewCost`؛ `Returns.View` بيفتح قايمة اختيار المورد؛ عمودين المورد في التصدير كمان.

**إزاي اتأكدنا:** build 0 errors و708 test. الدورة كلها اتجربت بـ commit حقيقي على نسخة مؤقتة من قاعدة التطوير (اتمسحت بعدها): الـ migration، المعاينة = القيد، تأكيدين لنفس المسودة ومرتجعين لنفس الكمية في نفس اللحظة واحد بس نجح، الرفض مبيحرقش رقم، 3 مرتجعات مجموعهم 3,648 = الفاتورة، فرق بخسارة وبمكسب، إلغاء بطلب ومباشر، والورق اتفتح واتبص عليه. **متجربش:** الدخول بمستخدم حقيقي، والتصدير لملف، والطباعة بالإنجليزي، وإلغاء مرتجع بعد ما المتوسط اتغير.

### M6-S5 — قايمة فواتير الشراء والمسودة (فرونت، شاشتين 22 و23) · خلصت · 2026-12-24

**الـ business:** المحاسب يفتح «فاتورة شراء جديدة»، يختار المورد، يكتب سطور الورقة أو يستوردها من Excel، ويحفظ مسودة. والمدير يشوف في القايمة كام مسودة مستنية وبكام.

**اللي اتعمل (`Frontend/sadat-erp/src/app/features/purchase-invoices/`):**
1. **شاشة 22** `purchase-invoices-page`: 4 كروت بتفلتر بالحالة، بحث وفلاتر في اللينك، تصدير، تعديل ومسح المسودة.
2. **شاشة 23** `purchase-form-page` على `/purchases/invoices/new` و`/purchases/invoices/{id}/edit`: المورد ورصيده، السطور، خصم السطر والفاتورة، الضريبة، والحساب لحظي.
3. **الحساب** `purchase-totals.ts`: نفس قواعد `PurchaseTotals` في الباك، بـ `bigint` بالقرش.
4. **تنبيهات مبتمنعش:** سعر أعلى من آخر مرة، رقم مورد متكرر (D168)، منتج في أكتر من سطر (D170).
5. **استيراد السطور** `lines-import-dialog`: قراية ومراجعة، والسليم بيتضاف للفاتورة من غير حفظ.
6. **الصلاحيات:** لينكات المشتريات والأزرار والمسارات بصلاحياتها.
7. **المشترك:** `sr-kpi` بقى ينفع زرار فلتر (`pressed`)، `ModalService` بقى فيه `wide`، `sr-import-upload` فيه `maxRows`، `sr-import-review` فيه `errorsFile`، و`countLines`.
8. **باك:** `GET /api/lookups/vat-rate`.

**اللي اتغير عن العقد (اتعدل فيه):** `GET /api/lookups/vat-rate` جديد: الفاتورة بتبدأ بنسبة الشركة، والمحاسب معندوش صلاحية بيانات الشركة.

**اللي اختلف عن التصميم:** مكان رقم المسودة «مسودة» (D164)؛ رقم المورد اختياري (D168)؛ الفترة خانتين (D105)؛ أزرار التأكيد والاستلام والمرتجع مخفية لحد شاشاتها (D155)؛ خصم السطر معاه اختيار ٪ أو ج.م؛ الملاحظة خانة تحت المنتجات.

**إزاي اتأكدنا:** 451 test فرونت و708 باك، lint، وbuild للغتين. الشاشتين والاستيراد اتشافوا في المتصفح ببيانات تجريبية (مش من الـ API). **متجربش:** الدورة على الـ API بمستخدم داخل، لأن الدخول محتاج بلال.

**إصلاح من تجربة بلال (2026-12-24):** أي خصم على سطر أو على الفاتورة كان بيترفض 400: الشاشة بتبعت `discountType` بالاسم (`Percent` / `Amount`)، والـ DTO كان بيقرا رقم بس. اتضاف `JsonStringEnumConverter<DiscountType>` على الحقلين في `PurchaseInvoiceDtos.cs`، واختبار بيقرا الـ JSON نفسه (710 test باك).

**إزاي بلال يتأكد:** السيناريوهات في صفحة الرد: مسودة جديدة، التنبيهات، التعديل، الاستيراد، الفلاتر، المسح، الصلاحيات.

### M6-S6 — تفاصيل الفاتورة، التأكيد والاستلام، الإلغاء (فرونت + جزء باك صغير) · مستني تجربة بلال

**من تجربة بلال لـ M6-S5:** اللي معاه «عرض» بس مكانش يقدر يفتح المسودة، وعايزه يشوف منتجاتها من غير أسعار (D174 أ).

**الباك (`1364a93`):** كود `Purchases.Invoices.ViewPrices`، و`PurchasePrices.CanSee` هو المكان الوحيد اللي بيقرر. من غيره المبالغ بترجع `null` في القايمة والكروت والتفاصيل والمرتجعات وإجمالي السنة في ملف المورد، وعمود الصافي يختفي من التصدير، والطباعة محتاجة `Policy.PurchasePrices`. اللي بيكتب أو يأكد أو يوافق بيشوف الأسعار من غير الكود. فئة «محاسب» بتاخده عند تشغيل الـ API. من غير migration. العقد §1.9.

**الواجهة (`2cf4475`):**
- `/purchases/invoices/:id` صفحة التفاصيل (مش في التصميم)، لكل فاتورة وأولها المسودة: المنتجات، الحساب، المورد وورقته، المخازن وأذونها، القيود، ومين عمل إيه. كل صف في القايمة بيفتحها.
- الإلغاء من صفحة التفاصيل: صاحب `Approve`▲ يلغي على طول بسبب، وصاحب `Update` يبعت طلب.
- `/purchases/invoices/:id/confirm` شاشة 24: مخزن واحد بضغطة، أو «وزّع على أكتر من مخزن» بخانة لكل سطر في كل مخزن. السيرفر بيحسب قبل وبعد والقيد (`confirm-preview`). الزرار مقفول بسببه طول ما فيه كمية من غير مخزن.
- `/purchases/invoices/:id/receipts/:warehouseId` إذن الاستلام من غير أسعار ومن غير صلاحية؛ السيرفر بيسمح لأمين المخزن ولصاحب «عرض».
- «أكّد واستلم» في القايمة و«احفظ وأكّد» في المسودة، ولينكات من الموافقات وسجل التغييرات وكارت الصنف، وصف في تفضيلات الإشعارات.

**اختلف عن التصميم/العقد:** الإلغاء في التفاصيل مش في «⋯» القايمة؛ أسماء الأمناء بتظهر بعد اختيار المخزن؛ مفيش مخزن مختار من الأول؛ المنتج المكرر ليه صف لكل سطر في التوزيع؛ مفيش عمود «سعر الشراء» في جدول قبل وبعد. صفحة الإشعارات لسه M13، فأمين المخزن بيوصل للإذن من كارت الصنف.

**التحقق:** 725 اختبار باك، 482 واجهة، lint وbuild للغتين. الشاشات اتشافت ببيانات تجريبية (غامق وفاتح وموبايل وإنجليزي)؛ التشغيل على الـ API الحقيقي على تجربة بلال. الخطوات: اعمل مسودة ← «احفظ وأكّد» ← اختار مخزن ← أكّد ← راجع المخزون والقيد ← ألغي بسبب؛ وبمستخدم «عرض» بس افتح مسودة واتأكد إن مفيش أي مبلغ.

