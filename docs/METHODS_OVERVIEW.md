# Tổng hợp method và luồng hoạt động

Phạm vi: các script C# tùy chỉnh trong `Assets/Scripts` (không tính mã mẫu trong `Library/PackageCache`). README mô tả ứng dụng VR huấn luyện phản ứng cháy, nhắm Oculus Quest 2 và có tùy chọn giao tiếp bình chữa cháy vật lý qua Arduino. Nội dung dưới đây dựa trên source hiện có; cấu hình scene/Inspector cần kiểm tra thêm trong Unity.

## Kiến trúc

- **Chọn mode:** `ButtonBehaviour` ghi `GameSettings` rồi nạp scene.
- **Mô phỏng cháy:** `Fire`, `FireExtinguish`, `FireSpawner`, `SimulationStatus`, `RoomSmoke` quản lý cháy, phun, số lửa, khói và thắng.
- **Ứng phó:** `SearchFire`, `AlarmStatus`, `PhoneInteraction`, `PinPull`, `ArduinoInputHandler` theo dõi tìm lửa, báo động, gọi 102 và bình chữa cháy.
- **Hướng dẫn/đánh giá:** `WristMenu`, `Tutorial`, `IntroMessage`, `ScoringSystem`, `ObjectHint`, `FireExtictInfo`.
- **VR/NPC:** `Movement`, `HandController`, `Hand`, `ExtinguisherControllerMount`, `NPCBehaviour`, `NPCController`.
- `static event` là cơ chế nối chính giữa component. Các event chính: `Fire.fireStarted/fireOff`, `FireExtinguish.MissedFire/HitFire`, `AlarmStatus.alarmPulled`, `SearchFire.FireFound/PlanFound`, `SimulationStatus.GameWon`, `RoomSmoke.smokeThick`, `PhoneInteraction.calledEmergency`, `ScoringSystem.ScoreReady`.

## Luồng gameplay

1. Menu gọi `StartGuided`, `StartSelfGuided` hoặc `StartExtinguisherPractice`, đặt cờ mode rồi load scene.
2. Guided bật hint. Self-guided tắt hint; `FireSpawner.Awake()` tắt các lửa đặt sẵn và tạo lửa tại spawn point ngẫu nhiên. Practice tắt hint và không random lửa.
3. Lửa đạt kích thước cực đại thì `Fire.FireRegen()` phát `fireStarted`; `RoomSmoke` tăng fog và guided wrist menu hiện chỉ dẫn.
4. `SearchFire.FixedUpdate()` raycast nhận tag `FireTrigger` hoặc `FloorPlan`; `WristMenu` điều phối thứ tự tìm lửa, kéo báo động, xem sơ đồ.
5. `AlarmStatus.Update()` kiểm tra cần gạt, bật âm và phát `alarmPulled` lần đầu. `NPCBehaviour` bật NPC/tiếng la. Điện thoại nhận số qua trigger; gọi đúng `102` phát `calledEmergency`.
6. `PinPull.PullPin()` mở khóa bình; `FireExtinguish` bắn raycast khi đang phun. `Fire.ExtinguishFire()` chỉ giảm lửa nếu loại bình đúng.
7. Mỗi lửa tắt phát `fireOff`; `SimulationStatus` dừng timer khi tất cả lửa đã tắt rồi phát `GameWon`. Khói và NPC được dọn; self-guided tính điểm và wrist menu hiện kết quả.

## Danh mục method

### Mode, menu và tutorial

- **`ButtonBehaviour`:** `SwitchScenes(sceneName)` nạp scene; `StartGuided(sceneName)` bật hint; `StartSelfGuided(sceneName)` tắt hint; `StartExtinguisherPractice(sceneName)` bật practice và tắt hint; `QuitGame()` thoát.
- **`GameSettings`:** không có method; `ShowHints` và `ExtinguisherPractice` là cờ static tồn tại qua lần load scene.
- **`Tutorial`:** `NextSlide(skip)` đổi ảnh/nội dung hoặc load `mainScene` khi hết/bỏ qua; `BotTalkSound()` phát thoại của slide.
- **`IntroMessage`:** `Start()` ẩn intro ngoài guided hoặc chạy coroutine; `HideAfterDelay()` đợi thời lượng cấu hình rồi ẩn.
- **`WristMenu`:** `ToggleMenu(context)` bật/tắt canvas; `FireStartedHint`, `FireFoundHint`, `AlarmTriggeredHint`, `CheckedFloorPlanHint`, `DuckDownHint` xử lý hint theo event; `AlarmReminderAfterDuckDown()` nhắc lại sau 10 giây; `WonGame(...)` chuyển UI sang kết quả; `ShowScore(...)` hiển thị điểm; `NewHint()` phát âm báo và bật icon.

