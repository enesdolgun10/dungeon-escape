# Dungeon Escape: The Lost Key

![Dungeon Escape kapak](docs/kapak.png)

Unity 6 (6000.6.2f1) ile yapılmış, tarayıcıda (WebGL) oynanan, üstten görünümlü 2D bulmaca-macera oyunu.
Geliştirici: Enes Dolgun — Oyun Programlama dersi proje ödevi.

🎮 **Tarayıcıda oyna:** https://enesdolgun10.itch.io/dungeon-escape-the-lost-key

## Projeyi açma ve çalıştırma
1. Unity Hub → **Add project from disk** → bu `DungeonEscape` klasörünü seçin (Editor: 6000.6.2f1).
2. Proje ilk kez açıldığında `Assets/Scenes/Main.unity` sahnesi otomatik kurulur
   (gerekirse menüden **Dungeon Escape → Sahneyi Kur**).
3. Play tuşuna basın.

## WebGL build (itch.io için)
- Menüden **Dungeon Escape → WebGL Build Al** → çıktı `Build/WebGL` klasörüne yazılır.
- Komut satırından:
  `Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod DungeonEscapeBuild.BuildWebGLCommandLine`
- itch.io: `Build/WebGL` klasörünün **içeriğini** zipleyin, projeyi "HTML" türünde yükleyin,
  "This file will be played in the browser" seçin, boyutu 1280x720 yapın.

## Ödev gereksinimleri nerede karşılanıyor?
| Gereksinim | Karşılandığı yer |
|---|---|
| 2D oyun, oynanabilir, tarayıcıda | 2D top-down, WebGL build |
| ≥10 dk oynanış | 5 bölüm, 3–5 katlı büyük haritalar (46×19 – 64×31), toplam en kısa çözüm 1414 adım; kusursuz bot bile ≈6 dk sürüyor, gerçek oyuncu için 10–15 dk |
| Amaç / puan / kazanma-kaybetme | Bölüm giriş afişi + alt bardaki görev metni, Nasıl Oynanır ekranı; GDD 2.6 puanlaması |
| Başlangıç, duraklatma, bitiş menüleri | Ana menü, ESC duraklatma, başarısızlık, bölüm tamamlandı, zafer ekranı (`UIManager`) |
| Obje yaratma / yok etme | Muhafız, eşya, kapı, kutu vb. `Instantiate` (`LevelLoader`); toplanan eşyalar, parçacıklar, uçan yazılar `Destroy` |
| ≥3 script | 20 script (aşağıda) |
| Ses efekti + müzik | `AudioManager`: döngüsel zindan ambiyansı + 15 efekt, ayrı kanallar, ses ayarı |
| Tek mekanik / hyper-casual değil | Hareket, anahtar-kapı, kutu itme, basınç plakası, kol, zamanlı diken, devriye, can, kristal |

## Scriptler (Assets/Scripts)
| Script | Görev |
|---|---|
| `GameManager` | Oyun durumu, bölüm akışı, puanlama, kayıt (PlayerPrefs) |
| `LevelLoader` | `Resources/Levels/levelN.txt` haritalarını okur, Tilemap + Instantiate ile kurar, ızgara sorguları, plaka/geçit/tuzak güncellemesi |
| `PlayerController` | Kare tabanlı hareket, kutu itme, E etkileşimi, can/hasar, trigger temasları |
| `EnemyPatrol` | Muhafız devriyesi (yatay/dikey, engelde geri dönme) |
| `TrapController` | Zamanlı diken döngüsü (kapalı → uyarı → açık) |
| `DoorController` | Renkli kilitli kapılar, plaka geçitleri, kol geçitleri |
| `PushableBox`, `PressurePlate`, `Lever` | Bulmaca nesneleri |
| `Collectible` | Anahtar, kristal, iksir (toplanınca Destroy) |
| `ExitZone`, `HintSign`, `Torch` | Çıkış, ipucu tabelaları, meşale ışığı |
| `UIManager` | Tüm menüler ve HUD (kodla kurulur) |
| `AudioManager` | Ses sentezi, müzik/efekt kanalları |
| `SpriteFactory` | 16x16 pixel-art görsellerin kodla üretimi |
| `CameraFollow` | Ortografik takip kamerası, sarsıntı |
| `Effects`, `Particle`, `FloatingText` | Parçacık ve uçan yazı efektleri |
| `GameInput` | Klavye girdisi (eski ve yeni Input System uyumlu) |

## Bölüm düzenleme
Haritalar `Assets/Resources/Levels/levelN.txt` içindedir (lejant `LevelLoader.cs` başında).
`Tools/LevelDesigner.py` haritaları üretir; olay tabanlı bir en kısa yol (Dijkstra) çözücüsüyle her bölümün
çözülebilir olduğunu, tüm kristallere ulaşılabildiğini ve en kısa çözüm uzunluğunu doğrular:
`python Tools/LevelDesigner.py Assets/Resources/Levels`
