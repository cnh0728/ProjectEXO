using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// 어셈블리 구조와 의존 방향 규칙(InitialSetup_Handoff.md §5)의 회귀 가드.
    /// 어셈블리는 이름으로 AppDomain에서 찾으므로 테스트 asmdef가 Gameplay/Session을 참조할 필요가 없다.
    /// </summary>
    public sealed class AssemblyLayoutTests
    {
        [Test]
        public void CombatCore_IsCompiledIntoExpectedAssembly()
        {
            string AssemblyName = typeof(EFiveElement).Assembly.GetName().Name;
            Assert.That(AssemblyName, Is.EqualTo("ProjectEXO.Combat.Core"));
        }

        // Core: 순수 C#. Gameplay: 네트워크·서비스 타입을 모른다. Session: 게임플레이·네트워킹을 모른다.
        [TestCase("ProjectEXO.Combat.Core", new[] { "UnityEngine", "UnityEditor", "Unity.Netcode", "Unity.Services" })]
        [TestCase("ProjectEXO.Combat.Data", new[] { "Unity.Netcode", "Unity.Services", "ProjectEXO.Gameplay", "ProjectEXO.Networking" })]
        [TestCase("ProjectEXO.Gameplay", new[] { "Unity.Netcode", "Unity.Services", "ProjectEXO.Networking", "ProjectEXO.Session" })]
        [TestCase("ProjectEXO.Session", new[] { "ProjectEXO.Gameplay", "ProjectEXO.Networking", "ProjectEXO.Combat" })]
        [TestCase("ProjectEXO.Save", new[] { "Unity.Netcode", "Unity.Services", "ProjectEXO.Gameplay", "ProjectEXO.Networking" })]
        public void Assembly_DoesNotReferenceForbiddenAssemblies(string AssemblyName, string[] ForbiddenPrefixes)
        {
            Assembly Target = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(Candidate => Candidate.GetName().Name == AssemblyName);
            Assert.That(Target, Is.Not.Null, $"Assembly '{AssemblyName}' is not loaded. Was the asmdef renamed?");

            string[] ReferencedNames = Target.GetReferencedAssemblies()
                .Select(Reference => Reference.Name)
                .ToArray();

            string[] Violations = ReferencedNames
                .Where(Name => ForbiddenPrefixes.Any(Prefix => Name.StartsWith(Prefix, StringComparison.Ordinal)))
                .ToArray();

            Assert.That(Violations, Is.Empty,
                $"{AssemblyName} must not reference [{string.Join(", ", Violations)}]. All references: {string.Join(", ", ReferencedNames)}");
        }
    }
}
