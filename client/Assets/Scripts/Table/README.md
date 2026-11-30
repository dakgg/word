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
var group = data.Questions.SubDictionary[question.Group];
```

`Assets/Data/base.csv`의 `id,group`과 `Assets/Data/ko/base.csv`의 `id,question,answer,hint`를 병합합니다. `_support_.txt`는 `TableLoader.GetSupportedLanguages(directory)`로 읽습니다. 언어를 생략하면 공통 CSV만 읽습니다.

플레이어 빌드의 `Assets/Data`는 일반 파일 경로로 접근할 수 없습니다. Inspector 참조나 Addressables 등으로 얻은 `TextAsset`을 전달합니다. 언어 폴더를 재귀적으로 섞어서 전달하지 말고 공통/선택 언어 목록을 각각 전달합니다.

```csharp
var data = TableLoader.Load(commonCsvAssets, koreanCsvAssets);
TableData.SetTableData(data);
```

씬에 자동 초기화나 데이터 로딩을 추가하지 않았습니다. 게임 시작 시 위 API를 호출하면 됩니다.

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
