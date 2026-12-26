<div align="center">

<img src="docs/logo.png" width="112" alt="Notcha">

# Notcha

**Windows uchun ekran tepasidagi tezkor panel**

Musiqa, vazifalar, bufer, ob-havo va yana o'nlab narsa: sichqonchani ekran tepasiga olib boring, kifoya.

[![Yuklab olish](https://img.shields.io/badge/Yuklab_olish-Windows_10%2F11-4FD1C5?style=for-the-badge)](https://github.com/foziljonovs/Notcha/releases/latest)

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![WPF](https://img.shields.io/badge/UI-WPF-0E7C8C) ![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-2B5C7E)

<img src="docs/home.png" width="840" alt="Bosh sahifa: soat, ob-havo, musiqa va vazifalar">

</div>

## O'rnatish

1. [Releases](https://github.com/foziljonovs/Notcha/releases/latest) sahifasidan setup faylni yuklab oling.
2. Uni ishga tushiring. Admin ruxsati ham, .NET o'rnatish ham kerak emas.
3. Notcha ekran tepasida paydo bo'ladi.

> Setup raqamli imzolanmagan bo'lsa, SmartScreen ogohlantirishi mumkin: **Batafsil → Baribir ishga tushirish**.

## Yopiq turganda ham foydali

Yopiq holatda soat va sana, taymer yoki ijro etilayotgan musiqa ko'rinadi. Eslatma vaqti kelsa, panel o'zi kengayadi.

| Oddiy holat | Eslatma |
|:---:|:---:|
| <img src="docs/pill.png" width="410" alt="Yopiq panel"> | <img src="docs/alert.png" width="410" alt="Eslatma"> |

## Imkoniyatlar

| | |
|---|---|
| **Musiqa** | Muqova, qo'shiq vaqti, boshqaruv va ovoz slayderi. Spotify, brauzer va boshqa pleyerlar |
| **Vazifalar** | `ertaga 15:00 hisobot` deb yozing, vaqtini o'zi tushunadi va eslatadi |
| **Qidiruv** | Dasturlar, vazifalar, eslatmalar, bufer. `125*12` va `100 usd` ni ham hisoblaydi |
| **Bufer tarixi** | Matn, havola, rasm va fayllar. Keraklisini mahkamlab qo'yish mumkin |
| **Fayl javoni** | Faylni panelga torting, keyin kerakli joyga tortib chiqaring |
| **Taymer** | Taymer, pomodoro, sekundomer va nafas mashqi |
| **Ob-havo** | Soatlik va 7 kunlik prognoz |
| **Namoz vaqtlari** | Keyingi namozgacha qolgan vaqt va eslatma |
| **Valyuta** | Markaziy bank kursi, konvertor va 30 kunlik grafik |
| **Asboblar** | Ekrandan rang va matn olish, mikrofonni o'chirish, kompyuterni uxlatmaslik |
| **Yana** | Eslatmalar, dunyo vaqti, kompyuter holati, dastur va sayt yorliqlari |

## Ko'rinishi

| Vazifalar | Ob-havo |
|:---:|:---:|
| <img src="docs/todo.png" width="410" alt="Vazifalar"> | <img src="docs/weather.png" width="410" alt="Ob-havo"> |
| **Valyuta** | **Namoz vaqtlari** |
| <img src="docs/rates.png" width="410" alt="Valyuta kurslari"> | <img src="docs/prayer.png" width="410" alt="Namoz vaqtlari"> |
| **Taymer** | **Tezkor amallar** |
| <img src="docs/timer.png" width="410" alt="Taymer"> | <img src="docs/quick.png" width="410" alt="Tezkor amallar"> |
| **Ko'k mavzu** | **Yorug' mavzu** |
| <img src="docs/theme-blue.png" width="410" alt="Ko'k mavzu"> | <img src="docs/theme-light.png" width="410" alt="Yorug' mavzu"> |

## Tugmalar

| Tugma | Vazifasi |
|---|---|
| `Ctrl` + `Alt` + `Space` | Ochish va yopish (sozlamalarda o'zgartiriladi) |
| `Ctrl` + `1` … `9` | Sahifani almashtirish |
| `Ctrl` + `K` | Qidiruv |
| `Esc` | Yopish |
| Panel ustida g'ildirak | Ovozni o'zgartirish (panel yopiq paytda) |

## Maxfiylik

- Vazifa, eslatma va sozlamalar faqat kompyuteringizda: `%APPDATA%\Notcha`.
- Bufer tarixi dastur yopilganda o'chadi, faqat mahkamlanganlari saqlanadi. Maxfiy deb belgilangan matnlar (masalan, parol menejerlaridan) yozib olinmaydi.
- Internet ob-havo, shahar qidirish, valyuta kursi, yangi versiyani tekshirish va (xohlasangiz) hisobga kirish uchun ishlatiladi.
- Google bilan kirish ixtiyoriy, kirmasangiz ham hammasi ishlaydi. Kirsangiz, serverda Google hisobingiz identifikatori, ism, email, rasm havolasi, dastur versiyasi va kirgan vaqtingiz saqlanadi. Vazifa, eslatma va bufer yuborilmaydi. Hisobni sozlamalardan butunlay o‘chirish mumkin.

<details>
<summary><b>Dasturchilar uchun</b></summary>

[.NET 10 SDK](https://dotnet.microsoft.com/download) kerak.

```powershell
dotnet run --project src/Notcha -c Release   # ishga tushirish
dotnet test                                  # testlar

# bitta, mustaqil exe
dotnet publish src/Notcha -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishReadyToRun=true -p:DebugType=none -o publish
```

Keyin [`installer/Notcha.iss`](installer/Notcha.iss) Inno Setup'da yig'iladi.

| Papka | Ichida |
|---|---|
| `src/Notcha/Core` | Modellar, saqlash, matn tahlili, Windows API |
| `src/Notcha/Services` | Musiqa, ovoz, bufer, taymer, ob-havo, kurslar, qidiruv |
| `src/Notcha/Pages` | Panel sahifalari |
| `src/Notcha/UI` | Shakl, ikonka, diagramma va uslublar |
| `server/Notcha.Api` | Foydalanuvchilar serveri: [o‘rnatish yo‘riqnomasi](server/README.md) |
| `tests` | Testlar |

**Yangi versiya chiqarish:** `Notcha.csproj` va `Notcha.iss` dagi versiyani oshiring, setup'ni yig'ib, GitHub'da `v1.2.0` ko'rinishidagi teg bilan release oching. Teg va koddagi versiya bir xil bo'lsin, aks holda dastur yangilashni qayta-qayta taklif qiladi. Fayl nomida `Setup` bo'lsin. Notcha uni 6 soat ichida topib, foydalanuvchiga taklif qiladi.

`NOTCHA_DATA` muhit o'zgaruvchisi boshqa ma'lumot papkasini ko'rsatadi. Debug build'da `--shots <papka>` sahifalarni rasmga oladi.

</details>

---

Ob-havo: [Open-Meteo](https://open-meteo.com) · Kurslar: [O'zbekiston Markaziy banki](https://cbu.uz) · Ikonkalar: [Lucide](https://lucide.dev)
