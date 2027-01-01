# Kernel Knight: AEGIS — Sistem Reward, Inventory, Upgrade & Hukuman Mati

Dokumen ini merangkum seluruh item *cyber-digital* Aethel-OS, fungsinya di dalam gameplay, cara pemakaian, lokasi di tiap map, serta mekanik hukuman mati (*Corrupted Data Leak*).

---

## 1. Ringkasan Item & Fungsinya

| Item | Fungsinya di Gameplay | Cara Pakainya |
| --- | --- | --- |
| **Data Packet** *(drop musuh)* & **Data Core Cube** *(balkon/sudut map)* | Mata uang (**`Data Bytes`**) untuk memperkuat Bit secara permanen. | Dekati **Checkpoint Terminal** lalu tekan **`U`** → beli **+1 Max HP** (`Integrity Matrix`, max +2) atau **+25% Damage** (`Needle Overdrive`, max +75%). |
| **Kernel Chips** *(4 chip tersembunyi)* | Buff pasif ala *Charm* Hollow Knight yang bisa diganti-ganti sesuai gaya main:<br>• **Swift-Hop Chip:** Cooldown Dash lebih cepat (`0.60s → 0.36s`)<br>• **Overclock Core:** Damage serangan `+30%`<br>• **Packet Leech:** Energy Heal dari musuh `+50%`<br>• **Firewall Plating:** `+1 Max HP` ekstra | Tekan **`I`** (atau klik ikon chip di pojok kanan atas) untuk membuka **Inventory** *(dan **`Tab`** untuk membuka **Minimap**)*, lalu klik chip yang sudah ditemukan untuk **Equip / Unequip** (maksimal **2 chip aktif** bersamaan). |
| **Backup Keys** *(3 kunci di ujung Room 2, 3, 4)* | **Item Quest Utama / Syarat Tamat** sesuai dialog Old Admin (mengaktifkan protokol *Cold Backup*). | Permanen tersimpan (`0/3 → 3/3` di Inventory, tidak pernah hilang saat mati). Siap disambungkan ke konsol *Cold Backup* / *Ending* atau syarat gerbang Boss. |
| **Corrupted Data Leak** *(muncul di TKP saat Bit mati)* | **Taruhan / hukuman mati** agar pemain berhati-hati: menampung semua **Data Bytes** yang jatuh + membuat kapasitas bar Heal (**Buffer**) retak menjadi maksimal **`66%`**. | Kembali ke lokasi mati lalu **sentuh / tebas / pogo** objek Data Leak untuk mengambil balik semua Data & memperbaiki bar Heal ke **`100%`** (plus bonus `+33` Buffer). Jika mati lagi sebelum sempat diambil, Data sebelumnya **hangus permanen (*overwritten*)**. |

---

## 2. Detail Upgrade Permanen di Checkpoint (`[U]`)

Saat berdiri di dekat **Checkpoint Terminal** mana saja:
- **`[W]` / `[E]`** → Rest & Save (HP penuh + simpan titik respawn).
- **`[U]`** *(Gamepad: `Y` / Triangle)* → Buka panel **UPGRADE**.

| Nama Upgrade | Efek per Level | Level Maksimal | Biaya (`Data Bytes`) |
| --- | --- | --- | --- |
| **Integrity Matrix** | `+1 Max HP` (hati permanen di HUD) | Lv 2 (`+2 HP` total → `7 HP`, atau `8 HP` dengan chip *Firewall Plating*) | Lv 1: **80** · Lv 2: **160** |
| **Needle Overdrive** | `+25%` Damage (Slash, Pogo, Counterattack) | Lv 3 (`+75%` total, dapat ditumpuk dengan *Overclock Core*) | Lv 1: **60** · Lv 2: **120** · Lv 3: **200** |

---

## 3. Lokasi Seluruh Collectible di Map

### A. Backup Keys (Quest Utama — 3 Item)
| ID Key | Nama | Scene / Map | Lokasi |
| --- | --- | --- | --- |
| `firewall_key` | **Firewall Backup Key** | `Room2` (Lantai 1) | Ujung kanan **Core Sanctum** (Panel 5) |
| `catacomb_key` | **Catacomb Backup Key** | `Room3_Underground` (Lantai 2) | Ujung kanan **Panel 8 Closing Vault** |
| `kernel_key` | **Kernel Backup Key** | `Room4_DeepUnderground` (Lantai 3) | **Ruang Pasca Bos** (sisi kiri setelah Arena Bos) |

