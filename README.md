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

