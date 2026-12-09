using System;
using System.Linq;

namespace pvz_fusion_cheats_wpf;

public class InvincibleFeature : CheatFeature
{
	private nint _takedamageAddr;
	private nint _dieAddr;
	private nint _caveAddr;

	private static readonly byte[] DamageBytes = { 0x48, 0x8B, 0xC4, 0x48, 0x89, 0x58, 0x10 };
	private static readonly byte[] DieBytes = { 0x48, 0x89, 0x5C, 0x24, 0x20, 0x56 };

	public InvincibleFeature()
		: base("4", "植物无敌", "Invincible Plants", "植物免疫啃食/秒杀/碾压/落水，不影响铲除与爆炸自毁", "Plants immune to chewing/instant kills, shovel-up & explosions still destroy them")
	{
	}

	public override bool Enable(NativeMemory pm, nint baseAddress)
	{
		if (Enabled) return true;
		_takedamageAddr = baseAddress + 0x4D3500;
		_dieAddr = baseAddress + 0x4CC520;
		try
		{
			if (!pm.ReadBytes(_takedamageAddr, DamageBytes.Length).SequenceEqual(DamageBytes) ||
				!pm.ReadBytes(_dieAddr, DieBytes.Length).SequenceEqual(DieBytes)) return false;
			if (_caveAddr == IntPtr.Zero)
			{
				_caveAddr = pm.GetCave(32, _dieAddr);
				Caves.Add(_caveAddr);
				byte[] code = new byte[17];
				Array.Copy(new byte[] { 0x83, 0xFA, 0x0B, 0x7D, 0x0B }, code, 5);
				Array.Copy(DieBytes, 0, code, 5, DieBytes.Length);
				Array.Copy(MakeJmp(_caveAddr + 11, _dieAddr + 6), 0, code, 11, 5);
				code[16] = 0xC3;
				if (!pm.WriteBytes(_caveAddr, code)) return false;
			}
			byte[] damagePatch = { 0xC3, 0x90, 0x90, 0x90, 0x90, 0x90, 0x90 };
			byte[] diePatch = { 0, 0, 0, 0, 0, 0x90 };
			Array.Copy(MakeJmp(_dieAddr, _caveAddr), diePatch, 5);
			if (!CommitWrites(pm, (_takedamageAddr, damagePatch), (_dieAddr, diePatch))) return false;
			Patches.Add(new PatchRecord(_takedamageAddr, DamageBytes, damagePatch));
			Patches.Add(new PatchRecord(_dieAddr, DieBytes, diePatch));
			Enabled = true;
			return true;
		}
		catch
		{
			return false;
		}
	}
}
