# Pertarungan jarak dekat

Jalankan floor_1_test.tscn, maju dan ambil cabang kiri dari spawn awal. Buka pintu dengan E. Serang dengan klik kiri. Saat gugur, R memuat ulang seluruh level.

## Menempatkan musuh

1. Duplikasi MobRoom2/GuardHallEnemies ke ruangan tujuan di scene level. Letakkan origin di pusat lantai lokal, di luar GridMap dan RoomCollision. Guard Hall memakai (0,0,24) dan Room Size 48 × 48.
2. Pilih Enemy Scene, Count dan Room Name di Inspector. Gunakan lantai datar persegi panjang yang bebas penghalang. Spawner mengacak sel tanpa pengulangan dan menggeser titik dalam separuh tengah sel. Jarak minimum untuk 8 musuh di sini 8 m. AI mengejar langsung dalam ruangan, tanpa navigasi mengitari rintangan.
3. Untuk tipe baru, simpan salinan Skeleton.tscn. Sesuaikan Model, CollisionShape3D, Health (Label3D), Max Health dan Display Name. MeleeAI memakai Model/AnimationPlayer dengan Idle, Chase, Attack dan arah depan +Z. Impact adalah fraksi durasi Attack. Sesuaikan Detection, Speed, Reach, Damage dan Cooldown. Ganti komponen AI untuk pola serangan lain.
4. Salin FloorProgress dan HUD sebagai anak root level. Hubungkan Hero ke Player dan Progress ke FloorProgress. Atur Required Rooms sesuai jumlah ruangan. Gunakan satu RoomEncounter per ruangan, sudah terpasang sebelum level dijalankan. FloorProgress menemukan semua encounter saat level dimuat dan menghitung masing-masing sekali. HUD menampilkan ruangan terakhir yang mencatat kematian. Floor, Fragments dan Objective diisi manual.
5. Player memakai Max Health, Immunity Seconds, Regen Delay (4 detik) dan Regen Per Second (10 HP). Shift kiri mengunci atau melepas kamera. Esc melepas kunci. R mengulang termasuk pengacakan posisi.
 - Layer 1 untuk penghalang statis dan pemain. Ray dari pemain mengabaikan badan pemain sendiri.
- Layer 2 untuk EnemyBody. Mask pemain mencakup layer 1 dan 2. Kapsul musuh sekaligus menjadi area penerima damage.
- SwordHitbox pada Player menggunakan query kotak sepanjang tulang Pedang_Bilah. Karena berupa query, kotaknya tidak muncul sebagai CollisionShape3D permanen dalam Debug Visible Collision Shapes.
- Hit Start dan Hit End memakai detik klip asli, bukan waktu dunia. Pada kecepatan 1,2x, 0,43–0,74 menjadi sekitar 0,36–0,62 detik. Jika berganti senjata, sesuaikan tulang, ukuran dan offset bilah dalam SwordHitbox.cs.
- Tidak ada kode khusus nomor lantai dalam sistem damage. Peta dan tema monster dipilih lewat susunan scene tiap level.
