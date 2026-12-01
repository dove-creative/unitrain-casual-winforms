# 구현 자료

현재 프로그램의 설명·사용법·구조는 [프로젝트 설명서](프로젝트%20설명서.md)에, 핵심 경험과 진행 규칙은 [게임 기획서](게임%20기획서.md)에 정리하였다. 검증 절차와 실행 기록은 [tests](../tests/README.md)에 있다.

## 화면

Resources의 PNG는 UniTest 검사의 Scenes 고정 경로가 실제 SceneManager와 씬을 실행하여 엔진 버퍼의 보이는 영역(988 × 689)을 저장한 결과이다. 프로젝트 루트에서 `tools/verify.ps1 -CaptureScreenshots`로 다시 만든다.

1. 01-intro.png: 인트로와 스테이지 선택 버튼
2. 02-chapter.png: Stage 0 챕터 안내 화면
3. 03-diagram.png: 다이어그램 작성과 수정 후의 Tutorial 운행선
4. 04-running.png: 운행 중 시간 표시선과 열차 위치
5. 05-stage1.png: Stage 1 다이어그램과 대피선 선로
6. 06-collision.png: 충돌 후 종료 메뉴
7. 07-stage2.png: Stage 2 두 열차의 운행선
8. 08-stage2-running.png: 101 본선과 101-1 대피선에 정차한 두 열차

실제 데스크톱 캡처가 아니라 같은 그리기 코드의 엔진 버퍼이다. 창에 내보낼 때는 이 버퍼를 창 크기에 맞게 BitBlt·StretchBlt한다.

[resource-manifest.json](resource-manifest.json)은 src/UniTrainCasual.WinForms/Resources의 BMP 64개에 대한 원본 리소스 경로와 SHA-256을 기록한 파일이다.
