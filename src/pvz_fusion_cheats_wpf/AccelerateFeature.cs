using System;
using System.Linq;

namespace pvz_fusion_cheats_wpf;

public class AccelerateFeature : CheatFeature
{
	private nint _caveAddr;
	private static readonly byte[] AnimationBytes = { 0xF3, 0x0F, 0x10, 0xB7, 0x5C, 0x01, 0x00, 0x00 };
	private static readonly byte[] CountdownBytes = { 0xF3, 0x44, 0x0F, 0x59, 0xC8 };
	private static readonly byte[] RiseBytes = { 0x48, 0x8B, 0xC4, 0x53, 0x48, 0x81, 0xEC, 0xA0, 0x00, 0x00, 0x00 };

	public AccelerateFeature()
		: base("6", "特定植物状态加速", "Specific Plant Speedup", "大嘴花咀嚼与土豆地雷准备等状态加速 20 倍（非瞬爆，保留正常动作）", "Chomper chewing and Potato Mine arming runs 20x faster, retaining animations")
	{
	}

	public override bool Enable(NativeMemory pm, nint baseAddress)
	{
		if (Enabled) return true;
		nint animationAddr = baseAddress + 0x4F26C8; // Plant.PlantUpdate: movss xmm6,[rdi+0x15c]
		nint countdownAddr = baseAddress + 0x4F2A38; // Plant.PlantUpdate: mulss xmm9,xmm0（attributeSpeed * WorkSpeed）
		nint riseAddr = baseAddress + 0x5242E0;      // PotatoMine.AnimStartRise 入口
		try
		{
			if (!pm.ReadBytes(animationAddr, AnimationBytes.Length).SequenceEqual(AnimationBytes) ||
				!pm.ReadBytes(countdownAddr, CountdownBytes.Length).SequenceEqual(CountdownBytes) ||
				!pm.ReadBytes(riseAddr, RiseBytes.Length).SequenceEqual(RiseBytes)) return false;
			if (_caveAddr == IntPtr.Zero)
			{
				_caveAddr = pm.GetCave(256, animationAddr);
				Caves.Add(_caveAddr);
				// 4.2 的动画和属性倒计时各自计算，均只加速咀嚼、等待、出土及土豆准备状态。
				byte[] animationCode = Convert.FromHexString("9CF30F10B75C01000083BFA801000017742483BFA80100001D741B83BFA80100001E741283BFA801000000751183BFAC010000047508F30F5935060000009DE9000000000000A041");
				Array.Copy(MakeJmp(_caveAddr + 63, animationAddr + 8), 0, animationCode, 63, 5);
				byte[] countdownCode = Convert.FromHexString("9CF3440F59C883BFA801000017742483BFA80100001D741B83BFA80100001E741283BFA801000000751283BFAC010000047509F3450F590D060000009DE9000000000000A041");
				Array.Copy(MakeJmp(_caveAddr + 80 + 61, countdownAddr + 5), 0, countdownCode, 61, 5);
				byte[] riseCode = new byte[28];
				Array.Copy(new byte[] { 0xF3, 0x0F, 0x59, 0x0D, 0x10, 0x00, 0x00, 0x00 }, riseCode, 8);
				Array.Copy(RiseBytes, 0, riseCode, 8, RiseBytes.Length);
				Array.Copy(MakeJmp(_caveAddr + 160 + 24, riseAddr + RiseBytes.Length), 0, riseCode, 19, 5);
				Array.Copy(BitConverter.GetBytes(0.05f), 0, riseCode, 24, 4);
				if (!pm.WriteBytes(_caveAddr, animationCode) ||
					!pm.WriteBytes(_caveAddr + 80, countdownCode) ||
					!pm.WriteBytes(_caveAddr + 160, riseCode)) return false;
			}
			byte[] animationPatch = Enumerable.Repeat((byte)0x90, AnimationBytes.Length).ToArray();
			byte[] countdownPatch = new byte[CountdownBytes.Length];
			byte[] risePatch = Enumerable.Repeat((byte)0x90, RiseBytes.Length).ToArray();
			Array.Copy(MakeJmp(animationAddr, _caveAddr), animationPatch, 5);
			Array.Copy(MakeJmp(countdownAddr, _caveAddr + 80), countdownPatch, 5);
			Array.Copy(MakeJmp(riseAddr, _caveAddr + 160), risePatch, 5);
			if (!CommitWrites(pm, (animationAddr, animationPatch), (countdownAddr, countdownPatch), (riseAddr, risePatch))) return false;
			Patches.Add(new PatchRecord(animationAddr, AnimationBytes, animationPatch));
			Patches.Add(new PatchRecord(countdownAddr, CountdownBytes, countdownPatch));
			Patches.Add(new PatchRecord(riseAddr, RiseBytes, risePatch));
			Enabled = true;
			return true;
		}
		catch
		{
			return false;
		}
	}
}