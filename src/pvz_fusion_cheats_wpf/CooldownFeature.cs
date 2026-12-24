using System;
using System.Collections.Generic;

namespace pvz_fusion_cheats_wpf;

public class CooldownFeature : CheatFeature
{
	private nint _cardCdAddr = IntPtr.Zero;

	private nint _toolCdAddr = IntPtr.Zero;

	private nint _cardCave = IntPtr.Zero;

	private nint _toolCave = IntPtr.Zero;

	public CooldownFeature()
		: base("1", "极速冷却", "Instant Cooldown", "所有卡牌和手套的CD瞬间冷却完毕", "Seed packets, gloves, and hammers cool down instantly")
	{
	}

	public override bool Enable(NativeMemory pm, nint baseAddress)
	{
		if (base.Enabled)
		{
			return true;
		}
		long num = ((IntPtr)baseAddress).ToInt64();
		_cardCdAddr = (nint)(num + 0x448F50);
		_toolCdAddr = (nint)(num + 0x831F00);
		byte[] array = new byte[6] { 72, 137, 92, 36, 8, 87 };
		byte[] array2 = new byte[6] { 64, 83, 72, 131, 236, 64 };
		try
		{
			byte[] array3 = pm.ReadBytes(_cardCdAddr, 6);
			byte[] array4 = pm.ReadBytes(_toolCdAddr, 6);
			for (int i = 0; i < 6; i++)
			{
				if (array3[i] != array[i] || array4[i] != array2[i])
				{
					return false;
				}
			}
		}
		catch
		{
			return false;
		}
		if (_cardCave == IntPtr.Zero)
		{
			try
			{
				_cardCave = pm.GetCave(32, _cardCdAddr);
				Caves.Add(_cardCave);
			}
			catch
			{
				return false;
			}
			List<byte> list = new List<byte>();
			list.AddRange(new byte[3] { 139, 65, 72 });
			list.AddRange(new byte[3] { 137, 65, 68 });
			list.AddRange(new byte[6] { 72, 137, 92, 36, 8, 87 });
			nint to = (nint)((long)_cardCdAddr + 6L);
			list.AddRange(CheatFeature.MakeJmp((nint)((long)_cardCave + (long)list.Count), to));
			if (!pm.WriteBytes(_cardCave, list.ToArray()))
			{
				return false;
			}
		}
		if (_toolCave == IntPtr.Zero)
		{
			try
			{
				_toolCave = pm.GetCave(32, _toolCdAddr);
				Caves.Add(_toolCave);
			}
			catch
			{
				return false;
			}
			List<byte> list2 = new List<byte>();
			list2.AddRange(new byte[3] { 139, 65, 32 });
			list2.AddRange(new byte[3] { 137, 65, 40 });
			list2.AddRange(new byte[6] { 64, 83, 72, 131, 236, 64 });
			nint to2 = (nint)((long)_toolCdAddr + 6L);
			list2.AddRange(CheatFeature.MakeJmp((nint)((long)_toolCave + (long)list2.Count), to2));
			if (!pm.WriteBytes(_toolCave, list2.ToArray()))
			{
				return false;
			}
		}
		byte[] array5 = new byte[6];
		Array.Copy(CheatFeature.MakeJmp(_cardCdAddr, _cardCave), 0, array5, 0, 5);
		array5[5] = 144;
		byte[] array6 = new byte[6];
		Array.Copy(CheatFeature.MakeJmp(_toolCdAddr, _toolCave), 0, array6, 0, 5);
		array6[5] = 144;
		if (!CommitWrites(pm, (_cardCdAddr, array5), (_toolCdAddr, array6)))
		{
			return false;
		}
		Patches.Add(new PatchRecord(_cardCdAddr, array, array5));
		Patches.Add(new PatchRecord(_toolCdAddr, array2, array6));
		base.Enabled = true;
		return true;
	}
}
