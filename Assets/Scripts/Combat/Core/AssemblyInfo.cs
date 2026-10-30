using System.Runtime.CompilerServices;

// ProjectEXO.Combat.Core: 순수 C# 규칙 코어. UnityEngine·NGO·UGS를 참조하지 않는다 (asmdef noEngineReferences=true).
// EditMode 테스트가 내부 타입을 검증할 수 있도록 테스트 어셈블리에만 internal을 연다.
[assembly: InternalsVisibleTo("ProjectEXO.Tests.EditMode")]
