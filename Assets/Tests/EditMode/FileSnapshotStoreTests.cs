using System;
using System.IO;
using NUnit.Framework;
using ProjectEXO.Save;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-01 추가] 스냅샷 파일 저장소 (Phase F, DEC-019). 임시 폴더에서 쓰기→읽기→교체→삭제를 확인한다.</summary>
    public sealed class FileSnapshotStoreTests
    {
        private string Root;
        private FileSnapshotStore Store;

        [SetUp]
        public void SetUp()
        {
            Root = Path.Combine(Path.GetTempPath(), "ProjectEXO_SnapshotStoreTests_" + Guid.NewGuid().ToString("N"));
            Store = new FileSnapshotStore(Root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        [Test]
        public void TrySave_ThenTryLoad_ReturnsSameText_AndCreatesDirectory()
        {
            Assert.That(Store.Exists(0), Is.False);
            Assert.That(Store.TrySave(0, "{\"Version\": 1}"), Is.True);

            Assert.That(Store.Exists(0), Is.True);
            Assert.That(File.Exists(Store.GetPath(0)), Is.True);
            Assert.That(Store.TryLoad(0, out string Json), Is.True);
            Assert.That(Json, Is.EqualTo("{\"Version\": 1}"));
        }

        [Test]
        public void TrySave_Twice_ReplacesContent_AndLeavesNoTempFile()
        {
            Assert.That(Store.TrySave(0, "first"), Is.True);
            Assert.That(Store.TrySave(0, "second"), Is.True);

            Assert.That(Store.TryLoad(0, out string Json), Is.True);
            Assert.That(Json, Is.EqualTo("second"));
            Assert.That(File.Exists(Store.GetPath(0) + ".tmp"), Is.False);
            Assert.That(Directory.GetFiles(Root).Length, Is.EqualTo(1));
        }

        [Test]
        public void TryLoad_Missing_ReturnsFalse()
        {
            Assert.That(Store.TryLoad(3, out string Json), Is.False);
            Assert.That(Json, Is.Null);
        }

        [Test]
        public void TrySave_NullJson_ReturnsFalse_AndWritesNothing()
        {
            Assert.That(Store.TrySave(0, null), Is.False);
            Assert.That(Store.Exists(0), Is.False);
        }

        [Test]
        public void Delete_RemovesFile_SecondDeleteReturnsFalse()
        {
            Store.TrySave(0, "x");

            Assert.That(Store.Delete(0), Is.True);
            Assert.That(Store.Exists(0), Is.False);
            Assert.That(Store.Delete(0), Is.False);
        }

        [Test]
        public void Slots_AreIndependentFiles()
        {
            Store.TrySave(0, "zero");
            Store.TrySave(1, "one");

            Assert.That(Store.TryLoad(0, out string Zero) && Zero == "zero", Is.True);
            Assert.That(Store.TryLoad(1, out string One) && One == "one", Is.True);
            Assert.That(Store.GetPath(0), Is.Not.EqualTo(Store.GetPath(1)));
        }

        [Test]
        public void Constructor_EmptyRoot_Throws()
        {
            Assert.Throws<ArgumentException>(() => new FileSnapshotStore(string.Empty));
        }
    }
}
