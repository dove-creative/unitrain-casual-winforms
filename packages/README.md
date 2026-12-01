# 외부 의존성

외부 DLL·라이선스와 검사용 로컬 NuGet 패키지를 이 폴더에 보관한다.

## UniEngine

[UniEngine](UniEngine/README.md)에는 프로젝트가 상대 경로로 참조하는 DLL과 원본 리비전·해시·라이선스를 보관한다. 앱·검사 프로젝트와 루트의 [Directory.Build.props](../Directory.Build.props)가 `packages/UniEngine` 경로를 사용한다.

## 로컬 NuGet 피드

검사 프로젝트는 UniTest를 이 폴더의 로컬 피드에서 복원한다. 루트의 [NuGet.config](../NuGet.config)가 `BlackThunder.UniTest`만 이 피드에 연결하며, NUnit과 테스트 SDK는 nuget.org에서 복원한다. 같은 버전의 패키지는 덮어쓰지 않는다.

## UniTest

| 항목 | 값 |
| --- | --- |
| 패키지 | `BlackThunder.UniTest` |
| 버전 | `0.4.3` |
| 파일 | [BlackThunder.UniTest.0.4.3.nupkg](BlackThunder.UniTest.0.4.3.nupkg) |
| 원본 커밋 | [9abfb0e1dbe455a22304355a56d5be870a430714](https://github.com/dove-creative/unitest/commit/9abfb0e1dbe455a22304355a56d5be870a430714) |
| SHA-256 | `133EEF305C41763F7CF17AC8B8951F50D215254DFE9CEB79BA28EE45DEC5A4CD` |
| 대상 | `netstandard2.1`, 런타임 의존성 없음 |
| 가져온 곳 | UniEngine 저장소의 `packages` 피드에 보관된 같은 패키지 |

2026-12-02에 파일의 SHA-256과 nuspec의 ID·버전·원본 커밋을 확인했다. 검사 프로젝트는 `[0.4.3]`으로 버전을 고정한다.
