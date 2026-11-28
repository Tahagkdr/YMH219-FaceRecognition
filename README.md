# YMH219-FaceRecognition

OpenCV ile kameradan veya resimden yüz algılayan ve yerel örneklerle tanıma yapan bir Windows Forms uygulamasıdır.

## Kullanılan Teknolojiler / NuGet Paketleri

- C# / .NET (Windows Forms)
- OpenCvSharp4.Windows 4.10.0.20241108
- Haar Cascade (yüz algılama), LBPH (yüz tanıma)

## Kurulum ve Çalıştırma

1. `git clone https://github.com/Tahagkdr/YMH219-FaceRecognition.git`
2. https://raw.githubusercontent.com/opencv/opencv/4.x/data/haarcascades/haarcascade_frontalface_default.xml dosyasını indirin.
3. `FaceRecognition` klasöründeki çözüm dosyasını Visual Studio ile açıp `F5` tuşuna basın.
4. **Kamera Başlat** deyip indirdiğiniz XML dosyasını seçin.
5. En az iki etiket için örnek ekleyin (her biri için yaklaşık 10 örnek).

## Temel Özellikler

- Kamera başlatma/durdurma ve resim dosyası seçme
- Algılanan yüzü dikdörtgenle işaretleme
- Etiketli örnek ekleme ve tanıma
- Tahmin edilen etiketi ve mesafe değerini gösterme (küçük mesafe daha benzer)
- Kamera ve model dosyası hatalarında kullanıcıya bilgi verme

## Ekran Görüntüleri

![Tanıma 1](ekran1.jpeg)

![Tanıma 2](ekran2.png)
!

## Bilinen Sınırlamalar / Geliştirme Notları

- Işık ve açı tanıma başarısını etkiler.
- Görüntü üzerindeki yazıda Türkçe karakterler düzgün görünmez.
- Örnekler yalnızca yerel bilgisayarda (`bin` klasöründe) tutulur, depoya yüklenmez.
- Yalnızca ders kapsamında ve gönüllü örneklerle kullanılmalıdır.

## Öğrenci

- **Ad Soyad:** Muhammed Taha Gökdere
- **Öğrenci Numarası:** 250541092