NAVAL STRIKE: NORTH ATLANTIC
==========================================
Unity 6.6.10f1 / 6000.6.10f1  | Windows 3D ship combat prototype

THIET KE MOI: PROJECT KHONG LIEN QUAN GAME HOUSEKEEPER / BACKROOMS.

1) MO GAME
- Giai nen ZIP. Trong Unity Hub: Add -> Add project from disk -> chon THU MUC NAVAL_STRIKE_6_6.
- Mo bang Unity 6.6 (6000.6.10f1).
- Cho Unity import textures va package Input System. Voi cac file 4K co the mat thoi gian.
- Unity co the tu tao Scene trong lan mo dau.
- NEU THAY UNTITLED: NHAN MENU: NAVAL STRIKE -> 01 - BUILD or REBUILD Ocean Battle.
- Mo Scene tai Assets/Scenes/NAVAL_STRIKE_Atlantic.unity, chon Game -> Play.
- Neu Unity hien "Input System native platform backend not enabled": bam Enable Restart.
- Neu Flydigi khong nhan: Edit -> Project Settings -> Player -> Active Input Handling = BOTH, restart.
- Dung che do XInput/DInput mapped Xbox gamepad cho tay cam Flydigi.

2) MUC TIEU
- Tieu diet 5 tau dich trong tong 7 muc tieu co AI.
- 1 ban do dai duong troi khoi, mat bien thay doi theo thoi gian; 4 dao lon va phao hieu.
- Tieu diet dich bang phao ham hoac ten lua co dan; cac tau chay no / chim xuong sau khi HP = 0.
- HUD co radar, target lock, thermal sight gia lap, sung/ten lua, HP, speed KT, result screen.

3) BAN PHIM / CHUOT
W/S: tang/giam luc keo tau  |  A/D: quay huong tau
Chuot: quan sat va xoay camera  |  Chuot trai: ban  |  Chuot phai: zoom ong ngam
1: phao  |  2: ten lua  |  Q: doi vu khi
TAB: chuyen muc tieu  |  T: Thermal white-hot  |  C: chase -> bridge -> di bo tren boong
R: sua than tau (co hoi phuc voi cooldown)  |  ESC: pause  |  ENTER: replay khi thua/thang
O che do di bo tren boong: WASD di chuyen, co tieng buoc chan.

4) TAY CAM GAMEPAD XINPUT
Analog trai: dieu khien tau / di bo  |  Analog phai: quay camera
RT: ban  |  LT: ngam  |  Y: chuyen muc tieu
X: doi vu khi  |  B: bat/tat thermal  |  R3: chuyen camera
LB: sua tau  |  START: pause  |  A: restart khi thua/thang

5) THAY TAU HOAC THAY BIEN: KHONG SUA MA GAMEPLAY
- Import model FBX/Prefab duoc cap phep vao project Unity.
- Chon menu NAVAL STRIKE -> 03 - SELECT SHIP AND OCEAN REPLACEMENT SLOTS.
- Trong Asset "NavalAssetLibrary" o Inspector, keo prefab vao:
  + Player Ship Prefab
  + Enemy Destroyer Prefab
  + Enemy Frigate Prefab
  + Submarine Prefab
  + Ocean Prefab
- Neu dung model co kich thuoc khac, chinh Model Scale / Offset tren asset.
- Hoac chon Prefab trong Project va vao menu 04/05/06 de gan ngay.
- Thoat Play Mode, chon 01 - BUILD or REBUILD Ocean Battle.
- Script AI, mau, missile, damage, task van gan tren GameObject CHA.
- Model OBJ mac dinh tu tao trong Assets/Models/.
- Tinh nang thay ocean khac co the can chinh buoyancy/sea height de khop voi song moi.

6) EXPORT GAME WINDOWS
- Unity menu NAVAL STRIKE -> 07 - BUILD WINDOWS GAME (x64)
- Chon thu muc dau ra. Unity tao .exe va thu muc _Data cho Windows.
- ZIP nay LA UNITY PROJECT; KHONG chua .exe da build.

7) CHAT LUONG HINH ANH / DUNG LUONG
- File texture nguon: 4K cho may bo Albedo/Normal/Metallic-Smoothness va ocean 4K.
- Khi import lan dau, AssetPostprocessor gioi han maxTextureSize=2048 de giam RAM/VRAM.
  Co the doi 2048 -> 4096 o Assets/Editor/NavalTextureImporter.cs, reimport textures.
- Day la model tau procedural co hull, boong, phong lai, thap radar, phao, be ten lua,
  phao hieu, phu kien; CHUA PHAI model photogrammetry/AAA.
- Thermal image effect la white-hot shader gia lap, khong mo phong nhiet vat ly day du.
- Khong the dam bao code build thanh cong khi chua duoc thu truc tiep bang Unity.

8) HUONG DAN SU DUNG ASSET U BOAT (NHO BAN CO CHON)
- U Boat by CGindi: https://assetstore.unity.com/packages/3d/vehicles/sea/u-boat-299720
- Unity Asset Store -> Add to My Assets -> Package Manager -> My Assets -> Download/Import.
- Chon prefab/FBX tau ngam, keo vao o Submarine Prefab (NAVAL STRIKE menu 03) -> Rebuild.
- Asset Store model khong nam trong zip nay vi quyen su dung/phat hanh rieng.

9) LUU Y
- Khong copy thu muc Library khi chia se project qua Git.
- Neu Unity Console bao loi C# mau do, chup DONG LOI dau tien de sua.
- Chuc nang baseline da duoc soan code va kiem tra cau truc, CHUA CO MINH CHUNG UNITY EDITOR CHAY.
- Bao cao do an nen dung screenshot sau khi mo va choi duoc thuc te.
