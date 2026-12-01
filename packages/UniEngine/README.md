# UniEngine 의존성

현대 C# UniEngine의 .NET Standard 2.1 배포 DLL 스냅샷이다.

- 저장소: https://github.com/dove-creative/uniengine
- 리비전: 461f788ce263c50598ba5c4bec20bdd15a4c9f16
- 원본 배포 해시: [source-manifest.json](Documentation~/source-manifest.json)
- 라이선스: [LICENSE.md](LICENSE.md), [Third Party Notices.md](Third%20Party%20Notices.md)

Core는 UniEngine의 GeoSystem과 USM을 사용한다. 런타임에는 UniEngine, BlackThunder.BlackboxSystem과 Microsoft.Bcl.AsyncInterfaces를 참조한다. .NET 9 소스 빌드에서는 UniEngine이 요구하는 System.Text.Json, System.Text.Encodings.Web, System.IO.Pipelines 10 DLL도 Directory.Build.props에서 명시적으로 참조하고 출력에 복사한다. System.Runtime.CompilerServices.Unsafe는 .NET 런타임의 어셈블리를 사용한다. 기존 .NET 10 독립 실행본은 런타임에 포함된 해당 프레임워크 어셈블리를 사용한다.
