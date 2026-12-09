using System.IO;
using Mono.Cecil;

namespace KoiKoiKR.Patcher
{
    /// <summary>Cecil로 게임 DLL을 읽고 쓰는 공통 처리. 원본 파일은 잠그지 않도록 메모리로 읽는다.</summary>
    public static class AssemblyIO
    {
        public static AssemblyDefinition Read(string dllPath)
        {
            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(dllPath)));
            var bytes = File.ReadAllBytes(dllPath);
            return AssemblyDefinition.ReadAssembly(new MemoryStream(bytes), new ReaderParameters
            {
                AssemblyResolver = resolver,
                ReadingMode = ReadingMode.Immediate,
                ReadSymbols = false,
            });
        }

        public static void Write(AssemblyDefinition asm, string outPath)
        {
            asm.Write(outPath, new WriterParameters { WriteSymbols = false });
        }
    }
}
