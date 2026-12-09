using System;
using System.Collections.Generic;

namespace pvz_fusion_cheats_wpf;

public class SpeedFeature : CheatFeature
{
	private nint _boardUpdateAddr = IntPtr.Zero;

	private nint _caveAddr = IntPtr.Zero;

	private nint _speedFloatAddr = IntPtr.Zero;

	public double Speed { get; private set; } = 1.0;

	public SpeedFeature()
		: base("7", "游戏速率调节", "Game Speed Controller", "调节游戏整体运行速率（支持加速/减速，过关后保持）", "Adjust global game speed from 0.1x to 10.0x (persists across levels)")
	{
	}

	public override bool Enable(NativeMemory pm, nint baseAddress)
	{
		return SetSpeed(pm, baseAddress, (Speed != 1.0) ? Speed : 2.0);
	}

	public override bool Disable(NativeMemory pm, nint baseAddress)
	{
		base.Disable(pm, baseAddress);
		Speed = 1.0;
		base.Enabled = false;
		OneShotSetTimeScale(pm, baseAddress, 1.0);
		return true;
	}

	public bool SetSpeed(NativeMemory pm, nint baseAddress, double speed)
	{
		if (Math.Abs(speed - 1.0) < 1E-06 && Patches.Count > 0)
		{
			return Disable(pm, baseAddress);
		}
		_boardUpdateAddr = (nint)((long)baseAddress + 0x486790L);
		nint num = (nint)((long)baseAddress + 0x27E3A80L);
		byte[] array = new byte[6] { 64, 83, 72, 131, 236, 64 };
		try
		{
			if (Patches.Count == 0)
			{
				byte[] array2 = pm.ReadBytes(_boardUpdateAddr, 6);
				for (int i = 0; i < 6; i++)
				{
					if (array2[i] != array[i])
					{
						return false;
					}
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
				_caveAddr = pm.GetCave(128, _boardUpdateAddr);
				Caves.Add(_caveAddr);
			}
			catch
			{
				return false;
			}
			List<byte> list = new List<byte>();
			list.AddRange(new byte[1] { 81 });
			list.AddRange(new byte[1] { 82 });
			list.AddRange(new byte[2] { 65, 80 });
			list.AddRange(new byte[2] { 65, 81 });
			list.AddRange(new byte[2] { 65, 82 });
			list.AddRange(new byte[2] { 65, 83 });
			list.AddRange(new byte[4] { 72, 131, 236, 40 });
			int count = list.Count;
			list.AddRange(new byte[8] { 243, 15, 16, 5, 0, 0, 0, 0 });
			list.AddRange(new byte[2] { 72, 184 });
			list.AddRange(BitConverter.GetBytes(((IntPtr)num).ToInt64()));
			list.AddRange(new byte[2] { 255, 208 });
			list.AddRange(new byte[4] { 72, 131, 196, 40 });
			list.AddRange(new byte[2] { 65, 91 });
			list.AddRange(new byte[2] { 65, 90 });
			list.AddRange(new byte[2] { 65, 89 });
			list.AddRange(new byte[2] { 65, 88 });
			list.AddRange(new byte[1] { 90 });
			list.AddRange(new byte[1] { 89 });
			list.AddRange(array);
			list.AddRange(CheatFeature.MakeJmp((nint)((long)_caveAddr + (long)list.Count), (nint)((long)_boardUpdateAddr + 6L)));
			while (list.Count % 4 != 0)
			{
				list.Add(144);
			}
			int count2 = list.Count;
			list.AddRange(BitConverter.GetBytes((float)speed));
			byte[] bytes = BitConverter.GetBytes(count2 - (count + 8));
			for (int j = 0; j < 4; j++)
			{
				list[count + 4 + j] = bytes[j];
			}
			_speedFloatAddr = (nint)((long)_caveAddr + (long)count2);
			if (!pm.WriteBytes(_caveAddr, list.ToArray()))
			{
				return false;
			}
		}
		else if (_speedFloatAddr != IntPtr.Zero && !pm.WriteBytes(_speedFloatAddr, BitConverter.GetBytes((float)speed)))
		{
			return false;
		}
		if (Patches.Count == 0)
		{
			byte[] array3 = new byte[6];
			Array.Copy(CheatFeature.MakeJmp(_boardUpdateAddr, _caveAddr), 0, array3, 0, 5);
			array3[5] = 144;
			if (!CommitWrites(pm, (_boardUpdateAddr, array3)))
			{
				return false;
			}
			Patches.Add(new PatchRecord(_boardUpdateAddr, array, array3));
		}
		Speed = speed;
		base.Enabled = speed != 1.0;
		return true;
	}

	private static bool OneShotSetTimeScale(NativeMemory pm, nint baseAddress, double speed)
	{
		nint num = (nint)((long)baseAddress + 0x27E3A80L);
		try
		{
			nint num2 = pm.Allocate(64u);
			if (num2 == IntPtr.Zero)
			{
				return false;
			}
			byte[] array = new byte[40];
			byte[] array2 = new byte[14]
			{
				72, 131, 236, 40, 243, 15, 16, 5, 20, 0,
				0, 0, 72, 184
			};
			Array.Copy(array2, 0, array, 0, array2.Length);
			Array.Copy(BitConverter.GetBytes(((IntPtr)num).ToInt64()), 0, array, 14, 8);
			byte[] array3 = new byte[10] { 255, 208, 72, 131, 196, 40, 195, 144, 144, 144 };
			Array.Copy(array3, 0, array, 22, array3.Length);
			Array.Copy(BitConverter.GetBytes((float)speed), 0, array, 32, 4);
			if (!pm.WriteBytes(num2, array))
			{
				return false;
			}
			if (pm.StartThread(num2, out var threadHandle))
			{
				NativeMemory.WaitForSingleObject(threadHandle, 500u);
				NativeMemory.CloseHandle(threadHandle);
			}
			pm.Free(num2);
			return true;
		}
		catch
		{
			return false;
		}
	}
}
