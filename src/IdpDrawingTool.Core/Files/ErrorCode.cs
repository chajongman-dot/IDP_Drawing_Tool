namespace IdpDrawingTool.Core.Files;

/// <summary>실패 사유 코드(architecture 5.2). 사용자 문구는 ui-guide 문구 사전이 코드별로 정한다.</summary>
public enum ErrorCode
{
    UnsupportedVersion,
    CorruptFile,
    FileLocked,
    FileNotFound,
    FileTooLarge,
    OpenTimeout,
    Cancelled,
    OutOfMemoryGuard,
    SaveFailed,
    SaveTargetReadOnly,

    /// <summary><c>SaveAsync</c>가 <c>request.Version ∉ WritableVersions</c>일 때 돌려주는 방어용 실패 하나뿐.</summary>
    UnsupportedSaveVersion,

    /// <summary>읽기 전용 도면에 편집·저장을 시도함. UI 비활성이 새어 나갔을 때의 최종 방어 코드(3.4).</summary>
    DocumentReadOnly,

    /// <summary>저장 중 <c>Add</c> 예외로 문서가 오염됨. 이 세션의 저장을 모두 거부한다(3.3).</summary>
    SessionCorrupted,

    SameFile,
    Unexpected,

    // --- 편집 명령 거절 사유 [가정: architecture 5.4 공통 규칙을 코드로 표현] ---

    /// <summary>대상이 비었거나 잠긴 레이어·없는 핸들만 있어 명령을 만들 수 없음.</summary>
    EmptyTarget,

    /// <summary>잠긴 레이어에는 객체를 추가할 수 없음.</summary>
    LayerLocked,

    LayerNotFound,

    /// <summary>이 명령으로 편집할 수 없는 종류(예: 문자가 아닌 객체의 내용 수정).</summary>
    InvalidTarget,

    /// <summary>좌표가 유한하지 않거나 길이 0인 선 등 입력값 오류.</summary>
    InvalidArgument,

    /// <summary>바뀌는 것이 없음(예: 같은 문자 내용).</summary>
    NoChange,

    /// <summary>기하가 성립하지 않음(호 3점이 한 직선·겹침·반지름 초과, architecture 5.4.1).</summary>
    DegenerateGeometry,

    /// <summary>도면에 없는 선종류 이름(<c>DrawingModel.AvailableLinetypes</c>에 없음, architecture 5.4.1).</summary>
    LinetypeNotFound,

    /// <summary>문자 내용이 비었거나 공백뿐(F-31, architecture 5.11).</summary>
    TextEmpty,

    /// <summary>문자 내용이 256자(UTF-16)를 넘음. 자르지 않는다.</summary>
    TextTooLong,

    /// <summary>문자 높이가 유한한 양수가 아니거나 상한(1,000,000)을 넘음.</summary>
    InvalidHeight,

    /// <summary>도면에 없는 문자 스타일 이름.</summary>
    TextStyleNotFound,

    // --- 심볼(F-43, architecture 5.14) ---

    /// <summary>심볼 배율이 0.001~1000 범위의 유한한 양수가 아님.</summary>
    InvalidScale,

    /// <summary>같은 이름의 다른 블록이 많아 새 정의 이름(<c>_2</c>~<c>_99</c>)을 정할 수 없음.</summary>
    SymbolNameConflict,

    /// <summary>내 심볼로 만들 객체가 한도(1000개)를 넘음(F-44, 구현 단위 ②에서 사용).</summary>
    SymbolTooLarge,

    /// <summary>선택한 객체 중 심볼로 저장할 수 없는 모양이 있음(빈 문자·높이 0·너무 큰 좌표 등).</summary>
    SymbolInvalidShape,
}
