# Menyambung ruangan Aurelia

Build C# dahulu. Jalankan `Levels/floor_1_test.tscn` dengan F6. Pemain mulai di (4, 1, 40). Arahkan ke X = 6 dan jalan ke −Z. Tekan E di setiap pintu.

## Susunan contoh

| Modul | Posisi | Rotasi Y | Sambungan |
| --- | --- | --- | --- |
| MobRoom | (4, 0, 0) | 0° | North ke Entrance |
| Corridor | (6, 0, 0) | 0° | Exit ke North ruangan kedua |
| MobRoom2 | (8, 0, −12) | 180° | North ke Exit |

Kedua ruangan memakai scene sumber yang sama. Pintu masing-masing memiliki status sendiri. Jangan mengedit sumber bersama jika hanya satu ruangan yang ingin diubah.

## Membuat jalur ke ruangan ketiga

1. Buka `mob_room.tscn` langsung. Gunakan **Scene → Save Scene As** menjadi `mob_room_through.tscn` sebelum mengubah apa pun. Aktifkan North dan South dengan indeks 6. Centang **Generate Room**, lalu Ctrl+S. Untuk lebar berbeda, gunakan indeks 1 sampai lebar dikurangi 2. Untuk East dan West acuannya kedalaman.
2. Di level, ganti instance MobRoom2 dengan instance baru dari `mob_room_through.tscn`. Jika ingin mempertahankan EntryLight, pindahkan lampu ke instance baru sebelum menghapus instance lama, kemudian atur posisi lokal lampu (4.25, 4, 1.2). Beri nama instance baru MobRoom2.
3. Drag `corridor.tscn` dan `mob_room.tscn` ke root level. Beri nama Corridor2 dan MobRoom3. Semua modul harus sejajar di Scene Tree, dengan scale (1, 1, 1).
4. Pilih node **ConnectorSnap**. Isi dua kolom Module dengan drag node dari Scene Tree. Pilih Port dari dropdown. Centang **Snap Now** pada setiap baris tabel, berurutan.

| Fixed Module | Fixed Port | Moving Module | Moving Port |
| --- | --- | --- | --- |
| Corridor | Exit | MobRoom2 | North |
| MobRoom2 | South | Corridor2 | Entrance |
| Corridor2 | Exit | MobRoom3 | North |

5. Simpan level. Dengan modul default, posisi sambungan kedua ada di (6, 0, −60) dan pintu ruangan ketiga di (6, 0, −72). Tambahkan cahaya sesuai kebutuhan. Lampu pada contoh level adalah anak instance di level.

## Variasi lorong

Buka `corridor.tscn` langsung, Save Scene As untuk membuat varian. Pilih root, atur parameter, centang **Generate Corridor**, lalu simpan. Generator mengganti GridMap, anak CorridorCollision dan Connectors. Tempatkan dekorasi di node terpisah. Simpan cadangan sebelum regenerasi karena tool tidak menyediakan Undo khusus.

- **Length Tiles** mengatur panjang jalur utama (minimal 3). Satu tile = 4 m. **Branch Tiles** mengatur panjang tambahan tiap cabang, di luar tile simpang. **Wall Levels** mengatur tinggi per tingkat 4,5 m. Lebar antarsumbu dinding 4 m, ruang bersih 3,5 m.
- Entrance selalu berada di origin. Nama port mengikuti koordinat lokal sebelum modul diputar.
- Straight memiliki Exit. TurnRight memiliki East. TurnLeft memiliki West. Tee memiliki East dan West. Cross memiliki Exit, East dan West. Belokan dan Tee bercabang di tile terakhir, Cross di tengah.
- Setiap ujung terbuka perlu modul lanjutan atau penutup agar pemain tidak jatuh.

## Cara kerja Snap Now

Marker berada di tengah ambang. Arah −Z lokal menghadap keluar. Snap menyamakan pusat kedua marker dan membalik arah hadap 180° dengan memindahkan satu modul saja. Tidak ada perhitungan ulang saat bermain. Setelah panjang atau posisi modul berubah, ulangi snap dari hulu ke hilir. Periksa tampak atas untuk mencegah tumpang tindih ruangan. Snap tidak mengecek ruang kosong dan tidak memindahkan modul lain secara berantai.

Gunakan **Debug → Visible Collision Shapes** saat menjalankan level untuk memeriksa sambungan.
