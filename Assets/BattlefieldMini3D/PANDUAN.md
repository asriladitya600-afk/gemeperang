# Battlefield Mini 3D – Panduan Lengkap (Unity + C#)

Game perang 3D sudut pandang orang ketiga. Semua objek (tentara, bangunan, pohon, batu, terrain)
dibuat otomatis dari bentuk dasar Unity, jadi **ringan untuk laptop** dan **tanpa aset luar**.

> Catatan jujur: paket ini berisi **script C# + script pembangun scene**, bukan project Unity utuh
> (file scene/model biner tidak bisa dibuat di luar Unity). Scene dibuat otomatis oleh Unity lewat satu menu.
> Kode ditulis dengan teliti, tetapi saya tidak bisa menjalankannya di Unity dari sini. Kalau ada error,
> salin pesan error dari jendela Console ke saya dan akan saya perbaiki.

---

## 1. Kebutuhan

- Unity **2021.3 LTS / 2022.3 LTS / Unity 6** (disarankan 2022.3 LTS).
- Template project: **3D (Built-in Render Pipeline)** atau **3D URP**. HDRP tidak didukung.
- Visual Studio Code (opsional, untuk mengedit script).

## 2. Langkah Cepat (±5 menit)

1. Buka **Unity Hub → New project → 3D (Core)** → beri nama `BattlefieldMini3D` → Create.
2. Ekstrak file zip ini. Salin folder **`Assets/BattlefieldMini3D`** ke dalam folder **`Assets`** project Unity kamu
   (atau cukup drag-and-drop foldernya ke jendela *Project* di Unity).
3. Tunggu Unity selesai compile (ada bar loading di kanan bawah).
4. Import TextMeshPro: menu **Window → TextMeshPro → Import TMP Essential Resources** → klik **Import**.
5. Jalankan menu **Battlefield Mini 3D → 1. Bangun Scene Otomatis**.
   - Jika muncul pertanyaan soal *Input System*, pilih **Ubah** (game ini memakai Input lama). Restart editor jika diminta.
6. Tekan tombol **Play** ▶. Klik **PLAY** di menu, lalu bermain!

Scene tersimpan di `Assets/BattlefieldMini3D/Scenes/BattlefieldMini3D.unity` dan otomatis
ditambahkan ke Build Settings (wajib agar tombol Restart berfungsi).

## 3. Kontrol

| Tombol | Fungsi |
|---|---|
| W A S D | Jalan |
| Shift | Lari |
| Spasi | Lompat |
| Mouse | Putar kamera |
| Klik kiri (tahan) | Tembak |
| R | Reload |
| Esc / P | Pause / Lanjut |
| Tahan Alt | Melepas kursor (untuk klik tombol Pause) |

## 4. Struktur File

```
Assets/BattlefieldMini3D/
├── Scripts/
│   ├── GameManager.cs         Menu, HUD, pause, game over, victory, misi
│   ├── PlayerController.cs    Gerak WASD, lari, lompat (CharacterController)
│   ├── ThirdPersonCamera.cs   Kamera orang ketiga mengikuti mouse
│   ├── Weapon.cs              Tembak (Raycast), reload, recoil, suara, kilatan
│   ├── EnemyAI.cs             Musuh: patroli, deteksi, kejar, tembak, mati
│   ├── NavMeshBaker.cs        Membuat NavMesh otomatis saat game mulai
│   ├── Health.cs              Sistem HP pemain & musuh
│   ├── SoldierAnimator.cs     Animasi jalan sederhana (ayun kaki)
│   ├── CombatUtility.cs       Raycast, garis peluru, efek tembakan
│   └── SoundFX.cs             Efek suara dibuat lewat kode (tanpa file audio)
└── Editor/
    └── BattlefieldSetup.cs    Membangun seluruh scene otomatis (menu Battlefield Mini 3D)
```

## 5. Cara Membuat Script di Visual Studio Code (jika ingin menulis ulang manual)

1. Di Unity: **Edit → Preferences → External Tools → External Script Editor → Visual Studio Code**.
   (Jika tidak ada di daftar, pilih *Browse* dan arahkan ke `Code.exe`.) Unity 2021+ perlu paket *Visual Studio Editor*
   (Window → Package Manager → Unity Registry → "Visual Studio Editor").
2. Di jendela **Project**, klik kanan folder `Scripts` → **Create → C# Script** → beri nama (mis. `Health`).
3. Klik dua kali script itu → terbuka di VS Code → hapus isinya → tempel kode dari file di folder `Scripts`.
4. Simpan (`Ctrl+S`) lalu kembali ke Unity dan tunggu compile.
   **Nama file harus sama persis dengan nama class** (mis. `Health.cs` berisi `public class Health`).
