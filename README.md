# Antigravity Snow

365일 내내 Google Antigravity 창 전체에 눈이 내리고, 채팅 입력창 상단 틈새에 자연스럽게 눈이 쌓이는 초경량 Windows 전용 투명 오버레이입니다.

> **비공식 커뮤니티 유틸리티 안내 (Unofficial Notice):**  
> 이 프로젝트는 Google Antigravity의 비공식 팬 유틸리티이며 Google과 관련이 없습니다. Antigravity 원본 파일(`app.asar` 등)을 전혀 수정하지 않으므로 앱이 업데이트되어도 안전하게 유지됩니다.

## 주요 기능

- **초경량 순수 Win32 엔진:** WPF 없이 32비트 premultiplied ARGB `DIBSection` + dirty-rect 부분 갱신 + 30fps 렌더링으로 CPU 약 **0.04%**, Private 메모리 약 **28 MB** 수준으로 동작합니다.
- **창 전체 눈 내림 + 채팅바 틈새 눈 쌓임:** Antigravity 창 전체에 은은하게 눈이 내리며, 채팅 입력창 상단 경계에 얇고 부드러운 눈더미가 쌓입니다.
- **완벽한 클릭 통과 & Z-순서 추적:** 마우스 클릭·스크롤·타이핑에 전혀 간섭하지 않으며, 다른 창을 띄우면 자연스럽게 그 뒤로 가려집니다.
- **트레이 메뉴 제어:**
  - 좌클릭: 눈 효과 켜기/끄기
  - 우클릭: `눈 효과 켜기`, `채팅바 눈 쌓임`, `눈송이 양` (`적게` / `Seasonal touches (기본)` / `많게`), `Windows 시작 시 자동 실행`, `종료`
- **유휴 시 자동 절전:** Antigravity가 최소화되거나 종료되면 렌더링과 픽셀 버퍼를 즉시 해제합니다.

## 설치 및 실행 (Windows 10 / 11)

### 방법 1: PowerShell 한 줄로 자동 빌드 & 설치 (추천 — SmartScreen 경고 없음)
아무 폴더에서나 PowerShell을 열고 아래 한 줄만 붙여넣으면 소스를 내려받아 Windows 기본 `csc.exe`로 1초 만에 로컬 컴파일한 뒤 `%LOCALAPPDATA%\AntigravitySnow`에 설치·자동 시작 등록·실행까지 한 번에 끝납니다.

```powershell
irm https://raw.githubusercontent.com/LJ-won/antigravity-snow/main/install.ps1 | iex
```

*(이미 저장소를 다운로드한 폴더 안이라면 `powershell -ExecutionPolicy Bypass -File .\install.ps1`로도 설치할 수 있습니다.)*

### 방법 2: 포터블 `.exe` 바로 실행
[GitHub Releases](https://github.com/LJ-won/antigravity-snow/releases/latest)에서 `AntigravitySnow.exe`를 내려받아 원하는 폴더에 두고 더블클릭하면 바로 실행됩니다.

### 제거 방법
아무 PowerShell 창에서 아래 한 줄만 실행하면 프로세스 종료, 시작 프로그램 해제, 설치 폴더 및 설정까지 깔끔하게 제거됩니다.

```powershell
irm https://raw.githubusercontent.com/LJ-won/antigravity-snow/main/uninstall.ps1 | iex
```

## License

[MIT](LICENSE)
