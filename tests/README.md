# 검증

검사는 [UniTest](https://github.com/dove-creative/unitest/tree/9abfb0e1dbe455a22304355a56d5be870a430714) 0.4.3과 NUnit 3으로 작성한 [UniTrainCasual.Tests](UniTrainCasual.Tests/UniTrainCasual.Tests.csproj)이다. 대상마다 상태-동작 표를 만들고, 표의 규칙을 기대 모델로 옮겨 UniTest의 Lab 하나가 동작 하나를 실행한 뒤 실제 게임 상태와 비교한다.

## 대상

| 대상 | 검증 범위 | 표 | 계획 | 결과 |
| --- | --- | --- | --- | --- |
| Input | 왼쪽·오른쪽 버튼과 Esc의 Hit·DoubleHit·Press 판정 | [표](UniTrainCasual.Tests/UniTest/Input/docs/01.%20Tables.md) | [계획](UniTrainCasual.Tests/UniTest/Input/docs/02.%20Plans.md) | [결과](UniTrainCasual.Tests/UniTest/Input/docs/03.%20Results.md) |
| Train | 운행 안내 정렬, GeoSystem 최단 선로, 시각별 열차 위치 | [표](UniTrainCasual.Tests/UniTest/Train/docs/01.%20Tables.md) | [계획](UniTrainCasual.Tests/UniTest/Train/docs/02.%20Plans.md) | [결과](UniTrainCasual.Tests/UniTest/Train/docs/03.%20Results.md) |
| Scenes | 씬 전환, 인트로, 화면 이동, 다이어그램 작성·수정, 운행·충돌, 종료 메뉴 | [표](UniTrainCasual.Tests/UniTest/Scenes/docs/01.%20Tables.md) | [계획](UniTrainCasual.Tests/UniTest/Scenes/docs/02.%20Plans.md) | [결과](UniTrainCasual.Tests/UniTest/Scenes/docs/03.%20Results.md) |

세 대상의 실행 요약은 [전체 결과](UniTrainCasual.Tests/docs/Result.md)에 있다.

## 구성

| 경로 | 내용 |
| --- | --- |
| UniTrainCasual.Tests/Support | 모델마다 독립된 게임 세계, 단일 스레드 실행 문맥, UniTest 실행·기록 도구 |
| UniTrainCasual.Tests/UniTest/<대상> | 대상의 UniTest 프로젝트와 NUnit 테스트, docs의 표·계획·결과와 실행 산출물 |
| UniTrainCasual.Tests/docs | 세 대상의 전체 결과와 빌드 기록 |

게임은 `Platform`의 시계·키 입력과 `MainResources` 싱글턴을 전역으로 사용한다. 검사는 모델마다 독립된 시계·키·`MainResources`를 가진 게임 세계를 만들고, 각 Lab이 실행 전에 자기 세계를 활성화한다. UniTest Inline 모드의 후보 실행이 스레드 풀에서 겹치지 않도록 단일 스레드 동기화 문맥에서 실행한다.

## 실행

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/verify.ps1
```

솔루션을 빌드한 뒤 대상별로 `dotnet test`를 실행하고, `날짜-시각-대상-unitest.trx`와 같은 이름의 로그를 각 대상의 docs 폴더에 저장한다. `-WriteRuns`는 UniTest의 노드 경로를 docs/Runs에, `-CaptureScreenshots`는 문서용 화면을 [docs/Resources](../docs/Resources)에 저장한다. 한 대상만 실행할 때는 각 계획 문서의 명령을 사용한다.

생성한 TRX와 로그는 로컬에 보관하고 Git 저장소에서는 제외한다. 결과 문서에는 해당 문서 폴더를 기준으로 한 산출물 파일명을 기록한다. [독립 실행본 기록](self-contained-last-run.txt)은 실행본 게시 후 .NET 미설치 환경을 흉내 낸 실행 확인 기록이다.

## 확인하지 못한 범위

검사는 실제 씬 코드와 그리기를 실행하지만 운영체제 입력을 주입하지는 않는다. 실제 창에서는 실행·화면 표시·초당 60프레임 유지를 확인했으며, 사용자 데스크톱의 마우스를 움직이는 수동 플레이 확인은 하지 않았다. 다른 PC, 다중 모니터 DPI 변경, Windows ARM64는 확인하지 않았다.