5. Di VS Code pasang ekstensi **C# Dev Kit** agar ada autocomplete.

## 6. Cara Kerja Setiap Bagian (jika ingin membuat manual tanpa menu otomatis)

### a. Terrain
**GameObject → 3D Object → Terrain**. Pilih Terrain → tab *Paint Terrain*:
- *Raise or Lower Terrain* untuk membuat bukit, *Paint Texture → Edit Terrain Layers → Create Layer* untuk
  menambah tekstur rumput & tanah. Menu otomatis membuat ini lewat kode (`BuildTerrain`).

### b. Karakter Pemain
1. **Create Empty** → beri nama `Player`, atur Tag = **Player** (wajib, dipakai musuh untuk mencari pemain).
2. Add Component: **Character Controller** (Height 1.8, Radius 0.35, Center Y 0.9), **Health**, **Weapon**, **PlayerController**.
3. Buat model dari Capsule/Cube sebagai anak `Player` (hapus Collider pada anak-anaknya).
   Buat objek kosong `Muzzle` di ujung senjata. Isi field `Weapon`: Cam = Main Camera, Muzzle, Gun Model, Muzzle Flash.
4. Pasang **ThirdPersonCamera** pada Main Camera, isi Target = Player. Isi `PlayerController → Camera Rig` dengan kamera itu.

### c. Musuh AI
1. Buat model tentara (Capsule + bagian lain) lalu tambahkan: **Capsule Collider**, **Health** (HP 75),
   **Nav Mesh Agent**, **EnemyAI** (isi `Muzzle`).
2. Buat objek kosong `GameManager`, tambahkan **NavMeshBaker**, isi `Environment Root` dengan objek induk
   medan (terrain + bangunan + pohon). NavMesh dibuat otomatis saat Play, tidak perlu Bake manual.
3. Duplikat musuh sebanyak yang diinginkan. Musuh otomatis mendaftar ke GameManager.

### d. Menghubungkan UI
Pasang **GameManager** pada objek kosong, lalu isi semua field (panel, teks TMP, tombol, `Player Health`, `Player Weapon`).
Tombol tidak perlu diisi event OnClick, karena GameManager mengaitkannya lewat kode.
Jangan lupa **EventSystem** di scene (dibuat otomatis oleh Unity saat membuat Canvas/Button lewat menu GameObject → UI).

## 7. Mengubah Tingkat Kesulitan

| Ingin mengubah | Lokasi |
|---|---|
| Jumlah musuh | `BattlefieldSetup.cs` → `EnemyCount` (lalu bangun ulang scene), atau duplikat objek Enemy di scene |
| HP musuh | Komponen `Health` pada Enemy |
| Damage / akurasi musuh | `EnemyAI` → `Damage`, `Hit Chance`, `Attack Interval` |
| Damage / amunisi senjata | Komponen `Weapon` pada Player |
| Kecepatan jalan/lari | Komponen `PlayerController` |
| Sensitivitas mouse | Komponen `ThirdPersonCamera` → `Sensitivity` |

## 8. Mengatasi Masalah

- **Teks tidak muncul / menu pesan TMP**: lakukan langkah 2.4 (Import TMP Essential Resources) lalu bangun scene lagi.
- **Error "InvalidOperationException: You are trying to read Input using the UnityEngine.Input class"**:
  jalankan menu *Battlefield Mini 3D → 0. Aktifkan Input Lama*, atau ubah manual di
  *Edit → Project Settings → Player → Other Settings → Active Input Handling = Both*, lalu restart Unity.
- **Semua benda berwarna pink**: project memakai pipeline berbeda. Pakai template *3D (Built-in)* atau *3D URP*,
  lalu bangun scene lagi.
- **Musuh diam di tempat**: pastikan objek `GameManager` punya `NavMeshBaker` dengan `Environment Root` terisi.
  Lihat Console untuk peringatan "tidak ada objek untuk di-bake".
- **Restart menampilkan error scene tidak ada di Build Settings**: buka *File → Build Settings* dan tambahkan scene (tombol *Add Open Scenes*).
- **Laptop lambat**: turunkan *Quality* di *Edit → Project Settings → Quality*, atau kurangi jumlah pohon pada `BuildProps` (angka 80).
- **Tidak ada suara**: pastikan *Mute Audio* di jendela Game tidak aktif. Suara dibuat otomatis lewat kode.

## 9. Ide Pengembangan Berikutnya

Pickup HP/amunisi, beberapa jenis senjata, gelombang musuh (wave), model karakter dari Mixamo + Animator,
minimap, dan build ke Windows lewat *File → Build Settings → Build*.
