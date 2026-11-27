\# YMH219-FlappyBird



Windows Forms ile geliştirilmiş, Chrome'daki dinozor oyunundan esinlenen Flappy Bird benzeri masaüstü oyunu (Pterodactyl Run). Nesne Tabanlı Programlama (YMH 219) dersi uygulama ödevidir.



\## Kullanılan Teknolojiler

\- C# / .NET 10

\- Windows Forms (Timer, GDI+ çizim, klavye olayları)



\## Kurulum ve Çalıştırma

1\. Repository'yi klonlayın: `git clone https://github.com/Avsin-Pelin-Bilgic/YMH219-FlappyBird.git`

2\. `YMH219-FlappyBird.slnx` dosyasını Visual Studio 2026 ile açın.

3\. F5 ile çalıştırın.



\## Temel Özellikler

\- SPACE / ↑ ile zıplama, yer çekimiyle düşme

\- Sağdan sola hareket eden, ekran dışına çıkınca yeniden konumlanan engeller (kaktüsler)

\- Çarpışma kontrolü ve Game Over ekranı (kara delik animasyonu)

\- Skor sistemi ve 5 puanda bir artan hız

\- Yeni Oyun butonu / R tuşu

\- En yüksek skorun dosyada saklanması

\- Gündüz/gece değişimi, animasyonlu kuş, kayan zemin ve bulutlar



\## Sınıf Yapısı

\- `Bird`: konum, hız, zıplama

\- `Pipe`: engel konumu, boşluk, yeniden konumlandırma

\- `GameEngine`: oyun durumu, skor, hız, çarpışma

\- `Form1`: arayüz, Timer döngüsü, klavye girişi, çizim



\## Ekran Görüntüleri

!\[Oyun](screenshots/oyun.png)

!\[Game Over](screenshots/gameover.png)



\## Bilinen Sınırlamalar / Geliştirme Notları

\- Ses efekti yoktur.

\- Görseller hazır resim değil, kodla çizilen basit şekillerdir.



\## Öğrenci

Ad Soyad: Avşin Pelin Bilgiç

Öğrenci No: 250541067

