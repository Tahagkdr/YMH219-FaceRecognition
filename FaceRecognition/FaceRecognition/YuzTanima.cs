using System;
using System.Collections.Generic;
using System.IO;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition
{
    // Yüz algılama, örnek kaydetme ve tanıma işlemleri
    public class YuzTanima
    {
        private const double Esik = 80;
        private readonly string ornekKlasoru = Path.Combine(AppContext.BaseDirectory, "ornekler");
        private readonly List<string> etiketler = new List<string>();
        private CascadeClassifier? algilayici;
        private LBPHFaceRecognizer? tanimaModeli;

        public bool Hazir => algilayici != null;

        public void ModelYukle(string dosya)
        {
            var yeni = new CascadeClassifier();
            if (!File.Exists(dosya) || !yeni.Load(dosya))
                throw new FileNotFoundException("Yüz algılama dosyası yüklenemedi.");

            algilayici = yeni;
            Egit();
        }

        public int OrnekEkle(Mat resim, string etiket)
        {
            Rect[] yuzler = YuzleriBul(resim);
            if (yuzler.Length != 1)
                throw new InvalidOperationException("Görüntüde tam olarak bir yüz olmalı.");

            string klasor = Path.Combine(ornekKlasoru, etiket);
            Directory.CreateDirectory(klasor);

            using Mat yuz = YuzKirp(resim, yuzler[0]);
            string dosya = Path.Combine(klasor, $"{DateTime.Now:yyyyMMddHHmmssfff}.png");
            File.WriteAllBytes(dosya, yuz.ToBytes(".png"));

            Egit();
            return Directory.GetFiles(klasor, "*.png").Length;
        }

        // Yüzleri çerçeveler ve tahmin sonuçlarını döndürür
        public List<string> Isaretle(Mat resim)
        {
            Rect[] yuzler = YuzleriBul(resim);
            var sonuclar = new List<string>();

            foreach (Rect yuz in yuzler)
                sonuclar.Add(Tahmin(resim, yuz));

            for (int i = 0; i < yuzler.Length; i++)
            {
                Rect yuz = yuzler[i];
                Cv2.Rectangle(resim, yuz, Scalar.LimeGreen, 2);
                Cv2.PutText(resim, sonuclar[i],
                    new OpenCvSharp.Point(yuz.X, Math.Max(20, yuz.Y - 8)),
                    HersheyFonts.HersheySimplex, 0.6, Scalar.LimeGreen, 2);
            }

            return sonuclar;
        }

        private Rect[] YuzleriBul(Mat resim)
        {
            if (algilayici == null)
                throw new InvalidOperationException("Önce model yüklenmeli.");

            using Mat gri = GriYap(resim);
            return algilayici.DetectMultiScale(gri, 1.1, 5,
                minSize: new OpenCvSharp.Size(60, 60));
        }

        private string Tahmin(Mat resim, Rect yuz)
        {
            if (tanimaModeli == null)
                return "Yuz (en az 2 etiket ekleyin)";

            using Mat kirpik = YuzKirp(resim, yuz);
            tanimaModeli.Predict(kirpik, out int no, out double mesafe);
            string ad = no >= 0 && mesafe < Esik ? etiketler[no] : "Bilinmiyor";
            return $"{ad} - mesafe: {mesafe:F0}";
        }

        private void Egit()
        {
            tanimaModeli?.Dispose();
            tanimaModeli = null;
            etiketler.Clear();

            if (!Directory.Exists(ornekKlasoru))
                return;

            var resimler = new List<Mat>();
            var numaralar = new List<int>();

            foreach (string klasor in Directory.GetDirectories(ornekKlasoru))
            {
                string[] dosyalar = Directory.GetFiles(klasor, "*.png");
                if (dosyalar.Length == 0)
                    continue;

                foreach (string dosya in dosyalar)
                {
                    resimler.Add(Cv2.ImDecode(File.ReadAllBytes(dosya), ImreadModes.Grayscale));
                    numaralar.Add(etiketler.Count);
                }

                etiketler.Add(Path.GetFileName(klasor));
            }

            if (etiketler.Count >= 2)
            {
                tanimaModeli = LBPHFaceRecognizer.Create();
                tanimaModeli.Train(resimler, numaralar);
            }

            foreach (Mat resim in resimler)
                resim.Dispose();
        }

        private static Mat GriYap(Mat resim)
        {
            var gri = new Mat();
            Cv2.CvtColor(resim, gri, ColorConversionCodes.BGR2GRAY);
            return gri;
        }

        private static Mat YuzKirp(Mat resim, Rect yuz)
        {
            using Mat gri = GriYap(resim);
            using var bolge = new Mat(gri, yuz);
            var sonuc = new Mat();
            Cv2.Resize(bolge, sonuc, new OpenCvSharp.Size(200, 200));
            Cv2.EqualizeHist(sonuc, sonuc);
            return sonuc;
        }
    }
}