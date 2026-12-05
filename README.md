# EyeDim

Windows 11에서 야간 작업 시 간단한 단축키로 화면을 어둡게 해주는 경량 64비트 시스템 트레이 유틸리티입니다.

A lightweight 64-bit Windows 11 system tray utility that dims your screens with a simple hotkey for comfortable night work.

---

## 한국어

### 주요 기능

- **전역 단축키 (`Ctrl + Alt + D`)**: 화면 어둡기 켜기/끄기 전환 (기본 50%)
- **클릭 통과 오버레이**: 마우스 입력과 창 포커스를 방해하지 않고, 하드웨어 마우스 커서는 원래 밝기로 유지
- **다중 모니터 지원**:
  - **모든 모니터**: 연결된 모든 모니터에 동일한 어둡기 강도(`30%`, `50% (기본)`, `70%`, `80%`) 일괄 적용
  - **개별 모니터**: 모니터별로 `사용 안 함`, `전체 설정 따름`, 또는 개별 강도(`30%`, `50%`, `70%`, `80%`) 지정
- **시스템 테마 추종**: Windows 11 다크/라이트 모드 설정에 맞춰 트레이 메뉴 테마 자동 전환
- **트레이 아이콘 좌클릭**: 어둡기 즉시 켜기/끄기 전환
- **자동 실행 & 설정 저장**: `Windows 시작 시 자동 실행` 지원, 설정은 `%LocalAppData%\EyeDim\settings.json`에 저장

### 빌드 방법

.NET 8 SDK(Windows, x64)가 필요합니다.

```powershell
dotnet publish -c Release -r win-x64 --no-self-contained -o publish
```

---

## License

This project is licensed under the [MIT License](LICENSE).

---

## English

### Features

- **Global Hotkey (`Ctrl + Alt + D`)**: Toggle screen dimming on/off instantly (50% by default)
- **Click-Through Overlay**: Passes through mouse clicks and window focus seamlessly while keeping the hardware mouse cursor bright and easy to spot
- **Multi-Monitor Control**:
  - **All Monitors**: Apply a uniform dim level (`30%`, `50% (Default)`, `70%`, `80%`) across all connected displays
  - **Per-Monitor**: Configure each monitor independently (`Disabled`, `Follow Global`, or a custom level `30%`, `50%`, `70%`, `80%`)
- **System Theme Aware**: Tray context menu automatically follows Windows 11 Dark / Light mode
- **Quick Tray Toggle**: Left-click the system tray icon to toggle dimming
- **Startup & Persistence**: Optional `Start with Windows` toggle; settings are saved to `%LocalAppData%\EyeDim\settings.json`

### Build

Requires .NET 8 SDK (Windows, x64).

```powershell
dotnet publish -c Release -r win-x64 --no-self-contained -o publish
```

---

## License

This project is licensed under the [MIT License](LICENSE).
