# Phân Tích Thẩm Mỹ Toàn Diện — Tại Sao Dự Án Đang Xấu & Lộ Trình Lột Xác

- **Ngày phân tích:** `2026-12-24`
- **Nguồn đối chiếu thực tế:** Ảnh chụp WebGL thực tế trong `Logs/` (`pw_genshin_clean2_1280.png`, `pw_genshin_clean2_390.png`, `pw_v3_mainmenu_1280.png`, `pw_ui_v2_hub_1280.png`, `pw_final_map_1280.png`, `pw_final_settings_1280.png`), toàn bộ shader/URP settings (`Assets/Settings/`, `Assets/Shaders/`), map builders (`CozyCafeMapBuilder*`, `OpenWorldCatTownBuilder`, `MainMenuDioramaBuilder`), và hệ thống UI (`Assets/Scripts/UI/`).

---

## 1. Kết Luận Thẳng Thắn: 6 Nguyên Nhân Gốc Làm Game Trông "Rẻ Tiền / Greybox"

### 1.1. Thế giới 3D dựng bằng khối hộp `CreatePrimitive` không texture (~250+ khối) trong khi tài nguyên 3D đẹp lại bỏ không
- **84 điểm gọi `GameObject.CreatePrimitive`** trên 9 script tạo ra toàn bộ sàn, tường, kiến trúc 5 chi nhánh, khu Phố Mèo Thế Giới Mở (`OpenWorldCatTownBuilder.cs` = **100% khối hộp**, 0 prefab), Main Menu Diorama (`MainMenuDioramaBuilder.cs` = **100% phòng & nội thất là khối hộp**, máy pha cà phê là 1 cục cube vàng nâu, ghế không có chân), ly cà phê trên bàn (`3` hình trụ chồng lên nhau), và toàn bộ 16 phụ kiện mèo (`CatWardrobeManager.cs` = 100% cầu/trụ).
- **0 texture trên toàn bộ vật liệu thủ tục:** Cả 3 builder (`CozyCafeMapBuilder`, `OpenWorldCatTownBuilder`, `MainMenuDioramaBuilder`) đều tạo `URP/Lit` một màu trơn, không có `_BaseMap`, không Normal Map, không Roughness Map.
- **Lãng phí tài nguyên có sẵn ngay trong repo:**
  - **20 model FBX nhà phố/công trình** trong `Assets/Assets/Models/` (`restaurant.fbx`, `town_hall.fbx`, `beach_hut.fbx`, `lighthouse.fbx`, `harbor.fbx`, `house_gen1..6.fbx`...) — **0 chỗ sử dụng**.
  - **39 prefab `Mnostva Art/FREE_Interiors_2`** (có sẵn `Cafe_Coffee_Cup_1`, `Cafe_Cup_1..5`, `Cafe_Plate_1`, `Cafe_Cookie_1`, `Cafe_Chemex_*`, `Cafe_Shelf_1`, `Cafe_Coffee_Bag_1..4`) bị bỏ qua để vẽ ly cà phê bằng 3 hình trụ!
  - **`Pack_FREE_PartyCharacters/Resources/Prefabs/Hats/`** có mũ đầu bếp/fedora/party thật nhưng `CatWardrobeManager` lại vẽ bằng hình cầu/trụ.

### 1.2. Hệ thống Ánh sáng, Bóng đổ & Post-Processing URP bị hỏng hoặc tắt sạch
- **Post-Processing chết hoàn toàn (`Assets/Settings/CafeVolumeProfile.asset:14-19`):** Cả 4 component (Tonemapping, Bloom, ColorAdjustments, Vignette) đều là `{fileID: 0}` (NULL) vì `CozyCafeMapBuilder.Branches.cs:255-293` quên gọi `AssetDatabase.AddObjectToAsset(comp, profile)`. Game mất hoàn toàn Bloom, màu phim ấm áp, và chiều sâu.
- **0 Lightmap nướng (Baked GI):** Dù có `Cafe_LightProbeGroup` và gắn cờ `ContributeGI`, dự án không có bất kỳ file lightmap `.exr`/`LightingData.asset` nào. Mọi góc phòng đều phẳng lì, đồ vật lơ lửng không có bóng tiếp xúc.
- **MSAA = 1 (Tắt khử răng cưa)** ở cả `PC_RPAsset.asset` và `Mobile_RPAsset.asset` → mép khối hộp và đồ nội thất bị răng cưa nặng.
- **Đèn điểm trong quán tắt bóng (`shadows: false`)** ở toàn bộ `CozyCafeMapBuilder*` & `MainMenuDioramaBuilder`; `Mobile_RPAsset` chạy `RenderScale = 0.8`, không Soft Shadow, không SSAO; `PC_Renderer` SSAO chỉ đặt `Samples: 1`, `BlurQuality: 0`.
- **Xung đột 2 bộ điều khiển đèn:** `WorldTimeWeatherManager.cs:165-183` ghi đè `_sunLight` ở tần số `15 Hz`, phá hỏng ánh sáng theme chi nhánh (ví dụ đè nắng trưa lên chi nhánh đêm `skyline_penthouse`) và không cập nhật ambient/fog theo ngày đêm.
- **Shader tùy biến thiếu ánh sáng thực:** `CozyCatRimLit`, `CozyStylizedFoliage`, `CozyInteractOutline` không nhận bóng đổ (`_MAIN_LIGHT_SHADOWS`), không có `ShadowCaster` pass, không nhận đèn phụ (`GetAdditionalLight`), không dùng `SampleSH` (nên mèo & cây tự phát sáng màu vàng ấm kể cả ban đêm), không trộn sương mù (`MixFog`). `CozyBeachOceanWater` tạo viền trắng hình chữ nhật quanh khối nước do tính bọt sóng bằng biên UV.

