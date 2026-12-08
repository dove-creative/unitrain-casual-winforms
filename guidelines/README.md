# 프로젝트 지침

[BT Conventions](blackthunder-conventions/README.md)의 C# 규칙과 문서·폴더 구성을 적용한다.

- 원본: https://github.com/dove-creative/blackthunder-conventions
- 고정 리비전: 523bf8c867d399f0741211095d57465c55a14da3
- 제출물에는 문서 스냅샷을 포함한다. Git 연결이나 서브모듈 초기화는 필요하지 않다.
- Visual Studio 2022 17.14 호환을 위해 앱과 검사는 net9.0-windows를 사용한다. 이 과제에서는 실행 프로젝트의 최신 LTS 기본 기준보다 설치된 Visual Studio와의 호환을 우선한다.
- C# 문법은 9.0을 사용한다. global.json으로 .NET SDK 9.0.3xx를 선택한다.
- 코드의 이름·영역 구분·서식은 BT Conventions의 C# 규칙을 따른다. 네임스페이스는 BlackThunder.UniTrainCasual이다.
- src는 소스, packages는 외부 DLL·라이선스와 검사용 로컬 NuGet 패키지, dist는 Windows x64 독립 실행본, docs는 설명서·기획서·화면 자료, tests는 검사 코드와 대상별 테스트 문서이다.
- 코드 주석은 영어, 줄 끝은 LF를 사용한다.
- 설명서와 기획서는 docs에 두고 루트 README에서 연결한다.
- 검사는 [UniTest](https://github.com/dove-creative/unitest/tree/9abfb0e1dbe455a22304355a56d5be870a430714)의 상태-동작 지침과 테스트 작성 워크플로를 따른다. 패키지는 [packages](../packages/README.md)의 0.4.3을 사용하고, 모드는 실패 시 원인과 수정안을 보고한 뒤 대기하는 안전 모드이다.
