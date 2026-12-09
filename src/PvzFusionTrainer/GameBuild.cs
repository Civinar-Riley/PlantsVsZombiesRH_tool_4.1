using System;
using System.IO;
using System.Security.Cryptography;

namespace PvzFusionTrainer;

public static class GameBuild
{
	public const string Version = "4.1";

	public const string TrainerVersion = "v10";

	public const string AssemblySha256 = "5B2399A1B38668CDB43A7BC0377932A1A8C19C286B9809E350A1AAA83F95D671";

	public static bool IsSupported(string assemblyPath)
	{
		using FileStream source = File.OpenRead(assemblyPath);
		return Convert.ToHexString(SHA256.HashData(source)) == "5B2399A1B38668CDB43A7BC0377932A1A8C19C286B9809E350A1AAA83F95D671";
	}
}
