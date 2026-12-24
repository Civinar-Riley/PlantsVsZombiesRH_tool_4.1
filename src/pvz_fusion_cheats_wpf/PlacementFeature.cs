using System;

namespace pvz_fusion_cheats_wpf;

public class PlacementFeature : CheatFeature
{
	private nint _chkboxAddr = IntPtr.Zero;

	private nint _skipAddr = IntPtr.Zero;

	private nint _failAddr = IntPtr.Zero;

	public PlacementFeature()
		: base("3", "任意种植与重叠融合", "Free Planting & Overlap", "解除地形限制，可在水面重叠种植，保留植物自动融合", "Plant anywhere including water/roof, overlapping compatible plants fuses them")
	{
	}

	public override bool Enable(NativeMemory pm, nint baseAddress)
	{
		if (base.Enabled)
		{
			return true;
		}
		_chkboxAddr = (nint)((long)baseAddress + 0x455520L);
		_skipAddr = (nint)((long)baseAddress + 0x45C4E9L);
		_failAddr = (nint)((long)baseAddress + 0x45C55DL);
		try
		{
			byte[] array = pm.ReadBytes(_chkboxAddr, 5);
			byte[] array2 = pm.ReadBytes(_skipAddr, 6);
			byte[] array3 = pm.ReadBytes(_failAddr, 6);
			byte[] array4 = new byte[5] { 72, 137, 92, 36, 8 };
			byte[] array5 = new byte[6] { 15, 133, 19, 1, 0, 0 };
			byte[] array6 = new byte[6] { 15, 132, 239, 254, 255, 255 };
			for (int i = 0; i < 5; i++)
			{
				if (array[i] != array4[i])
				{
					return false;
				}
			}
			for (int j = 0; j < 6; j++)
			{
				if (array2[j] != array5[j] || array3[j] != array6[j])
				{
					return false;
				}
			}
		}
		catch
		{
			return false;
		}
		byte[] array7 = new byte[5] { 176, 1, 195, 144, 144 };
		byte[] array8 = new byte[6] { 144, 144, 144, 144, 144, 144 };
		byte[] array9 = new byte[6] { 15, 132, 159, 0, 0, 0 };
		byte[] originalBytes = new byte[5] { 72, 137, 92, 36, 8 };
		byte[] originalBytes2 = new byte[6] { 15, 133, 19, 1, 0, 0 };
		byte[] originalBytes3 = new byte[6] { 15, 132, 239, 254, 255, 255 };
		if (!CommitWrites(pm, (_chkboxAddr, array7), (_skipAddr, array8), (_failAddr, array9)))
		{
			return false;
		}
		Patches.Add(new PatchRecord(_chkboxAddr, originalBytes, array7));
		Patches.Add(new PatchRecord(_skipAddr, originalBytes2, array8));
		Patches.Add(new PatchRecord(_failAddr, originalBytes3, array9));
		base.Enabled = true;
		return true;
	}
}
