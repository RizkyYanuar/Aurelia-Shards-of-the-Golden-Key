# Aurelia · Modul menara

Generator Python untuk Blender dengan keluaran Godot 4. Setiap skrip membuat ulang scene kosong di proses Blender, menulis GLB ke `blender_env/exports/` dan PNG 1280 × 720 ke `blender_env/previews/`. File dengan nama yang sama akan ditimpa. Gunakan proses background tersendiri.

## Menjalankan di PowerShell

Dari root repo, gunakan lokasi Blender di komputer praktikum atau ubah variabel menjadi `$blender = "blender"` jika sudah ada di PATH.

```powershell
$blender = (Resolve-Path '..\Blender 4.5\blender.exe').Path
& $blender --background --factory-startup --python-exit-code 1 --python .\blender_env\build_all.py
& $blender --background --factory-startup --python-exit-code 1 --python .\blender_env\pintu_ruangan.py
```

Dari dalam `blender_env`, jalankan perintah berikut.

```powershell
$blender = (Resolve-Path '..\..\Blender 4.5\blender.exe').Path
& $blender --background --factory-startup --python-exit-code 1 --python .\build_all.py
& $blender --background --factory-startup --python-exit-code 1 --python .\lantai_batu.py
```

Ganti nama skrip untuk membuat satu aset. Runner mencetak vertex, triangle dan ukuran visual Blender (X, Y, Z) sebelum pemisahan vertex UV oleh glTF, ukuran file dalam byte serta hierarki (`anak < induk`). Material menggunakan PNG internal untuk warna, roughness dan normal. Generator memakai NumPy bawaan Blender atau jalur Python murni beresolusi lebih kecil. Render memakai Cycles CPU lalu mencoba EEVEE jika perlu.

## Grid Godot

Satuan meter, scale 1. Koordinat Blender (x, y, z) menjadi Godot (x, z, −y). Semua posisi di bawah memakai **Godot** dan mengacu pada origin modul.

| Aset | Penempatan |
| --- | --- |
| [lantai_batu](exports/lantai_batu.glb) | Pusat permukaan di Y = 0, dasar −0,30. Ulang setiap 4 m di X dan Z. Nat 24 mm, ubin turun sampai 14 mm dari bidang collision. |
| [dinding_menara](exports/dinding_menara.glb) | Tengah kaki dinding, X ±2, Z ±0,25, tinggi 4,50. Untuk lantai berpusat di nol, pasang di (0, 0, ±2). Putar 90° pada Y untuk sisi lainnya. |
| [sudut_lorong](exports/sudut_lorong.glb) | Pusat pilar di nol. Ujung sayap di (2, 0, 0) dan (0, 0, −2). Pusat dinding lanjutan di (4, 0, 0) dan (0, 0, −4), yang kedua diputar 90° pada Y. Pilar menjorok 0,35 m ke luar kedua sumbu. |
| [pintu_ruangan](exports/pintu_ruangan.glb) | Menggantikan satu dinding. Bukaan 2,40 × 3,20 m, lengkung dekoratif di atas lintel. Ambang visual 24 mm. Ornamen rune menonjol 39 mm per sisi dari tebal dinding. |
| [tangga_menara](exports/tangga_menara.glb) | Tengah kaki tangga di nol. Naik ke −Z, bordes tengah (0, 2.40, −5.24), lalu ke +X. Ujung keluar (6.44, 4.80, −5.24). Tempatkan pusat ubin berikut di (8.44, 4.80, −5.24). Sisakan ruang terbuka di atas tangga. |

Jarak antarlantai 4,80 m. Setiap bentang tangga memiliki 12 pijakan 0,32 × 0,20 m, lebar bersih 2,60 m. Dua ramp mulus menghubungkan elevasi 0 / 2,40 / 4,80 m. Atur batas kemiringan karakter di atas 32° dan uji floor snap saat menurun.

## Pintu dan collision

Instansikan GLB sebagai scene. Putar `DaunPintu_Kiri` (X = −1,20) dan `DaunPintu_Kanan` (X = +1,20) pada sumbu Y lokal masing-masing sebesar +90° dan −90° untuk membuka ke −Z. Tebal papan 0,12 m di luar aksesori. `KusenPintu` tetap diam. Duplikasikan material permukaan `IndikatorRune` bernama `Mat_RuneIndicator` sebagai override per instance sebelum mengubah emission dari DoorController.cs.

Mesh tanpa material berakhiran `-colonly` disembunyikan di PNG. Importir Godot membuat StaticBody3D dengan collision trimesh dari geometri sederhana itu, termasuk prisma berbentuk kotak. Collision daun adalah anak dari pivot masing-masing. Untuk pintu yang perlu mendorong karakter secara fisik, pertimbangkan AnimatableBody3D dan BoxShape3D di scene turunan. Set `INCLUDE_GODOT_COLLISION_SUFFIX = False` di `_env_common.py` untuk menghilangkan semua mesh collision saat build berikutnya.