### B. Kernel Chips (Buff Pasif Equipable — 4 Item, Max 2 Slot Aktif)
| ID Chip | Nama | Efek Pasif | Scene / Map | Lokasi |
| --- | --- | --- | --- | --- |
| `swift_hop` | **Swift-Hop Chip** | `-40%` Dash Cooldown (`0.60s → 0.36s`) | `Cavern1_Ethereal` | Platform kristal kanan atas (`Cavern1_RightHighPlat`) |
| `overclock_core` | **Overclock Core** | `+30%` Slash, Pogo & Counterattack Damage | `Room2` (Lantai 1) | Dek atas **Outer Ramparts** (`Ramparts_ArchTopDeck`) |
| `packet_leech` | **Packet Leech** | `+50%` Buffer Energy saat membunuh musuh | `Room3_Underground` (Lantai 2) | **Panel 4 High Deck** (`LowerP4_WideHighDeck`) |
| `firewall_plating` | **Firewall Plating** | `+1` Max Integrity Heart ekstra | `Room4_DeepUnderground` (Lantai 3) | Platform atas **01 Poros Masuk** (`DeepP1_MidRightPlat`) |

### C. Sumber Mata Uang (`Data Bytes`)
- **Drop Musuh (`DataPacketPickup`):** setiap `AdCrawler` / `SpyMoth` yang kalah menjatuhkan **3 × 5 = 15 Data Bytes** (memantul lalu tersedot magnet ke Bit).
- **7 Data Core Cubes (Cache Permanen Eksplorasi):**

| Scene / Map | Lokasi | Nilai |
| --- | --- | --- |
| `Room1_AethelCitadel` | Platform pilar-T atas (`MapBolong_TPillarPlat`) | `+35 Data` |
| `Cavern2_GothicArena` | Lengkungan kiri atas (`Gothic_LeftHighArch`) | `+40 Data` |
| `Room2` (Lantai 1) | Balkon kiri atas `Moonlit Entry` (`Moonlit_LeftUpperBalcony`) | `+40 Data` |
| `Room2` (Lantai 1) | Balkon kanan atas `Kanan` (`Kanan_FarRightHighBalcony`) | `+50 Data` |
| `Room3_Underground` (Lantai 2) | Platform tinggi kiri `Panel 1` (`LowerP1_LeftHighPlat`) | `+45 Data` |
| `Room3_Underground` (Lantai 2) | Dek atas `Panel 5 Pillar Bridge` (`LowerP5_CenterPillarDeck`) | `+50 Data` |
| `Room4_DeepUnderground` (Lantai 3) | Catwalk kanan atas `04 Ruang Maintenance` (`DeepP4_RightMidPlat`) | `+50 Data` |

---

## 4. Alur Gameplay Ringkas

```text
Lawan Musuh & Eksplorasi Map
   ├─► Dapat Data Bytes (Data Packet & Data Core Cube)
   ├─► Temukan 4 Kernel Chips & 3 Backup Keys
   ▼
Belanja Upgrade [U] di Checkpoint, Equip 2 Chip di Inventory [I], & cek Minimap [Tab]
   ├─► Jika mati: Data jatuh jadi Corrupted Data Leak + Buffer retak (66%)
   │   └─► Balik ke TKP (sentuh / tebas) untuk recover sebelum mati lagi!
   ▼
Kumpulkan 3/3 Backup Keys → Aktifkan Protokol Cold Backup (Ending)
```

---

## 5. Daftar Script & Asset Terkait

- **Save & Stat Multiplier:** `Assets/Scripts/Select Profile/ProfileData.cs`, `Assets/Scripts/Select Profile/ProfileSaveSystem.cs`
- **Pickup & Death Leak:** `Assets/Scripts/Gameplay/DataPacketPickup.cs`, `Assets/Scripts/Gameplay/WorldCollectible.cs`, `Assets/Scripts/Gameplay/CorruptedDataLeakPickup.cs`
- **UI & HUD:** `Assets/Scripts/UI/InventoryMenuController.cs`, `Assets/Scripts/UI/PauseMenuController.cs`, `Assets/Scripts/Player/IntegrityHud.cs`
- **Integrasi Gameplay:** `Assets/Scripts/Combat/EnemyBase.cs`, `Assets/Scripts/Environment/CheckpointTerminal.cs`, `Assets/Scripts/Player/PlayerHealthController.cs`, `Assets/Scripts/Player/PlayerCombatController.cs`, `Assets/Scripts/Player/PlayerController.cs`
- **Placement Scene & Auto-Import Sprite:** `Assets/Editor/SetupBackgroundTool.cs` (`V48`), `Assets/Editor/SetupPauseMenuAssets.cs`
- **Sprites (`Resources/`):** `Assets/Resources/Items/{DataPacket,DataCoreCube,BackupKey,KernelChip,CorruptedDataLeak}.png` & `Assets/Resources/UI/{InventoryPanelFrame,UpgradePanelFrame}.png`