### 1.3. Không gian quán quá rộng (kiểu nhà kho) & góc Camera dìm hàng nhân vật
- Phòng quán kích thước **44m × 32m × 5.2m**, không trần, không phào chỉ, 3/4 tường trống trơn → trên ảnh chụp `pw_genshin_clean2_1280.png`, **~80% khung hình là nền sàn cam phẳng trống rỗng**.
- Camera mặc định quá cao và xa (`orbitPitch = 46°`, `currentDistance = 17.5m`), biến nhân vật thành một cục tròn xám khó nhận diện; không có làm mờ tường khi xoay camera (`CinemachineDeoccluder`).
- Thảm cửa có chữ xanh ngược bị cắt mất (`...ee / life`) trên ô đỏ ở góc dưới phải nhìn như lỗi texture.
- **Main Menu 3D Diorama (`pw_v3_mainmenu_1280.png`):** Tường vàng cháy sáng, mặt quầy trắng bệt mất luôn ly cà phê, bụi bay là hình vuông cứng, máy pha là cục gạch — trong khi repo **đã có sẵn `Assets/Resources/UI/mainmenu-bg.jpg`** vẽ 3D phong cách Pixar cực đẹp nhưng bị giấu đi!

### 1.4. Đụng độ 4–5 phong cách đồ họa hoàn toàn khác nhau
1. `mainmenu-bg.jpg`: render 3D phong cách Pixar mềm mại.
2. `ui_icons_atlas.png`: icon vẽ tay RPG cổ điển viền vàng.
3. `anime_barista.png`: chibi 2D phẳng nét viền đen đậm (vẫn bị ép cho đồng đội Co-op tại `NetworkPlayerController.cs:348-357` trong khi người chơi chính là 3D!).
4. Nhân vật/mèo 3D trộn 3 pack khác hẳn nhau (`Cookii Studio` Chibi + `PartyCharacters` hình viên thuốc + `LittleFriends` hoạt hình tròn trịa) đứng trong thế giới khối hộp kiểu Minecraft.

