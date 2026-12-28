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

## Arena boss

1. Pasang res://Scenes/BossRoom.tscn sejajar dengan ruangan terakhir di level. Gunakan ConnectorSnap dengan Fixed Module = ruangan terakhir, Fixed Port = sisi pintu keluar, Moving Module = BossRoom, Moving Port = Entrance. Pastikan tersedia ruang sepanjang 48 m dan arena selebar 36 m.
2. Pada BossRoom, isi Progress dengan FloorProgress level dan Boss Scene dengan scene berakar EnemyBody. Hubungkan Arena pada CombatHud ke BossRoom. Jumlah ruangan mengikuti Required Rooms. Arena tidak menggunakan RoomEncounter agar tidak menambah hitungan mob.
3. Untuk boss melee lain, duplikasi KnightOfRuin.tscn. Sesuaikan Model, collision, label, statistik, animasi dan posisi BossSpawn. MeleeAI memakai Idle, Chase, Attack serta arah depan +Z. Untuk pola lain ganti komponen AI dan gunakan InsideArena untuk pengecekan batas.
4. Setelah semua ruangan bersih, tekan E di depan gerbang. Panel turun sekali dan jalur terbuka sampai level dimuat ulang. Boss muncul setelah gerbang terbuka. Signal BossDefeated dapat digunakan untuk hadiah dan akses ke lantai berikutnya.
5. Vestibule dan Arena adalah hasil GridMap dari MobRoomGenerator. Dinding ujung vestibule disediakan oleh dua ruang yang berbatasan. Pemisahan panel gerbang mengikuti material dan tinggi mesh gerbang_boss.glb saat ini.

## Fragmen dan perpindahan lantai

- Untuk lantai 1–3, tambahkan Scenes/FloorExit.tscn sebagai child BossRoom bernama FloorExit. Pilih Next Scene di Inspector. Shard dan Stairs memakai koordinat lokal arena. Jika mengubah bentuk tangga, sesuaikan marker Landing (pusat kapsul pemain) dan End Rail.
- Setelah boss mati, tekan E dekat fragmen di belakang arena. Naiki tangga, belok kanan di bordes, lalu tekan E di atas untuk pindah. Scene berikutnya dimuat berdasarkan path, jadi sertakan scene tujuan dalam preset ekspor game.
- Set FloorProgress.Floor sesuai nomor lantai. Fragmen unik per nomor lantai tersimpan selama satu sesi. Restart menghapus progres lantai saat ini dan berikutnya, mempertahankan fragmen sebelumnya. F6 langsung di lantai 2 memulai sesi baru tanpa fragmen.
- Scenes/Levels/floor_2_test.tscn berisi lorong masuk Crypt of Ashes. Sambungkan modul ke EntryCorridor/Connectors/ExitConnector dengan ConnectorSnap, lalu hapus TemporaryEndWall. Pertahankan BackWall. Tambahkan ruangan dan boss sesuai panduan di atas. Atur CombatHud.Arena dan Objective. Untuk lantai final gunakan signal BossDefeated untuk akhir game tanpa FloorExit.
