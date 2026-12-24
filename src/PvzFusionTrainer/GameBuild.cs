using System;
using System.IO;
using System.Security.Cryptography;

namespace PvzFusionTrainer;

public static class GameBuild
{
	public const string Version = "4.2";

	public const string TrainerVersion = "v11";

	public const string AssemblySha256 = "E28041C9DE2A36F884BD28F7EA16CD8635F7E68DD7CFAB8968C3893408871C21";

	public static bool IsSupported(string assemblyPath)
	{
		using FileStream source = File.OpenRead(assemblyPath);
		return Convert.ToHexString(SHA256.HashData(source)) == "E28041C9DE2A36F884BD28F7EA16CD8635F7E68DD7CFAB8968C3893408871C21";
	}
}