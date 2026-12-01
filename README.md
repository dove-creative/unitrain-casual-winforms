# UniTrain Casual

UniTrain Casual은 열차 운행 다이어그램을 그려 출발·정차·이동 시간을 정하고 선로 위의 운행 결과를 확인하는 C# Windows Forms 철도 퍼즐이다.

과제 제출용 설명서는 [docs/프로젝트 설명서.md](docs/프로젝트%20설명서.md)에 있다.

<img src="docs/Resources/05-stage1.png" alt="Stage 1의 운행 다이어그램과 대피선 선로" width="800">

## 주요 기능

- 다이어그램 작성·수정: 역과 시각에 점을 찍거나 옮겨 열차의 운행 계획을 만든다.
- 열차 운행: 작성한 다이어그램에 따라 열차의 이동과 정차를 확인한다.
- 대피선 활용: 세 스테이지에서 왕복, 교행, 앞지르기 운행을 구성한다.
- 충돌 확인: 두 열차가 겹치면 화면 진동과 종료 메뉴를 표시한다.

다이어그램은 메모리에 보관하며 재시작·종료 시 사라진다. 목표 달성 판정과 점수 기능은 없다.

## 요구 사항과 실행 준비

### 독립 실행본

Windows x64 실행본은 [최신 릴리스](https://github.com/dove-creative/unitrain-casual-winforms/releases/latest)에서 ZIP 파일로 내려받는다. 압축을 풀어 dist 폴더 전체를 사용한다. .NET 런타임과 이미지가 포함되어 있어 별도 런타임 설치가 필요하지 않다. 실행 파일만 따로 옮기지 않는다.

### 소스 빌드

Windows와 .NET 9 SDK 9.0.3xx가 필요하다. [global.json](global.json)은 설치된 해당 계열의 최신 패치를 선택하며, 앱과 검사 프로젝트는 net9.0-windows와 C# 9.0을 사용한다.

명령은 이 README가 있는 프로젝트 루트에서 실행한다.

```powershell
dotnet build UniTrainCasual.sln -c Release -m:1 -nr:false
dotnet run --project src/UniTrainCasual.WinForms -c Release --no-build
```

Visual Studio를 사용한다면 2022 17.14 이상에 '.NET 데스크톱 개발'과 .NET 9 SDK를 설치하고 [UniTrainCasual.sln](UniTrainCasual.sln)을 연다. UniTrainCasual.WinForms를 시작 프로젝트로 지정한다.

UniEngine DLL과 UniTest 패키지는 [packages](packages/README.md)에 포함되어 있다. NUnit과 테스트 SDK가 캐시에 없다면 최초 복원에 NuGet 연결이 필요하다.

독립 실행본을 다시 만들 때는 아래 명령을 사용한다. 결과는 dist에 저장되며, 캐시에 없는 런타임 패키지를 받으려면 NuGet 연결이 필요하다. dist는 Git 추적에서 제외하고 릴리스 첨부 파일로 배포한다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/build.ps1 -Publish
```

## 빠른 시작

```powershell
.\dist\UniTrainCasual.exe
```

1. 인트로에서 Tutorial을 선택하고 챕터 화면의 아래 화살표를 누른다.
2. 빨간 열차 버튼을 누르고 100역 0초 → 101역 5초 → 100역 8초에 점을 찍는다.
3. 오른쪽 클릭으로 작성을 마친 뒤 재생 버튼을 누른다.

열차가 101역까지 갔다가 100역으로 돌아와 정차한다. 자세한 조작과 다른 스테이지의 예시는 [프로젝트 설명서](docs/프로젝트%20설명서.md)에 있다.

실행 시 사용자 문서 폴더 아래 BlackThunder/UniEngine/Projects/UniTrainCasual 폴더가 만들어진다. 예외가 발생하면 이 폴더에 진단 기록을 저장한다.

## 구성

| 경로 | 역할 |
| --- | --- |
| [src](src) | WinForms 창, 게임 객체, 씬과 이미지 리소스 |
| [packages](packages/README.md) | UniEngine DLL·고지와 UniTest 로컬 NuGet 패키지 |
| dist | 로컬 빌드 또는 릴리스 ZIP의 Windows x64 독립 실행본 |
| [docs](docs/README.md) | 프로젝트 설명서, 게임 기획서와 화면 자료 |
| [tests](tests/README.md) | 검사 코드, 상태-동작 표, 계획과 실행 기록 |
| [tools](tools) | 빌드·배포와 검사 스크립트 |

## 문서

- [프로젝트 설명서](docs/프로젝트%20설명서.md): 제작 목적, 주요 기능·화면, 실행 환경, 수업 활용, 문제 해결과 출처
- [게임 기획서](docs/게임%20기획서.md): 핵심 경험, 진행 규칙과 구현 범위
- [화면 자료](docs/README.md): 화면 이미지의 생성 방법과 원본 리소스 기록
- [프로젝트 지침](guidelines/README.md): 적용한 BT Conventions와 개발 환경 기준

## 테스트

소스 빌드와 같은 환경에서 아래 명령을 실행한다. UniTest 0.4.3과 NUnit 3으로 Input·Train·Scenes를 검사한다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/verify.ps1
```

대상별 계획, 로그 위치와 화면 저장 옵션은 [검증 안내](tests/README.md)에 정리되어 있다.

## 라이선스

이 프로젝트는 [MIT 라이선스](LICENSE.md)로 배포된다. 포함된 외부 구성 요소의 라이선스와 고지는 다음 문서를 따른다.

- UniEngine: [MIT](packages/UniEngine/LICENSE.md)
- UniEngine 포함 의존성: [서드파티 고지](packages/UniEngine/Third%20Party%20Notices.md)
- BT Conventions: [MIT](guidelines/blackthunder-conventions/LICENSE.md)
