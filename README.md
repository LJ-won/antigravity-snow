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

### 방법 1: 소스에서 직접 빌드 & 설치 (추천 — SmartScreen 경고 없음)
Windows에 기본 내장된 `csc.exe`로 1초 만에 로컬 컴파일 후 `%LOCALAPPDATA%\AntigravitySnow`에 설치하고 시작 프로그램으로 등록합니다.

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

### 방법 2: 포터블 `.exe` 바로 실행
GitHub **Releases**에서 `AntigravitySnow.exe`를 내려받아 원하는 폴더에 두고 더블클릭하면 바로 실행됩니다.

### 제거 방법
```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```

## License

[MIT](LICENSE)
