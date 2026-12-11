# Table CSV 로더

Latecia의 [ProtoData.cs](https://gitlab.smartstudygames.com/project-latecia/project-latecia/-/blob/dev/Latecia.Client/Assets/_Scripts/Shared/Proto/ProtoData.cs)와 같은 폴더의 `Converters`를 이식한 공통 CSV 로딩 코드입니다. 이 프로젝트에서는 `Proto`/`proto` 명칭을 `Table`/`table`로 변경했습니다.

## 기능

- CSV → `JArray`/`JObject`, `[JsonProperty]` 기반 타입 역직렬화
- 목록, 정수 ID·문자열 ID 사전, 그룹별 하위 사전
- `SID,Value` 형식 설정 CSV → 설정 객체
- `TypeInfo.AddMember`를 통한 다른 CSV의 행 참조
- `TypeInfo.AddSub`를 통한 하위 타입 선택 및 별도 CSV 참조
- 전체 테이블 생성 후 `IDeserializeCallback`, `TableTestContext` 지연 검증
- `RawJsonConverter`의 셀 내부 JSON, `RawStringConverter`의 `||` 목록 및 쉼표 필드
- Unity 벡터·정수 벡터·Quaternion·Color·Color32 및 `BundlePath` 변환
- SheetLoader 공통/언어 CSV를 첫 유효 열의 키로 병합하고 쉼표 배열을 읽는 기능

원본의 전투·계정·공간 테이블 초기화는 Word의 `QuestionTable` 정의로 교체했습니다. 해당 게임의 외부 FixMath 타입은 등록하지 않으며, 추가 타입은 `TableJsonUtils.Settings.Converters`에 변환기를 등록할 수 있습니다. 복사한 Unity 변환기의 MIT 고지는 각 소스 파일에 보존했습니다.

## Word 데이터 로딩

Editor나 파일 접근이 가능한 환경에서는:

```csharp
var data = TableLoader.LoadDirectory(
    System.IO.Path.Combine(UnityEngine.Application.dataPath, "Data"), "ko");
TableData.SetTableData(data);

var question = data.Questions.Get(1);
var answers = question.Answers;
var stage = data.Questions.SubDictionary[question.Stage];
```

`Assets/Data/base.csv`의 `id,stage,order`와 `Assets/Data/ko/base.csv`의 `id,question,answer,hint,explanation`을 병합합니다. `explanation`(해설)은 선택 컬럼이라 없거나 비어 있으면 빈 문자열입니다. `support.txt`는 `TableLoader.GetSupportedLanguages(directory)`로 읽습니다. 언어를 생략하면 공통 CSV만 읽습니다.

플레이어 빌드의 `Assets/Data`는 일반 파일 경로로 접근할 수 없습니다. Inspector 참조나 Addressables 등으로 얻은 `TextAsset`을 전달합니다. 언어 폴더를 재귀적으로 섞어서 전달하지 말고 공통/선택 언어 목록을 각각 전달합니다.

```csharp
var data = TableLoader.Load(commonCsvAssets, koreanCsvAssets);
TableData.SetTableData(data);
```

## 문제 시트의 해설 컬럼

문제 시트(`env/sheet.json`의 `spreadsheetIds`)의 문제 탭에 `explanation` 컬럼을 추가하고 번역 통합 문서(`localizationSpreadsheetIds`)의 각 언어 탭에 해설 번역을 둡니다. `question`·`answer`·`hint`와 같은 `LocalizeString` 컬럼이며, `hint` 다음에 두는 것을 권장합니다. SheetLoader로 다시 내려받으면 언어별 `base.csv`에 `explanation` 컬럼이 생기고 `QuestionTable.Explanation`으로 읽습니다. 해설이 없는 문제는 게임에서 `정답은 ‘…’예요.`를 대신 표시합니다.

## 타이틀씬 초기 로드

빌드 씬 순서는 `LogoScene → TitleScene → GameScene`입니다. 기존 로고의 5초 노출 후 타이틀로 이동하고, `TitlePage`가 `Application.systemLanguage` 기준으로 테이블을 비동기 로드합니다. 현재 클라이언트의 임시 언어 정책은 한국어 `ko`, 영어 `en`, 일본어 `jp`, 그 외 언어는 `en`입니다. 지원 여부는 기존 `support.txt`를 기준으로 검사하며 선택 언어와 영어가 모두 없으면 로드를 실패 처리합니다.

`TableRuntimeLoader.LoadAsync`는 Addressables로 지원 언어 목록과 공통/선택 언어 CSV를 읽습니다. `TableLoader.LoadAsync`는 메인 스레드에서 TextAsset 내용을 복사하고 CSV 병합·역직렬화를 백그라운드에서 수행합니다. 로드가 성공한 뒤에만 타이틀이 `TableData.Current`를 설정합니다. 씬을 벗어나면 결과 게시를 취소하고 Addressables 핸들을 해제합니다. 기존 동기 API도 유지합니다.

타이틀의 `IsLoading`, `IsLoaded`, `Language`, `LoadException`으로 로딩 결과를 확인합니다. 로딩 중에는 시작 버튼을 비활성화하며, 완료 후 시작 버튼으로 게임씬에 진입합니다. 실패 시 타이틀에 머무르며 재시도 버튼을 표시합니다. 언어 정책·시각 구성·시작/재시도 버튼은 기획의 미정 항목에 대한 현재 구현 기본값이며, Firebase와 광고 초기화는 아직 포함하지 않습니다.

**테이블 배포 정책: SheetLoader가 내보낸 평문 CSV를 그대로 프로젝트에 넣어 빌드에 포함합니다. CDN은 쓰지 않습니다.** `SheetLoader/run.sh`의 출력 폴더는 `env/sheet.json`의 `output`(`../client/Assets/Data`)입니다. SheetLoader 저장소의 `SheetEncryptor`(`.dat` 암호화)와 `SheetUploader`(S3/Azure/R2 업로드)는 이 프로젝트에서 사용하지 않습니다. `Tables` 그룹은 `Local.BuildPath`/`Local.LoadPath`를 유지하고, 원격 카탈로그(`BuildRemoteCatalog`)는 끈 상태로 둡니다.

Addressables의 `Tables` 그룹은 다음 항목을 포함합니다. 추가 CSV나 언어를 내보내면 해당 에셋도 같은 기준으로 등록합니다. CSV 원본은 `Assets/Data`에 유지하며 플레이어에서 파일 경로로 직접 읽지 않습니다.

| 에셋 | 주소/라벨 |
| --- | --- |
| `support.txt` | 주소 `Tables/SupportedLanguages` |
| 공통 CSV | 라벨 `Tables.Common` |
| 언어별 CSV | 라벨 `Tables.ko`, `Tables.en`, `Tables.jp` |

플레이어 빌드 시 Addressables 콘텐츠를 함께 빌드하도록 설정했습니다(`BuildWithPlayer`). 현재 비동기 파서는 스레드를 지원하는 Unity 플레이어를 대상으로 합니다. WebGL 대상은 스레드 지원 정책에 맞춘 파서 실행 방식이 별도로 필요합니다.

## 테이블 추가

`TableData.Definition.cs`의 `InitializeTables`에서 테이블을 등록하거나, 생성자의 초기화 콜백에서 빌드합니다. 모든 테이블을 생성한 다음 역직렬화 콜백을 실행하고 임시 CSV/캐시를 해제합니다. `Build*`는 이 초기화 단계 안에서 호출합니다.

```csharp
TableData.TableDictionary<MyTable> items = null;
var data = new TableData(new TableData.Files { Tables = csvByFileName }, table =>
{
    items = table.BuildTableDictionary<MyTable>("items");
});
```

`csvByFileName`의 키는 확장자 없는 이름입니다. `MyTable`은 `TableData.KeyBase<MyTable>`를 상속하고 `GetId()`를 구현합니다. 원본처럼 명시적으로 `[JsonProperty]`를 붙인 멤버만 읽습니다. 문자열 키가 따로 있으면 `GetStringId()`를 재정의합니다.

`SettingBase<T>`는 `SID,Value` CSV를 읽습니다. `TypeInfo<T>`의 `AddMember`는 참조 파일·참조 열·키 열을 지정하고, `AddSub`는 선택 열 값에 따라 클래스를 고릅니다. 하위 CSV의 필드는 원본처럼 `<선택값>.<필드명>`으로 매핑됩니다.

```csharp
TypeInfo = new TableData.TypeInfo<MyTable>("Kind");
TypeInfo.AddSub<SimpleTable>("simple");
TypeInfo.AddSub<SpecialTable>("special", "details", "DetailId", "Id");
TypeInfo.AddMember<Details>("Details", "details", "DetailId", "Id");
```

## CSV 및 검증 규칙

첫 행은 헤더이며 타입 행은 SheetLoader가 제거합니다. 빈/`#` 헤더는 무시하고, A열이 비었거나 `#`으로 시작하는 행은 건너뜁니다. 비어 있거나 `#`인 셀은 필드를 설정하지 않아 클래스 기본값을 유지합니다. 실제 셀 줄바꿈, 이중 따옴표, 쉼표를 처리하며 원본의 리터럴 `\n` 복원도 유지합니다.

키 중복, 깨진 CSV, 없는 참조·하위 타입은 기본적으로 예외입니다. 검증 결과를 모으려면 로딩 전에 `TableData.TestContext`를 설정하고 로딩 후 `DoLazyTest(data)`를 호출합니다. 문자열 검증은 `StringExists`, `StringFormatExists` 델리게이트를 연결합니다. 에셋/씬 검증은 기존 Addressables를 사용합니다.

Unity Edit Mode 테스트는 `Assets/Tests/EditMode/TableLoaderTests.cs`에 있습니다.
