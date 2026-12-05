# EyeDim

Windows 11에서 야간 작업 시 간단한 단축키로 화면을 50% 어둡게 해주는 경량 시스템 트레이 유틸리티입니다.

## 주요 기능

- **전역 단축키 (`Ctrl + Alt + D`)**: 화면 어둡기 켜기/끄기 전환
- **클릭 통과 오버레이**: 마우스 입력과 창 포커스를 방해하지 않고 모든 모니터에 어두운 오버레이 적용
- **시스템 트레이 메뉴**:
  - 트레이 아이콘 좌클릭으로 즉시 전환
  - 어둡기 강도 선택 (`30%`, `50% (기본)`, `70%`, `80%`)
  - `Windows 시작 시 자동 실행` 지원
- **설정 저장**: 선택한 어둡기 강도는 `%LocalAppData%\EyeDim\settings.json`에 저장

## 빌드

.NET 8 SDK(Windows)가 필요합니다.

```powershell
dotnet publish -c Release -r win-x64 --no-self-contained -o publish
```
