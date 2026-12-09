using System;
using System.IO;
using System.Security.Cryptography;

namespace KoiKoiKR.Patcher
{
    public enum GameEdition { Unknown, VR, NonVR }

    /// <summary>패치 대상이 되는 원본 Assembly-CSharp.dll 정보 (게임 업데이트가 끊겨 고정값).</summary>
    public static class GameTargets
    {
        public const string VRHash = "8741a76c31a5bdf41ee820fac0712d224f8caac226ae5488b47995a38c12d664";
        public const string NonVRHash = "faed1b843d305c4a23a39955abbaa4ed643c3e4a4559ada7f9e40c3d519aee14";

        public static GameEdition Identify(string sha256)
        {
            if (string.Equals(sha256, VRHash, StringComparison.OrdinalIgnoreCase)) return GameEdition.VR;
            if (string.Equals(sha256, NonVRHash, StringComparison.OrdinalIgnoreCase)) return GameEdition.NonVR;
            return GameEdition.Unknown;
        }

        public static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }
    }
}
