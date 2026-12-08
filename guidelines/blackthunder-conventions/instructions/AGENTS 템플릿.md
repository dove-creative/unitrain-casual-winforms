# AGENTS 템플릿

## 1. 목적

이 문서는 프로젝트 루트 `AGENTS.md`의 기본 형식을 제공한다.

템플릿은 프로젝트 문서와 BlackThunder Conventions를 작업 전에 확인하게 하고, 대화·파일·검증에 관한 공통 작업 규칙을 에이전트에게 전달하는 것을 목적으로 한다.

## 2. 사용 방법

템플릿을 프로젝트 루트의 `AGENTS.md`로 복사한다.

`AGENTS.md`에는 작업 방법과 현재 적용되는 지침을 둔다. 역할과 관리 원칙은 [문서 양식](문서%20양식.md)의 AGENTS 절을 따른다.

코드 작업은 해당 언어의 컨벤션을 기본 문서로 읽는다. C 계열 문서와 언어별 문서에는 적용되는 공통 규칙도 함께 수록되어 있다. 템플릿의 개발 언어별 추가 확인 절은 현재 제공하는 [C# 컨벤션](../conventions/02.1.1.%20dove%20CSharp%20Convention.md), [Python 컨벤션](../conventions/02.2.%20dove%20Python%20Convention.md)과, 전용 문서가 없는 TypeScript에 적용하는 [C 계열 컨벤션](../conventions/02.1.%20dove%20CF%20Convention.md)을 기준으로 작성되어 있다.

## 3. AGENTS 템플릿

```markdown
# AGENTS

## 참조 문서

- 프로젝트 문서는 `docs` 폴더에 존재한다. 작업 시작 전, 관련 문서가 존재하는지 확인하고, 존재할 경우 해당 내용을 숙지한 후 작업을 시작한다.
- 공통 컨벤션과 작업 지침은 `guidelines/blackthunder-conventions`에 존재한다. 해당 경로가 없거나 비어 있다면 서브모듈이 초기화되지 않았을 수 있으므로 사용자에게 알린다.
- 코드 작업 시, 공통 규칙도 함께 수록된 해당 언어의 컨벤션을 기본 문서로 읽는다. 언어별 문서는 아래 개발 언어별 추가 확인을 따른다.
- 언어별 문서가 없는 C 계열 언어는 `guidelines/blackthunder-conventions/conventions/02.1. dove CF Convention.md`를 기본 문서로 읽는다. 그 밖의 언어별 문서가 없는 언어나 언어 간 공통 기준은 `guidelines/blackthunder-conventions/conventions/02. dove Common Convention.md`를 참고한다.
- 코드 컨벤션의 적용 우선순위는 프로젝트 지침·설정 → 언어별 컨벤션 → C 계열 컨벤션(해당 언어만) → 공통 컨벤션이다.
- 문서 작업 시, 별도 지침이 없다면 `guidelines/blackthunder-conventions/conventions/01. dove Documentation Convention.md`를 따른다.
- 작업 유형에 해당하는 구체적인 지침이 `guidelines/blackthunder-conventions/instructions`에 존재한다면 해당 지침을 따른다.
- 필요한 문서만 읽고 프로젝트와 관계없는 규칙을 임의로 적용하지 않는다.

## 언어

- 한국어로 대화할 때는 존댓말을 사용한다.
- 코드 내 주석은 영어를 사용한다.
- Git 커밋 제목은 영어를 사용한다.

## 파일 형식

- 문서의 내용과 관계를 해석하는 규칙이 명시된 구조화 언어로 작성한 문서는 해당 규칙에 따라 수정할 수 있다. Markdown 문서와 프로젝트에서 문법·스키마·의미 규칙을 정의한 모델·다이어그램 문서 등이 이에 해당하며, 익숙하지 않은 형식은 해당 규격을 먼저 확인한다. `.drawio`, `.ai` 등 도형·선·색상·배치를 자유롭게 구성하여 의미를 사람이 해석하는 범용 문서 파일은 사람이 직접 관리하므로 수정하지 않는다.
- 이 작업공간에서 코드 파일을 새로 작성하거나 수정할 때는 줄 끝을 Unix 형식인 `LF`로 유지한다.
- 일부 코드 파일은 UTF-8이 아닐 수 있다. `apply_patch`가 `invalid utf-8 sequence`로 실패하면 파일 손상으로 판단하지 말고, PowerShell/.NET에서 기존 인코딩으로 읽은 뒤 필요한 범위만 UTF-8로 저장한다(.md 등 단순 문서 파일의 경우 인코딩 검사를 하지 않아도 된다).

## 검증

- 별도 요청이 없다면 변경 규모에 맞춰 검증 범위를 정한다.
    - 이름 변경처럼 동작이 바뀌지 않는 변경은 빌드로 확인하고 테스트는 실행하지 않는다.
    - 메서드 추가·수정처럼 동작이 바뀌는 변경은 변경 범위에 해당하는 테스트만 실행한다.
    - 여러 모듈에 걸친 변경, 공개 API 변경, 빌드 설정·의존성 변경, 릴리즈·패키징 작업은 전체 테스트를 실행한다.

- 실행 시간이 길거나 외부 서비스·장비가 필요한 테스트는 먼저 사용자에게 확인한다.

## 개발 언어별 추가 확인

### C#

- C# 코드 작업 시 `guidelines/blackthunder-conventions/conventions/02.1.1. dove CSharp Convention.md`를 기본 문서로 읽는다.
- 대상 프레임워크, 언어 버전, nullable 사용, 다른 프로젝트와의 연동 방식은 `guidelines/blackthunder-conventions/instructions/플랫폼 기준 - CSharp.md`를 따른다.
- `.csproj`, `.props`, `.targets`, `.sln`, `.slnx` 같은 프로젝트 파일도 `LF` 적용 대상에 포함한다.

### TypeScript

- TypeScript 코드 작업 시 `guidelines/blackthunder-conventions/conventions/02.1. dove CF Convention.md`를 기본 문서로 읽는다.

### Python

- Python 코드 작업 시 `guidelines/blackthunder-conventions/conventions/02.2. dove Python Convention.md`를 기본 문서로 읽는다.
```

## 4. 검증 기준

- 파일명이 프로젝트 루트의 `AGENTS.md`인지 확인한다.
- 프로젝트 문서와 컨벤션 경로가 실제 구조와 일치하는지 확인한다.
- 적용되는 공통 규칙도 포함된 언어별 문서 또는 C 계열 문서를 기본 문서로 안내하고, 프로젝트 지침·설정을 우선하도록 안내하는지 확인한다.
- C# 프로젝트는 Unity 등과의 호환이 필요한지 확인하고, 플랫폼 기준 문서를 그대로 따를지 프로젝트 지침에서 조정할지 결정한다.
- LF 정책을 사용한다면 해당 파일 형식을 `.gitattributes`나 편집기 설정에도 반영한다.
