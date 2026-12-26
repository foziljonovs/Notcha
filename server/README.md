# Notcha API

Google orqali kirgan foydalanuvchilar ro'yxati. ASP.NET Core 10 va SQLite, alohida baza serveri kerak emas.

## 1. Google kaliti

1. [Google Cloud Console](https://console.cloud.google.com/)'da loyiha oching.
2. **Google Auth Platform → Branding**: dastur nomi, email, bosh sahifa `https://notcha.shunisi.uz/`, maxfiylik siyosati `https://notcha.shunisi.uz/privacy`, domen `shunisi.uz`. Shundan keyin **Audience → Publish app** (aks holda faqat sinov ro'yxatidagilar kira oladi).
3. **Clients → Create client → Desktop app**. *Web application* emas: dastur har safar boshqa portda javob kutadi, buni faqat Desktop turi qabul qiladi.
4. Client ID va Client secret'ni saqlab qo'ying. Secret faqat serverda turadi.

## 2. IIS serverni tayyorlash (bir marta)

1. [ASP.NET Core 10 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/10.0) o'rnating, keyin `iisreset`.
2. IIS'da sayt oching, masalan `C:\inetpub\notcha-api`. Application pool: **No Managed Code**.
3. HTTPS sertifikat ulang. Dastur `http://` manzilga ulanmaydi.
4. Baza uchun saytdan tashqarida papka oching va pool'ga yozish huquqini bering:

```powershell
mkdir C:\NotchaData
icacls C:\NotchaData /grant "IIS AppPool\notcha-api:(OI)(CI)M"
```

5. Sayt papkasida `appsettings.Production.json` yarating (git'ga qo'shmang):

```json
{
  "Db": "C:\\NotchaData\\notcha.db",
  "Google": { "ClientId": "...", "ClientSecret": "..." },
  "AdminKey": "kamida 16 belgili tasodifiy kalit"
}
```

Bu fayl keyingi yangilashlarda joyida qoladi, chunki `publish` natijasiga kirmaydi.

## 3. Deploy

```powershell
dotnet publish server/Notcha.Api -c Release -o publish-api
```

`publish-api` ichidagilarni sayt papkasiga ko'chiring. Fayl band bo'lsa, avval pool'ni to'xtating.

Tekshirish: `https://notcha.shunisi.uz/health` → `ok`, `https://notcha.shunisi.uz/auth/config` → Client ID. `503` chiqsa, Google kaliti o'qilmagan.

## 4. Dasturga ulash

```powershell
dotnet publish src/Notcha ... -p:NotchaApi=https://notcha.shunisi.uz
```

Manzil berilmasa, `Notcha.csproj` dagisi olinadi. Sinov uchun `NOTCHA_API` muhit o'zgaruvchisi ham ishlaydi.

## Foydalanuvchilar

`https://notcha.shunisi.uz/admin` sahifasida admin kaliti bilan ro'yxat ko'rinadi, CSV qilib ham olinadi. Xabar yuborishda faqat **Xatlarga rozi** belgisi borlardan foydalaning.

Zaxira: bazani to'g'ridan-to'g'ri nusxalamang, `sqlite3 notcha.db ".backup zaxira.db"` ishlating yoki pool'ni to'xtatib, papkani to'liq ko'chiring.
