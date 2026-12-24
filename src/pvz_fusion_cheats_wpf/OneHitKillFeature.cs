using System;

namespace pvz_fusion_cheats_wpf;

public class OneHitKillFeature : CheatFeature
{
	private nint _targetAddr = IntPtr.Zero;

	private nint _applyAddr = IntPtr.Zero;

	private nint _caveAddr = IntPtr.Zero;

	private nint _applyCave = IntPtr.Zero;

	public OneHitKillFeature()
		: base("5", "僵尸一击必杀", "One-Hit Kill Zombies", "僵尸受到任何伤害立即死亡", "All zombies die immediately upon taking any damage")
	{
	}

	public override bool Enable(NativeMemory pm, nint baseAddress)
	{
		if (base.Enabled)
		{
			return true;
		}
		_targetAddr = (nint)((long)baseAddress + 0x747FD0L); // Zombie.TakeDamage（4.2）
		_applyAddr = (nint)((long)baseAddress + 0x737DC0L);  // Zombie.ApplyDamageCore（4.2，ApplyDamage 为薄包装）
		byte[] array = new byte[7] { 137, 84, 36, 16, 85, 86, 87 };
		byte[] array2 = new byte[6] { 68, 137, 76, 36, 32, 83 };
		try
		{
			byte[] array3 = pm.ReadBytes(_targetAddr, array.Length);
			byte[] array4 = pm.ReadBytes(_applyAddr, array2.Length);
			for (int i = 0; i < array.Length; i++)
			{
				if (array3[i] != array[i])
				{
					return false;
				}
			}
			for (int j = 0; j < array2.Length; j++)
			{
				if (array4[j] != array2[j])
				{
					return false;
				}
			}
		}
		catch
		{
			return false;
		}
		if (_caveAddr == IntPtr.Zero)
		{
			try
			{
				_caveAddr = pm.GetCave(48, _targetAddr);
				Caves.Add(_caveAddr);
			}
			catch
			{
				return false;
			}
			byte[] array5 = new byte[17];
			Array.Copy(new byte[5] { 186, 64, 66, 15, 0 }, 0, array5, 0, 5);
			Array.Copy(array, 0, array5, 5, 7);
			Array.Copy(CheatFeature.MakeJmp((nint)((long)_caveAddr + 12L), (nint)((long)_targetAddr + 7L)), 0, array5, 12, 5);
			if (!pm.WriteBytes(_caveAddr, array5))
			{
				return false;
			}
		}
		if (_applyCave == IntPtr.Zero)
		{
			try
			{
				_applyCave = pm.GetCave(32, _applyAddr);
				Caves.Add(_applyCave);
			}
			catch
			{
				return false;
			}
			byte[] array6 = new byte[17];
			Array.Copy(new byte[6] { 65, 184, 64, 66, 15, 0 }, 0, array6, 0, 6);
			Array.Copy(array2, 0, array6, 6, 6);
			Array.Copy(CheatFeature.MakeJmp((nint)((long)_applyCave + 12L), (nint)((long)_applyAddr + 6L)), 0, array6, 12, 5);
			if (!pm.WriteBytes(_applyCave, array6))
			{
				return false;
			}
		}
		byte[] array7 = new byte[7];
		Array.Copy(CheatFeature.MakeJmp(_targetAddr, _caveAddr), 0, array7, 0, 5);
		for (int k = 5; k < 7; k++)
		{
			array7[k] = 144;
		}
		byte[] array8 = new byte[6];
		Array.Copy(CheatFeature.MakeJmp(_applyAddr, _applyCave), 0, array8, 0, 5);
		array8[5] = 144;
		if (!CommitWrites(pm, (_targetAddr, array7), (_applyAddr, array8)))
		{
			return false;
		}
		Patches.Add(new PatchRecord(_targetAddr, array, array7));
		Patches.Add(new PatchRecord(_applyAddr, array2, array8));
		base.Enabled = true;
		return true;
	}
}