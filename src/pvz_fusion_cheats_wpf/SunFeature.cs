using System;
using System.Linq;

namespace pvz_fusion_cheats_wpf;

public class SunFeature : CheatFeature
{
	private nint _getSunAddr;
	private nint _useSunAddr;
	private nint _cave1Addr;
	private nint _cave2Addr;

	private static readonly byte[] GetSunBytes = { 0x41, 0x01, 0x86, 0x10, 0x01, 0x00, 0x00 };
	private static readonly byte[] UseSunBytes = { 0x29, 0x83, 0x10, 0x01, 0x00, 0x00 };

	public SunFeature()
		: base("2", "阳光越花越多", "Multiplying Sun", "捡阳光或种植时，阳光都会 100 倍增加", "Picking up or consuming sun increases sun by 100x")
	{
	}

	public override bool Enable(NativeMemory pm, nint baseAddress)
	{
		if (Enabled) return true;
		_getSunAddr = baseAddress + 0x482D50;
		_useSunAddr = baseAddress + 0x490E41;
		try
		{
			if (!pm.ReadBytes(_getSunAddr, GetSunBytes.Length).SequenceEqual(GetSunBytes) ||
				!pm.ReadBytes(_useSunAddr, UseSunBytes.Length).SequenceEqual(UseSunBytes)) return false;
			if (_cave1Addr == IntPtr.Zero)
			{
				_cave1Addr = pm.GetCave(32, _getSunAddr);
				Caves.Add(_cave1Addr);
				byte[] code = new byte[15];
				Array.Copy(new byte[] { 0x6B, 0xC0, 100 }, code, 3);
				Array.Copy(GetSunBytes, 0, code, 3, GetSunBytes.Length);
				Array.Copy(MakeJmp(_cave1Addr + 10, _getSunAddr + 7), 0, code, 10, 5);
				if (!pm.WriteBytes(_cave1Addr, code)) return false;
			}
			if (_cave2Addr == IntPtr.Zero)
			{
				_cave2Addr = pm.GetCave(32, _useSunAddr);
				Caves.Add(_cave2Addr);
				byte[] code = new byte[14];
				Array.Copy(new byte[] { 0x6B, 0xC0, 100, 0x01, 0x83, 0x10, 0x01, 0x00, 0x00 }, code, 9);
				Array.Copy(MakeJmp(_cave2Addr + 9, _useSunAddr + 6), 0, code, 9, 5);
				if (!pm.WriteBytes(_cave2Addr, code)) return false;
			}
			byte[] getPatch = { 0, 0, 0, 0, 0, 0x90, 0x90 };
			byte[] usePatch = { 0, 0, 0, 0, 0, 0x90 };
			Array.Copy(MakeJmp(_getSunAddr, _cave1Addr), getPatch, 5);
			Array.Copy(MakeJmp(_useSunAddr, _cave2Addr), usePatch, 5);
			if (!CommitWrites(pm, (_getSunAddr, getPatch), (_useSunAddr, usePatch))) return false;
			Patches.Add(new PatchRecord(_getSunAddr, GetSunBytes, getPatch));
			Patches.Add(new PatchRecord(_useSunAddr, UseSunBytes, usePatch));
			Enabled = true;
			return true;
		}
		catch
		{
			return false;
		}
	}
}
