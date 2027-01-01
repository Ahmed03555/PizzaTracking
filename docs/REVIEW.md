# مراجعة وتحسين PizzaTracking (Senior .NET review)

## التقييم العام
البنية كويسة: CQRS بـ MediatR (Command/Query منفصلين، Validation وCache وTelemetry كـ behaviors)، Controllers رفيعة،
Domain فيه state machine، القراءة AsNoTracking + projection. **مفيش N+1 واضح** في الكود الأصلي.
ملاحظة Clean Architecture: طبقة Application معتمدة على EF Core (`DbSet`)، وده اختيار عملي مقبول، ومغيرتوش.

## مشاكل لقيتها واتصلحت
| # | المشكلة | الأثر | الحل |
|---|---|---|---|
| 1 | طلبين refresh بنفس التوكن في نفس اللحظة الاتنين بينجحوا | ثغرة أمنية | compare-and-swap ذري |
| 2 | HybridCache من غير backplane مع 3 نسخ API | السواق بيترفض، أو يبعت لوكيشن بعد التسليم | الدليفري النشط من Redis بس؛ TTL المنيو دقيقة |
| 3 | دبل كليك على إنشاء الأوردر أو سباقات unique index | 500 | 409 |
| 4 | Geocoding البطيء بيعطل حفظ اللوكيشن (starvation) | تأخير تحت الضغط | مسارين Fast/Slow في الـ queue |
| 5 | pageNumber ضخم بيعمل int overflow؛ toDate أقصى قيمة | 500 | clamp + validation |
| 6 | COUNT + SELECT (قراءة الكويري مرتين) | round trip زيادة | COUNT بيتشال لو الصفحة مش مليانة |
| 7 | search="_" بيشارك مفتاح الكاش مع "من غير بحث" | نتايج غلط | مفتاح مختلف |
| 8 | بيتزا في category مقفولة لسه بتتباع | بيزنس | فلترة |
| 9 | رفع الصور بيتأكد من الامتداد بس | ملف مزيف / decompression bomb | فحص header وحد 40MP |
| 10 | التواريخ من غير Z | المتصفح بيعرضها بتوقيت غلط | UTC converter |
| 11 | "النهارده" في الداشبورد بتوقيت UTC | إيراد اليوم غلط في مصر | توقيت المطعم (مع DST) |
| 12 | nginx بيسجل `?access_token=` في اللوج؛ Jaeger وSwagger مكشوفين | تسريب | قفلتهم |
| 13 | ممكن production يشتغل بمفتاح JWT المنشور | تزوير توكنات | التطبيق يرفض يقوم |
| 14 | أوردر يعلق لو السواق مينفعش ياخده | تشغيل | إلغاء تعيين السواق |
| 15 | تعديل بيتزا من اتنين أدمن | 500 | 409 |

## IDOR / Over-posting / Secrets
- IDOR: الكارت والأوردرات والدليفري متفلترين بالمالك. الـ endpoints الجديدة بنفس القاعدة.
- Over-posting: مفيش. الـ commands مفيهاش Role/Price/UserId من العميل، والـ Id و IpAddress عليهم JsonIgnore.
- Secrets: `appsettings.Development.json` فيه مفتاح وباسورد أدمن للتطوير متسجلين في git. متستخدمهمش في أي سيرفر.

## Endpoints جديدة تبيع المشروع لصاحب المطعم
تتبع بلينك يتشارك، ETA، "اطلب تاني"، "بيتطلب معاه"، Analytics، توقع طلبات بكرة بالساعة، تنبيه الأوردرات المتأخرة.
التوقع والـ ETA **إحصاء من بيانات المطعم، مش موديل AI**. متسوقهمش على إنهم AI.
التفاصيل في `FRONTEND_API_GUIDE.md` قسم 11.

## لازم تعرفه للفرونت والتشغيل
- خلي الـ refresh طلب واحد في المرة (single-flight)، وإلا تاب هياخد 401.
- `docker compose` بقى يرفض `JWT_KEY` اللي في المثال: حط مفتاح حقيقي.
- Swagger مقفول افتراضياً (`SWAGGER_ENABLED=true` لو محتاجه).

## لسه متعملش (بالترتيب)
1. Integration tests على SQL Server حقيقي (Testcontainers).
2. Outbox / queue دائم: الـ jobs في الذاكرة وبتضيع مع restart.
3. Idempotency-Key لإنشاء الأوردر (محتاج migration).
4. CreateDriver مش atomic؛ وزيادة كمية الكارت المتزامنة ممكن تضيع واحدة.
5. Rate limit لكل نسخة لوحدها، وطلبات SSR كلها من IP واحد.
6. nginx بيقرأ عدد النسخ وقت التشغيل: بعد `--scale` اعمل reload.
7. CDN: الكود جاهز (`CDN_BASE_URL` + كاش سنة للصور) بس لازم تجيب CDN فعلي.
8. السواق لسه بيشوف اسم وعنوان العميل في الدليفري المنتهي.
9. لينك التتبع مينفعش يتلغي قبل انتهائه (6 ساعات).
10. Analytics بتحمل أوردرات الفترة في الذاكرة: مع حجم كبير انقلها لتجميع في SQL.
11. بعدين: كوبونات، نقاط ولاء، تقييمات، واتساب (محتاجين جداول/خدمات خارجية).

## الاختبار (بصراحة)
- اتعمل: Domain + الاختبارات الجديدة ليه (31 حالة نجحت على .NET 10 بـ harness بديل لـ xUnit)، وتوقيع لينك التتبع، وفحص syntax.
- **متعملش**: build لـ Application/Infrastructure/WebAPI ولا اختبارات Application، لأن NuGet محجوب عندي. ولا قياس أداء أو load test.
  الـ CI على الـ Pull Request هو أول build حقيقي.