### 1.5. UI 99% là hộp chữ nhật vẽ bằng code, font mặc định xấu & lệch màu nặng
- **Chỉ có đúng 1 file ảnh UI (`ui_icons_atlas.png`)** trong toàn bộ dự án; 105 chỗ `AddComponent<Image>()` dùng hình chữ nhật trơn hoặc sprite bo góc trắng `72×72` tự vẽ bằng code (`UIArtPackGenerator.cs:45-81`).
- **Góc vuông lòi ra khỏi góc bo tròn:** `HeaderBar` (`UIModalBuilder.cs:139`), `ToastPill` (`ToastManager.cs:65`), thanh tiến độ `QuestHubUI.cs:146-195`, toàn bộ `SocialUI.cs` & `ChatBubble.cs` đều là ô vuông 90° cứng nhắc.
- **Lạm dụng `Outline` + `Shadow` của Unity (`UIModalBuilder.cs:126,258`):** Gây viền mờ răng cưa quanh nút bo tròn.
- **Font mặc định thô + trộn `LegacyRuntime.ttf`:** `TMP Settings.asset` dùng `LiberationSans SDF` (tĩnh, `m_fallbackFontAssets` rỗng) trong khi `Assets/SourceFiles/Fonts/Inter-Variable SDF.asset` có sẵn lại không được dùng. `SocialUI` và `ChatBubble` vẫn dùng `UnityEngine.UI.Text` cũ mờ nhòe.
- **Chữ quá nhỏ (< 10px ở 1280×720):** Thanh phím tắt, hộp nhiệm vụ, giờ trên minimap, mô tả card Hub bị nhòe mất dấu tiếng Việt.
- **Xung đột bảng màu & màu ngữ nghĩa sai:**
  - `OnlineLobbyUI` dùng nền **Kem Sáng** (`#FFF8F0`), mở Settings/Leaderboard lại bật modal **Nâu Đen** (`#1E1510`).
  - `UIThemeManager` hỏng: Theme 0 (Kem) bị `UIManager.WindowActions.cs:198` ghi đè thành Nâu Đen; `ApplyUITheme()` chỉ đổi đúng 3 object HUD.
  - Dùng màu đỏ `Danger` (`#C94A3D`) cho nút tích cực (`Phụng Trà Đón Khách`, `Nhận Nuôi Mèo`); 3 nút đáy màn hình trộn 3 màu chói (hồng neon + đỏ gạch + cam phẳng) và 2 hình dạng khác nhau.
  - 5/14 icon (`Coffee`, `Heart`, `Camera`, `Sun`, `Moon`) vẫn vẽ bằng hình học trắng thô sơ, nằm cạnh icon vẽ màu của `ui_icons_atlas.png` trong cùng 1 bảng `SanctuaryHubUI`.
  - World Map (`pw_final_map_1280.png`) & Minimap vẽ bằng các khối màu bệt kiểu MS-Paint + nút oval cầu vồng.

### 1.6. Bố cục Mobile 390px bị vỡ nghiêm trọng (`pw_genshin_clean2_390.png`)
- Canvas WebGL không khớp khung nhìn dọc → 2 dải trắng khổng lồ trên/dưới + thanh cuộn ngang.
- Thanh HUD trên cùng bị cắt mất 80% (mất tiền, ngọc, cấp, 6 nút phải, nhiệm vụ, minimap, hũ tụ bảo).
- Thanh phím tắt PC (`[E]`, `[Tab]`...) vẫn hiện trên Mobile với chữ ~6px không thể đọc; `UIResponsiveHUDFitter` thu nhỏ brute-force bằng `localScale` (`0.52–0.76`).

---

## 2. Lộ Trình Nâng Cấp Thẩm Mỹ 4 Giai Đoạn (Tác Động Lớn Nhất → Hoàn Thiện)

### Giai đoạn A — "Đổi Đời Ngay Lập Tức" (Ánh sáng, Post-Processing, Camera & Main Menu)
1. **Sửa `CafeVolumeProfile.asset`:** Dùng `AssetDatabase.AddObjectToAsset` lưu thật 4 override (ACES Tonemapping, Bloom dịu `threshold 0.9 / intensity 0.35`, ColorAdjustments ấm áp `PostExposure +0.15 / Saturation +12`, Vignette mềm `0.24`).
2. **Bật MSAA `4x` + Soft Shadows + nâng SSAO** trên `PC_RPAsset` & `PC_Renderer`; đặt `RenderScale = 1.0` + `SoftShadows` trên WebGL/Mobile.
3. **Thống nhất Ánh sáng & Shader:**
   - Gộp quyền điều khiển `_sunLight` giữa `CafeMapThemeManager` và `WorldTimeWeatherManager` (để không giật/đè màu đêm).
   - Nâng cấp `CozyCatRimLit`, `CozyStylizedFoliage`, `CozyInteractOutline` nhận `_MAIN_LIGHT_SHADOWS`, `SampleSH`, `GetAdditionalLight`, `MixFog`, và có `ShadowCaster` pass.
   - Bổ sung texture gỗ lát sàn / tường phào chỉ / thảm dệt (dùng texture sẵn có hoặc tạo procedural wood-plank/brick normal+albedo) thay cho bề mặt 1 màu trơn.
4. **Hạ thấp & thu gần Camera (`CafeCameraController`):** Giảm `orbitPitch` từ `46° → 32°–35°`, `currentDistance` từ `17.5m → 11.5m–13m`, thêm làm mờ tường tiền cảnh để thấy rõ mặt mèo, mặt nhân vật và đồ ăn trên bàn.
5. **Nâng cấp Main Menu ngay:** Thay diorama khối hộp cháy sáng bằng nền `mainmenu-bg.jpg` (có sẵn) + hiệu ứng parallax nhẹ + hạt bụi nắng tròn mềm + 1 bộ UI cùng tông Cozy Espresso/Cream nhất quán.

