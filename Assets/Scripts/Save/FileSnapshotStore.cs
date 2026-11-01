using System;
using System.IO;
using System.Text;

namespace ProjectEXO.Save
{
    /// <summary>
    /// [2026-11-01 추가] 스냅샷을 파일로 저장한다 (Phase F, DEC-019). 경로: {루트}/slot{N}.json.
    /// 쓰기는 임시 파일(.tmp)에 먼저 쓴 뒤 교체하므로, 쓰는 도중 꺼져도 이전 파일이 남는다.
    /// 루트 디렉터리는 호출자가 넘긴다 (게임: Application.persistentDataPath/Saves, 테스트: 임시 폴더).
    /// </summary>
    public sealed class FileSnapshotStore : ISnapshotStore
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public string RootDirectory { get; }

        public FileSnapshotStore(string InRootDirectory)
        {
            if (string.IsNullOrEmpty(InRootDirectory))
            {
                throw new ArgumentException("루트 디렉터리가 비어 있습니다.", nameof(InRootDirectory));
            }

            RootDirectory = InRootDirectory;
        }

        public string GetPath(int Slot) => Path.Combine(RootDirectory, $"slot{Slot}.json");

        public bool Exists(int Slot) => File.Exists(GetPath(Slot));

        public bool TryLoad(int Slot, out string Json)
        {
            Json = null;
            string FilePath = GetPath(Slot);
            if (!File.Exists(FilePath))
            {
                return false;
            }

            try
            {
                Json = File.ReadAllText(FilePath, Encoding.UTF8);
                return true;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException)
            {
                Json = null;
                return false;
            }
        }

        public bool TrySave(int Slot, string Json)
        {
            if (Json == null)
            {
                return false;
            }

            string FilePath = GetPath(Slot);
            string TempPath = FilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(RootDirectory);
                File.WriteAllText(TempPath, Json, Utf8NoBom);
                if (File.Exists(FilePath))
                {
                    ReplaceFile(TempPath, FilePath);
                }
                else
                {
                    File.Move(TempPath, FilePath);
                }

                return true;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException)
            {
                TryDeleteQuiet(TempPath);
                return false;
            }
        }

        public bool Delete(int Slot)
        {
            string FilePath = GetPath(Slot);
            if (!File.Exists(FilePath))
            {
                return false;
            }

            try
            {
                File.Delete(FilePath);
                return true;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static void ReplaceFile(string Source, string Destination)
        {
            try
            {
                File.Replace(Source, Destination, null);
            }
            catch (PlatformNotSupportedException)
            {
                // 일부 플랫폼은 Replace가 없다: 지우고 옮긴다 (그 사이 꺼지면 파일이 없을 수 있음, PC 빌드에서는 위 경로를 탄다)
                File.Delete(Destination);
                File.Move(Source, Destination);
            }
        }

        private static void TryDeleteQuiet(string FilePath)
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException)
            {
            }
        }
    }
}
