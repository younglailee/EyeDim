# EyeDim 사용 설명서 / User Guide

Windows 11에서 야간 작업 시 간단한 단축키로 화면을 어둡게 해주는 경량 64비트 시스템 트레이 유틸리티입니다.

A lightweight 64-bit Windows 11 system tray utility that dims your screens with a simple hotkey for comfortable night work.

---

## 한국어

### 실행 방법
1. `EyeDim.exe`를 실행합니다. (화면 우측 하단 시스템 트레이에 달 모양 아이콘이 나타납니다.)
   - 실행에 **.NET 8 Desktop Runtime (x64)**이 필요합니다.
2. **`Ctrl + Alt + D`**를 누르거나 트레이 아이콘을 **좌클릭**하면 화면이 즉시 어두워집니다(기본 50%). 다시 누르면 원래 밝기로 돌아옵니다.
   - 마우스 클릭과 창 포커스는 방해하지 않으며, 마우스 커서는 원래 밝기로 유지됩니다.

### 트레이 메뉴 (아이콘 우클릭)
- **어둡게 켜기 / 끄기 (`Ctrl+Alt+D`)**: 화면 어둡기 전환
- **모든 모니터**: 연결된 모든 모니터의 어둡기 강도 일괄 선택 (`30%`, `50% (기본)`, `70%`, `80%`)
- **개별 모니터**: 모니터별로 `사용 안 함`, `전체 설정 따름`, 또는 개별 강도(`30%`, `50%`, `70%`, `80%`) 지정
- **Windows 시작 시 자동 실행**: 윈도우 로그인 시 자동 실행 켜기/끄기
- **종료**: 프로그램 종료

---

## English

### How to Use
1. Run `EyeDim.exe`. A crescent moon icon will appear in the Windows system tray.
   - Requires **.NET 8 Desktop Runtime (x64)**.
2. Press **`Ctrl + Alt + D`** or **left-click** the tray icon to toggle screen dimming (50% by default).
   - Mouse clicks and window focus pass right through the overlay, while the hardware mouse cursor stays bright and visible.

### Tray Menu (Right-Click Icon)
- **Toggle Dim (`Ctrl+Alt+D`)**: Turn screen dimming on or off
- **All Monitors**: Set a uniform dim level (`30%`, `50% (Default)`, `70%`, `80%`) across all displays
- **Per-Monitor**: Configure each monitor independently (`Disabled`, `Follow Global`, or `30%`, `50%`, `70%`, `80%`)
- **Start with Windows**: Enable or disable launching automatically at sign-in
- **Exit**: Close EyeDim

---

## License

MIT License — see [LICENSE](LICENSE).
