# Unity-BattleRoyale-Cloud

مشروع لعبة Battle Royale ثلاثية الأبعاد (على غرار Free Fire، خفيفة) تُبنى بالكامل داخل **GitHub Codespace** — لا يتم تنزيل أو تثبيت أي شيء على جهازك.

## ما يوجد في المستودع

| الملف | الوظيفة |
|------|---------|
| `GameScripts/MapGenerator.cs` | توليد جزيرة إجرائية (تضاريس + ماء + مبانٍ + حاويات + أشجار/صخور) وإنشاء اللاعب والـ HUD تلقائيًا |
| `GameScripts/PlayerController.cs` | تحكم لاعب منظور ثالث (CharacterController) + كاميرا + سلاح + تحقيق إصابة + ذخيرة + صحة + حركة خفيفة |
| `GameScripts/GameHUD.cs` | واجهة اللعب: شريط الصحة، العداد، الذخيرة، البوصلة، خريطة مصغرة دائرية، التصويب، عدد القتلى |
| `setup.sh` | تهيئة الـ Codespace: تثبيت XFCE + noVNC + Unity Hub وتشغيل شاشة افتراضية 1024x600 |
| `start-desktop.sh` | إعادة تشغيل سطح المكتب السحابي (Xvfb + XFCE + x11vnc + websockify) مع خيار `--hub` لتشغيل Unity Hub |
| `desktop-keepalive.sh` | مراقب يعيد تشغيل سطح المكتب تلقائيًا إذا توقف أحد البرامج |

## سطح المكتب السحابي (منفذ 6080)

```
https://<CODESPACE_NAME>-6080.app.github.dev/vnc.html?autoconnect=true&resize=scale
```

- الشاشة: 1024×600 × 16-bit لتقليل استهلاك البيانات.
- Unity Hub يُشغَّل داخل سطح المكتب السحابي فقط.

### أوامر مفيدة (في طرفية الـ Codespace)

```bash
# إعادة تشغيل سطح المكتب + Unity Hub
bash start-desktop.sh --hub

# تشغيل المراقب الذي يعيد تشغيل سطح المكتب تلقائيًا
setsid nohup bash desktop-keepalive.sh >/tmp/dk.out 2>&1 < /dev/null &

# إيقاف المراقب
pkill -f desktop-keepalive
```

> ملاحظة: إذا أُوقف الـ Codespace (خمول طويل) ثم أُعيد تشغيله، شغّل الأمرين أعلاه مرة أخرى.

## تشغيل اللعبة في Unity

1. افتح Unity Hub من سطح المكتب السحابي، اقبل شروط الترخيص ثم سجّل الدخول.
2. ثبّت Unity Editor (إصدار LTS حديث) من قسم Installs.
3. أنشئ مشروعًا جديدًا (3D Built-in أو URP)، ثم انسخ الملفات الثلاثة من `GameScripts/` إلى مجلد `Assets/Scripts/` في المشروع.
4. أنشئ Scene فارغة، أضف GameObject فارغًا وسمّه `Bootstrap` وأرفق به `MapGenerator.cs`، ثم اضغط Play.
   - `MapGenerator` يولّد الجزيرة ويضع اللاعب (`PlayerController`) وواجهة `GameHUD` تلقائيًا.