### Mô phỏng

- **`Fire`:** `SetExtinguishType(type)` đặt loại bình cần dùng; `ExtinguishFire(type)` từ chối loại sai hoặc giảm scale/radius và phát `fireOff` khi tắt; `FireRegen()` tăng kích thước rồi phát `fireStarted`; `ActivateHelper()`/`DeactivateHelper()` hiện/ẩn marker khi raycast trượt/trúng. `Awake`, `Start`, `OnDestroy` tạo target và quản lý event.
- **`FireExtinguish`:** `ActivateRaycast()`/`DeactivateRaycast()` bật/tắt phun và animation; `Update()` gọi raycast khi được phép; `ShootRaycast()` tìm collider tag `FireTrigger`, gọi `Fire.ExtinguishFire` và phát hit/miss; `OnCollisionEnter()` phát tiếng va chạm.
- **`FireSpawner`:** `Awake()` chỉ random ở self-guided; `DisablePreplacedFires()` tắt lửa dựng sẵn; `SpawnRandomFires()` tạo prefab và gán POWDER; `PickRandom(total,count)` Fisher–Yates chọn điểm không lặp.
- **`SimulationStatus`:** `Start()` đếm lửa và nghe `fireOff`; `Update()` tăng timer/kiểm tra thắng; `TurnFireOff()` tăng bộ đếm; `WonGame()` so số lửa tắt với tổng; `OnDestroy()` gỡ event.
- **`RoomSmoke`:** `Awake()` lưu fog scene; `Start()` nghe event và tìm camera; `Update()` tăng/giảm khói, cảnh báo khi khói dày, điều chỉnh theo chiều cao đầu; `HeightFactor()` tính độ nhìn khi cúi; `FireStarted()`/`FireOff()` cập nhật số lửa; `WonGame()` reset số lửa; `OnDestroy()` gỡ event và khôi phục fog.
- **`ScoringSystem`:** `Start()` chỉ đăng ký ở self-guided; `OnAlarmPulled()`/`OnCalledEmergency()` ghi nhận; `OnGameWon()` cộng 25 điểm báo động, 25 gọi 102 và 50/30/0 theo thời gian, phát `ScoreReady`; `OnDestroy()` gỡ event.

### Ứng phó và hướng dẫn

- **`SearchFire`:** `FixedUpdate()` raycast phát hiện lửa/sơ đồ; `CantFintYet()`/`CantCheckYet()` reset flag khi thứ tự hướng dẫn chưa đạt; `Start()`/`OnDestroy()` đăng ký/gỡ event.
- **`AlarmStatus`:** `Update()` bật/tắt còi theo góc cần gạt; `AlarmActivated()`/`AlarmDeactivated()` kiểm tra ngưỡng; `CantPullYet()` reset cờ; `WonGame()` tắt còi. `Awake`, `Start`, `OnDestroy` khởi tạo và quản lý event.
- **`PhoneInteraction`:** `OnTriggerEnter()` ghi số/xóa/gọi theo tag; `Update()` kết thúc trạng thái gọi khi audio xong; `UpdateText()` cập nhật UI; `EraseNums()` xóa số; `Call()` xác thực `102`; `StartCall(clip)` cập nhật UI/phát audio.
- **`PinPull`:** `PullPin()` đổi animator, bật bình, audio, animation tay cầm và particle; `OnTriggerEnter()` gọi khi tay chạm pin.
- **`ObjectHint`:** `ActivateHint(bool)` chỉ bật highlight khi `ShowHints` true.
- **`FireExtictInfo`:** `ShowInfo(bool)` bật/tắt canvas thông tin.

