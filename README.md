<div align="center">

<img src="docs/logo.png" width="112" alt="Notcha">

# Notcha

**Windows uchun ekran tepasidagi tezkor panel**

Musiqa, vazifalar, bufer, ob-havo va yana o'nlab narsa: sichqonchani ekran tepasiga olib boring, kifoya.

[![Yuklab olish](https://img.shields.io/badge/Yuklab_olish-Windows_10%2F11-4FD1C5?style=for-the-badge)](https://notcha.shunisi.uz/)

<img src="docs/home.png" width="840" alt="Bosh sahifa: soat, ob-havo, musiqa va vazifalar">

</div>

## O'rnatish

1. [notcha.shunisi.uz](https://notcha.shunisi.uz/) saytidan setup faylni yuklab oling. Sayt ochilmasa, fayl [Releases](https://github.com/foziljonovs/Notcha/releases/latest) sahifasida ham bor.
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
| **Muhim kunlar** | `Imtihon 15-yanvar` deb yozing, necha kun qolganini sanaydi va eslatadi. Ramazon va Navro'z ham bor |
| **Yopiq panel** | Soat yonida ob-havo, vazifalar soni, dollar kursi yoki keyingi namoz. Panel ekran tepasida yoki pastida turadi |
| **Ob-havo** | Soatlik va 7 kunlik prognoz |
| **Namoz vaqtlari** | Keyingi namozgacha qolgan vaqt va eslatma |
| **Valyuta** | Markaziy bank kursi, konvertor va 30 kunlik grafik |
| **Jonli fonlar** | 15 xil ko'rinish: Samarqand, Karvon, Yomg'ir, Qor, Bahor, Kuz, O'rmon, Yulduzlar, Shafaq, Dengiz, Sakura, Neon va oddiy ranglar |
| **Uch til** | O'zbekcha, ruscha va inglizcha. Vazifa vaqtini ham uchala tilda tushunadi: `завтра в 15:00`, `tomorrow 3pm` |
| **Ovoz** | Har dasturning ovozi alohida: brauzerni pasaytirib, musiqani baland qoldirish mumkin |
| **O'zingizga moslash** | Sahifalarni yashirish va tartibini almashtirish (Sozlamalar → Sahifalar) |
| **Claude Code** | Dasturchilar uchun: ruxsat so'rovlariga paneldan javob berish va ish tugaganini bilish |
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
- Nechta kompyuterda ishlayotganini bilish uchun kuniga bir marta tasodifiy raqam va dastur versiyasi yuboriladi. Hisobingizga bog'lanmaydi, sozlamalardagi **Anonim statistika** qatoridan o'chiriladi.
- Claude Code ulanishi boshida o'chiq. Yoqsangiz, `~/.claude/settings.json` fayliga hook qo'shiladi (eski nusxasi yonida qoladi), o'chirsangiz yoki Notcha yopilsa olinadi. Hammasi shu kompyuter ichida, hech narsa internetga yuborilmaydi va saqlanmaydi. Notcha hech bir so'rovni o'zi tasdiqlamaydi.
- Google bilan kirish ixtiyoriy, kirmasangiz ham hammasi ishlaydi. Kirsangiz, serverda Google hisobingiz identifikatori, ism, email, rasm havolasi, dastur versiyasi va kirgan vaqtingiz saqlanadi. Vazifa, eslatma va bufer yuborilmaydi. Hisobni sozlamalardan butunlay o‘chirish mumkin.

O'zgarishlar ro'yxati: [CHANGELOG.md](CHANGELOG.md)

---

Ob-havo: [Open-Meteo](https://open-meteo.com) · Kurslar: [O'zbekiston Markaziy banki](https://cbu.uz) · Ikonkalar: [Lucide](https://lucide.dev)
