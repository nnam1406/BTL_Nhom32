# Piano Tiles — MI4090 (K69) · Bài tập lớn Lập trình game OOP

Game Piano Tiles bằng **C# / .NET 8**, giao diện **WinForms**, theo quy trình 5 bước và Checklist hai chiều A ↔ B
của hướng dẫn *XÂY DỰNG ỨNG DỤNG LẬP TRÌNH GAME (v2026)*.

> Đổi tên thư mục `PianoTiles_NhomXX_v2026` thành mã nhóm của bạn (ví dụ `PianoTiles_Nhom07_v2026`).

## Chạy game

Yêu cầu: **Windows 10/11** + **.NET 8 SDK** (Visual Studio 2022 17.8+ hoặc `dotnet` CLI).

```bash
dotnet build PianoTiles.sln -c Release
dotnet run --project src/PianoTiles.App -c Release
```

Hoặc mở `PianoTiles.sln` trong Visual Studio, đặt `PianoTiles.App` làm Startup Project rồi nhấn F5.

> **Tắt bộ gõ tiếng Việt khi chơi.** Unikey/EVKey ở chế độ Telex chặn phím (hai lần D liên tiếp thành "đ"), làm mất phím ở làn D.
> Chuyển sang gõ tiếng Anh (Unikey: Ctrl+Shift hoặc Alt+Z). Game sẽ tự tạm dừng và nhắc nếu phát hiện bộ gõ đang bật.

## Chạy test (không cần giao diện, chạy trên Windows/Linux/macOS)

```bash
dotnet test tests/PianoTiles.Core.Tests
```

## Cách chơi

| Thao tác | Phím / chuột |
|---|---|
| Chạm làn 1–4 | `D` `F` `J` `K` hoặc click chuột vào làn |
| Bắt đầu ván | `Space` hoặc nút **Bắt đầu** |
| Tạm dừng / tiếp tục | `Esc` |
| Lưu / tải | Trong màn Tạm dừng chọn **Lưu (slot 1)**; ở menu chọn **Tiếp tục** |

Luật chi tiết (R1–R12: có ô Chậm, ô Khiên, bài nhạc beatmap) xem [docs/GDD.md](docs/GDD.md). Phím và các thông số có thể sửa trong
`src/PianoTiles.Data/Assets/config.json` và `levels/level_XX.json` (thêm màn mới = thêm một tệp `level_07.json`).

## Cấu trúc (≥ 3 tầng, khớp Package Diagram)

```
PianoTiles_NhomXX_v2026/
├── PianoTiles.sln
├── src/
│   ├── PianoTiles.Core/        # C# thuần, KHÔNG phụ thuộc WinForms/Unity
│   │   ├── Entities/           # Tile, NormalTile, GoldenTile, Lane, Board, Song, LevelConfig, enums
│   │   ├── Rules/              # GameSession, GameLoop, RuleEngine, ScoreCalculator, SpeedController
│   │   ├── AI/                 # TileSpawner + ISpawnStrategy (Random / Pattern)
│   │   ├── Patterns/           # State, Command, Factory + Object Pool
│   │   ├── Interfaces/         # IInputProvider, ISaveStorage, ILevelLoader, ISpawnStrategy, ...
│   │   ├── Persistence/        # GameStateDto, HighScoreTable
│   │   └── Exceptions/         # InvalidLevelDataException, SaveCorruptedException
│   ├── PianoTiles.Data/        # JSON: level, save/load, high score, config (+ Assets/)
│   └── PianoTiles.App/         # WinForms: Scenes, BoardView, Input, Audio
├── tests/PianoTiles.Core.Tests/  # xUnit (unit + integration)
├── docs/                         # GDD, UML (PlantUML), Checklist A↔B, Playtest
├── .gitignore
└── README.md
```

## Đáp ứng Checklist (tóm tắt — bảng đầy đủ trong [docs/Checklist_AB.md](docs/Checklist_AB.md))

- **Luật chơi & Game Loop (A1.1):** `GameLoop` (Input → Fixed Update(dt) → View vẽ), luật tập trung ở `RuleEngine`.
- **Màn chơi & UC (A1.2):** 5 màn (3 Classic, 1 Arcade, 1 Zen) đọc từ JSON; 6 Use Case ↔ Scene.
- **Thực thể (A1.3):** ≥ 8 lớp thực thể/nghiệp vụ, có Enum, bất biến được bảo vệ.
- **Thuật toán (A1.4):** TT1 chấm lượt chạm O(1), TT2 phát hiện lỡ, TT3 sinh ô, TT4 đường cong tốc độ.
- **UML & Pattern:** State, Observer (event `On...`), Strategy, Factory Method + Object Pool, Command.
- **OOP/SOLID:** Core dùng interface (`IInputProvider`, `ISaveStorage`, `ISpawnStrategy`), tiêm qua constructor, không Singleton.
- **Kiểm thử:** 38 test xUnit; test `Core_DoesNotReference...` kiểm chứng Core không phụ thuộc đồ hoạ/Engine.

## Việc nhóm CẦN tự làm (không thể thay thế bằng mã sinh sẵn)

1. **Git:** tạo repo, commit theo nhánh `feat/core`, `feat/ui`, `feat/save`, … (≥ 10 commit cho 1 thành viên, chia đều nếu 2 người). `git log/blame` sẽ được dùng khi chấm.
2. **Vẽ UML** từ các tệp `.puml` trong `docs/` (PlantUML / draw.io) rồi xuất PNG/SVG cho báo cáo; đối chiếu lại với mã sau khi sửa.
3. **Điền cột Minh chứng** (trang báo cáo ↔ tệp `.cs`) trong `docs/Checklist_AB.md`.
4. **Playtest thật** theo `docs/PlaytestMatrix.md`, ghi bug và xác nhận sửa.
5. **Slide + Video demo + bản build (.exe)** và kiểm tra clean-room (`dotnet publish -c Release -r win-x64 --self-contained`).
6. Hiểu rõ từng lớp để **vấn đáp chéo** và **mở rộng trực tiếp** (ví dụ thêm một loại ô mới — xem `TileFactory.Register`).

## Nội dung hoàn thiện
- 6 màn (Classic ×3, Arcade, Zen, Item), 5 bài nhạc beatmap (`Assets/songs`), nhạc đệm theo bài (hợp âm chọn từ giai điệu của bài, đổi theo ô nhịp bạn chơi) + SFX, bật/tắt trong Cài đặt.
- 79 test xUnit, ma trận `docs/TestMatrix.md`; build sạch: `scripts/build.ps1` (Windows) / `scripts/build.sh` (chỉ test).
- Tài liệu: `GDD`, `UML_Class`, `StateMachine`, `Sequence_Tap`, `Package`, `BugLog`, `LiveOCP_Guide`, `Checklist_AB`, `PlaytestMatrix`, `GitPlan`, `SlideVideoOutline`.
- **Lưu ý:** mã chưa được biên dịch ở nơi tạo ra; hãy chạy `dotnet build`/`dotnet test` đầu tiên. Âm thanh được trộn bằng phần mềm và phát qua waveOut (winmm) trên một luồng nền riêng; lỗi âm thanh (nếu có) ghi vào `%TEMP%\pianotiles_audio.log`.