### VR, phần cứng, NPC và phụ trợ

- **`ArduinoInputHandler`:** `Start()` mở serial port (mặc định COM6, 9600); `Update()` đọc dòng `2` để kéo chốt, `1` để bật tia/k foam/audio, `0` để tắt; `OnDestroy()` đóng port. `ExtinguisherTransform` trả transform bình.
- **`ExtinguisherControllerMount`:** `Start()` ở practice tìm bình, tắt grab, đặt Rigidbody kinematic và gắn bình vào controller phải với offset; `Update()` áp rotation practice.
- **`Movement`:** `Update()` đặt tốc độ đi/chạy; `Running()` đọc action chạy.
- **`HandController`:** `Update()` đọc input XR và chuyển giá trị sang `Hand`.
- **`Hand`:** `SetGrip`, `SetTrigger`, `SetThumb`, `SetLeftGrip` đặt giá trị animation đích; `AnimateHand()` nội suy Animator; `ToggleVisibility()` bật/tắt mesh.
- **`NPCBehaviour`:** `Awake()` ẩn visual; `Spawn()` bật visual/tiếng la; `WonGame()` dừng tiếng và ẩn NPC; `Start`/`OnDestroy` quản lý event.
- **`NPCController`:** `Start()` lấy NavMeshAgent; `Update()` bắt đầu chọn đích mới; `RandomDestination()` chọn điểm NavMesh ngẫu nhiên trong bán kính và chờ timer.
- **`EventsFuncitonality`:** `Shoot()` tạo prefab nếu đã nhặt; `ShowInfo()`/`HideInfo()` hiện/ẩn canvas; `PickUp()`/`Drop()` đổi trạng thái nhặt. Có vẻ là hành vi thử nghiệm, không thuộc luồng bình chính.
- **`TestFunction`:** `SetMoveTowards(Vector3)` đặt hướng projectile thử nghiệm.
- **`LeftHandBehavior`:** `OnTriggerEnter()` log khi va chạm tag `1`; `Start`/`Update` trống.
- **`PinAnimationFinished`:** `OnStateExit(...)` hủy object animator khi animation state kết thúc.

## Các điểm cần xác minh

- `FireSpawner` ép lửa random dùng POWDER; bình trong self-guided phải cùng loại.
- `Fire.ExtinguishFire()` thu nhỏ lửa theo thời gian nhưng lửa cũng regen trong `Update()`, nên kiểm tra tốc độ phun so với regen và lần gọi tắt cuối.
- `Fire.fireStarted` chỉ phát một lần mỗi instance vì `isFireOn` không reset; nếu lửa được tái kích hoạt, `RoomSmoke` có thể không nhận lần cháy sau.
- `ArduinoInputHandler.Update()` gọi `ReadLine()` khi có byte, nhưng dữ liệu có thể chưa đủ newline và timeout 100ms; cần xử lý timeout. Xác minh serial port có chạy được trên target Android/Quest.
- `WristMenu.Awake()` đăng ký input chỉ trong nhánh `else` kiểm tra `wristText`; thiếu text có thể làm callback không được đăng ký. `Tutorial.Awake()` gọi `GetComponentInChildren` nhưng không gán kết quả cho biến khi reference trống.
- `ExtinguisherControllerMount.Update()` ghi rotation cố định `(30,0,0)` mỗi frame, có thể ghi đè rotation offset cấu hình ở `Start()`.
- Các tương tác phụ thuộc tag, parent hierarchy, scene object và reference Inspector được cấu hình đúng.

## Sơ đồ event

```text
Fire.fireStarted ──> RoomSmoke, WristMenu
FireExtinguish.HitFire/MissedFire ──> Fire helper target
Fire.fireOff ──> SimulationStatus, RoomSmoke
SimulationStatus.GameWon ──> WristMenu, RoomSmoke, NPCBehaviour, AlarmStatus, ScoringSystem
SearchFire.FireFound/PlanFound ──> WristMenu
AlarmStatus.alarmPulled ──> WristMenu, NPCBehaviour, ScoringSystem
PhoneInteraction.calledEmergency ──> ScoringSystem
ScoringSystem.ScoreReady ──> WristMenu
```