### Giai đoạn B — Thay Thế Khối Hộp Bằng Asset 3D Thật Có Sẵn Trong Repo
1. **Nội thất quán (`CozyCafeMapBuilder`):**
   - Thu gọn phòng từ `44×32m` xuống tỷ lệ ấm cúng (~`24×18m`) hoặc chia phân khu rõ ràng (sàn gỗ, thảm lớn, vách ngăn gỗ, cây xanh, đèn thả ấm) để triệt tiêu 80% khoảng trống chết.
   - Thay ly cà phê 3 hình trụ bằng prefab thật từ `Assets/ThirdParty/Mnostva Art/FREE_Interiors_2/Prefabs/` (`Cafe_Coffee_Cup_1`, `Cafe_Plate_1`, `Cafe_Cookie_1`, `Cafe_Chemex_*`, `Cafe_Coffee_Bag_*`).
   - Xóa hoặc sửa thảm cửa có chữ ngược `...ee / life`.
2. **Thế Giới Mở (`OpenWorldCatTownBuilder`):**
   - Dùng **20 FBX công trình sẵn có** trong `Assets/Assets/Models/` (`restaurant.fbx`, `beach_hut.fbx`, `lighthouse.fbx`, `harbor.fbx`, `town_hall.fbx`, `house_gen1..6.fbx`) dựng Phố Mèo thay cho khối hộp.
3. **Thống nhất phong cách nhân vật:**
   - Bỏ `Anime2DBillboardCharacter` 2D phẳng trên `NetworkPlayerController` → cho đồng đội Co-op dùng chung model 3D Chibi như người chơi chính (có bóng đổ thật).
   - Thay mũ hình cầu trong `CatWardrobeManager` bằng prefab mũ thật (`Pack_FREE_PartyCharacters/Resources/Prefabs/Hats/`).

### Giai đoạn C — Lột Xác UI/UX, Typography, Icon & Responsive Mobile
1. **Đổi Font chữ chuẩn Cozy/Modern:** Thay `LiberationSans SDF` bằng `Inter-Variable SDF` (đã có trong `Assets/SourceFiles/Fonts/`) hoặc font tròn ấm hỗ trợ đủ dấu tiếng Việt (`Be Vietnam Pro` / `Nunito` / `Quicksand`), cấu hình Dynamic SDF + fallback; migrate toàn bộ `SocialUI` & `ChatBubble` sang TMP.
2. **Thống nhất 1 Design System duy nhất:**
   - Đồng bộ bảng màu giữa `OnlineLobbyUI`, HUD và toàn bộ Modal (chọn 1 chủ đề chữ rõ — ví dụ **Warm Cream & Roasted Espresso**).
   - Xóa thanh top bar nâu đặc che màn hình → đổi thành các pill nổi bán trong suốt bo tròn có icon Kim Xu / Ngọc Trảo rõ ràng.
   - Đồng bộ 3 nút hành động đáy màn hình (cùng bo góc, cùng viền, màu ngữ nghĩa đúng — bỏ đỏ `Danger` khỏi nút `Phụng Trà`).
   - Nâng cỡ chữ tối thiểu (`>= 13–14px` body, `>= 12px` caption), gỡ `Outline` 4-pass nhòe viền và thay bằng khung 9-slice vẽ sạch (hoặc sprite bo tròn có viền sẵn trong texture).
3. **Hoàn thiện bộ Icon & Bản đồ:**
   - Mở rộng `ui_icons_atlas.png` phủ đủ 14/14 icon (xóa 5 icon SDF trắng thô + xóa nhãn `[OK]`, `[UP]`, `B1`, `ESP`, nút `""`).
   - Vẽ lại nền World Map & Minimap theo phong cách giấy da ấm áp đồng bộ với icon bản đồ.
4. **Sửa triệt để Mobile 390px:**
   - Sửa template WebGL full-viewport (không dải trắng, không scrollbar ngang).
   - Ẩn tuyệt đối thanh phím tắt PC trên màn hình hẹp/touch; dùng bố cục responsive riêng thay vì ép `localScale = 0.52`.

### Giai đoạn D — Đánh Bóng Cảm Giác Chơi (Game Feel & Animation)
1. Thay clip root-bob của Player bằng **7 clip Humanoid có sẵn** trong `Assets/SourceFiles/StarterAssets/ThirdPersonController/Character/Animations/` + bổ sung clip ngồi/uống/phục vụ từ Mixamo/KayKit/Quaternius (CC0).
2. Nướng Lightmap / Light Probes cho từng chi nhánh để có ánh sáng gián tiếp ấm áp và bóng tiếp xúc mềm.
