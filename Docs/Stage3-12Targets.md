# Tahap 3 — 12 abu, dua fase

## Lingkup dan backup
- Audit awal: 97 objek abu unik (92 objek berkomponen state + 5 dekoratif tanpa state), 9 aktif di edit mode. Ini termasuk objek tersembunyi/tahap lama, bukan 97 renderer anak.
- Sebelumnya hanya 2 target masuk whitelist demo. Sekarang tepat 12 target unik memakai `AshPatch` yang sama: 6 instance natural yang sudah ada + 6 duplikat scene. Abu lain tidak masuk progres Tahap 3.
- Backup scene, seluruh skrip proyek yang relevan, `AshPatch.cs`, dan XR settings: lihat `C:\Users\AQIL\AppData\Local\Temp\opencode\twelve-backup-path.txt`.
- Tidak ada model, mesh asset, material asset, tekstur, shader asset, paket, atau scene baru dibuat pada revisi ini. Aset tangan gelap sebelumnya hanya disembunyikan.

## Gameplay
- `AbuTwoPileDemo` mempertahankan namanya demi referensi scene, tetapi kini menangani 12 target.
- Counter diturunkan dari state tiap target, bukan skor duplikat: Dry → Wet → Clean.
- Air/partikel Irsyad hanya membasahi. Sapu menolak abu kering dan tidak dapat membersihkan abu basah sebelum seluruh 12 target basah.
- Saat 12 target Clean, panel selesai muncul di scene yang sama. Seleksi alat dilepas lewat XRI supaya pointer dapat menekan tombol restart.
- Restart memakai `AbuSession.Request(Menu)`: reset PPE, alat, target, progres, fase, dan posisi awal. Alur dalam rumah/tahap lain tidak dibangun ulang.
- Attach sapu berada di `Broom Grip Attach - Handle Aligned`; GLB dan proporsi model tidak diubah.
- Kecepatan simulator outdoor 2,7 m/detik melalui provider XRI yang sudah ada. Kecepatan hardware tidak dinaikkan; override simulator dilepas jika HMD fisik terdeteksi.

## Distribusi final (X, Z dalam world space)
Semua target berada di paving outdoor yang didukung permukaan, di dalam pagar/batas rumah; Y sekitar 0,72173.

| Target | X | Z | Area |
|---|---:|---:|---|
| 01 | 4,40 | 4,60 | Paving tengah |
| 02 | 6,088 | 3,50 | Dekat akses masuk |
| 03 | 2,25 | 3,18 | Koridor kiri bed tanaman |
| 04 | 5,35 | 4,10 | Paving tengah |
| 05 | 5,15 | 3,30 | Dekat akses masuk |
| 06 | 7,80 | 2,98 | Akses masuk kanan |
| 07 | 2,40 | 4,65 | Jalur kiri outdoor |
| 08 | 3,35 | 5,20 | Jalur paving depan |
| 09 | 5,30 | 5,18 | Jalur paving depan |
| 10 | 6,20 | 5,00 | Jalur paving depan |
| 11 | 6,90 | 3,10 | Dekat akses masuk |
| 12 | 7,15 | 5,25 | Jalur paving depan |

Bed tanaman, support lantai kedatangan, abu dekoratif, rumah, dan pagar tidak dihapus atau dipindahkan. Penempatan diperbaiki setelah probe menemukan benturan/occlusion. Preflight ray dari posisi interaksi wajar menemukan target yang benar pada seluruh 12 lokasi (sekitar 1,25–1,55 m).

## UI yang dapat diedit
- Welcome: `Gameplay Locations - Carpet/Welcome UI Canvas`; ukuran diperbesar 1,5× tanpa memindahkan titik awal atau kamera.
- PPE: `XR Origin (XR Rig)/Camera Offset/Main Camera/Room Objective HUD`. Layout yang sudah diuji disimpan di RectTransform scene; stylesheet PPE runtime lama dinonaktifkan agar tidak menimpa edit Inspector.
- HUD: `Stage 3 HUD - Camera Following - Editable`, anak kamera, posisi lokal `(0,37; 0,23; 1,25)`. Ukuran fisik sekitar 0,468 × 0,429 m. Kanan atas dipilih untuk menghindari overlay simulator di kiri.
- Completion: `Stage 3 Completion - Editable`, anak kamera pada jarak 1,6 m, dengan tombol `ULANGI DARI AWAL - XR Button`.
- Header, label, font, ukuran panel, Image colors dan Button ColorBlock tetap berupa komponen UI scene. Copy dinamis/fase dan warna status HUD tersedia di Inspector `AbuTwoPileDemo`.
- `AbuCameraHUDVisibility` memakai shader bawaan Unity `GUI/Text Shader` melalui material sementara runtime (bukan file aset baru), supaya panel camera-follow tidak tertutup pagar. Geometri tetap world-space/stereo; raycast HUD dimatikan.
- Panel dan bar menggunakan sprite UI bawaan `UISprite` yang sudah tersedia. Referensi sprite lama ternyata kosong; ini diperbaiki agar `Image.Filled` benar-benar menggambar proporsi progres, bukan kotak penuh.

## Bukti pengujian
`input-test-4.json` di folder backup mencatat **dua putaran lengkap** melalui Keyboard/Mouse → XR Device Simulator → XRI:
- MULAI, tiga APD G/F, checklist, sarung biru, MULAI BERSIH.
- Pergerakan WASD tanpa modifier controller; konfigurasi 2,7 m/detik.
- Grab/equip/drop alat, larangan sapu kering dan larangan sapu basah sebelum semua target Wet.
- Seluruh 12 lokasi dikunjungi dengan WASD, masing-masing menerima Activate untuk Wet, lalu Activate sapu sampai Clean/renderer tersembunyi.
- Partikel air aktif, tint Wet berubah ke `(0,26; 0,25; 0,24)`.
- Progres tepat 12/12, panel selesai, restart lewat tombol XR UI.
- Pada kedua restart: counter nol, state Watering, APD lepas, renderer abu pulih, alat dan pemain kembali tepat ke posisi awal.
- Arah gagang/kepala sapu terhadap ray kanan memiliki dot product sekitar 0,99996.
- Probe lanjutan `left-and-hud-test.json`: tangan kiri berhasil grab/F-equip/drop penyiram dan sapu, Trigger kiri membasahi, partikel aktif, gate fase tetap berlaku; alignment sapu kiri sekitar 0,99994. Transisi PPE tetap lulus setelah layout disimpan sebagai komponen scene yang editable.
- Screenshot `hud-sprite-progress-proof.png`: HUD tetap terlihat saat melewati bidang pagar; bar air 1/12 memiliki fill 0,08333, bar sapu 0/12 kosong.

Pengaturan fokus input sementara untuk otomatisasi dikembalikan dalam `finally`. Tidak ada pemanggilan langsung Wet/Clean, equip, select, teleport atau restart sebagai bukti gameplay.

Meta Quest fisik, kenyamanan stereo, dan performa perangkat tetap **BELUM DIVERIFIKASI**.
