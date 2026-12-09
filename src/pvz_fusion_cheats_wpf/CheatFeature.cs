using System;
using System.Collections.Generic;

namespace pvz_fusion_cheats_wpf;

public abstract class CheatFeature
{
	protected List<PatchRecord> Patches = new List<PatchRecord>();

	protected List<nint> Caves = new List<nint>();

	public string Key { get; }

	public string Name
	{
		get
		{
			if (!MainWindow.IsEnglish)
			{
				return NameZh;
			}
			return NameEn;
		}
	}

	public string Description
	{
		get
		{
			if (!MainWindow.IsEnglish)
			{
				return DescriptionZh;
			}
			return DescriptionEn;
		}
	}

	public string NameZh { get; }

	public string NameEn { get; }

	public string DescriptionZh { get; }

	public string DescriptionEn { get; }

	public bool Enabled { get; protected set; }

	protected CheatFeature(string key, string nameZh, string nameEn, string descriptionZh, string descriptionEn)
	{
		Key = key;
		NameZh = nameZh;
		NameEn = nameEn;
		DescriptionZh = descriptionZh;
		DescriptionEn = descriptionEn;
	}

	public string GetStatusStr()
	{
		if (!Enabled)
		{
			return MainWindow.T("[ 已关闭 ]", "[  Closed ]");
		}
		return MainWindow.T("[ 已激活 ]", "[  Active ]");
	}

	public abstract bool Enable(NativeMemory pm, nint baseAddress);

	public virtual bool Disable(NativeMemory pm, nint baseAddress)
	{
		if (Patches.Count == 0)
		{
			Enabled = false;
			return true;
		}
		for (int num = Patches.Count - 1; num >= 0; num--)
		{
			PatchRecord patchRecord = Patches[num];
			try
			{
				pm.WriteBytes(patchRecord.Address, patchRecord.OriginalBytes);
			}
			catch
			{
				return false;
			}
		}
		Patches.Clear();
		Enabled = false;
		return true;
	}

	public virtual void Cleanup(NativeMemory pm)
	{
		Enabled = false;
		foreach (nint cafe in Caves)
		{
			try
			{
				pm.Free(cafe);
			}
			catch
			{
			}
		}
		Patches.Clear();
		Caves.Clear();
	}

	protected static byte[] MakeJmp(nint from, nint to)
	{
		long num = to - ((long)from + 5L);
		if (num > int.MaxValue || num < int.MinValue)
		{
			throw new InvalidOperationException($"Jump too far for rel32: 0x{((IntPtr)from).ToInt64():X} -> 0x{((IntPtr)to).ToInt64():X}");
		}
		byte[] array = new byte[5] { 233, 0, 0, 0, 0 };
		Array.Copy(BitConverter.GetBytes((int)num), 0, array, 1, 4);
		return array;
	}

	protected static byte[] MakeCall(nint from, nint to)
	{
		long num = to - ((long)from + 5L);
		if (num > int.MaxValue || num < int.MinValue)
		{
			throw new InvalidOperationException($"Call too far for rel32: 0x{((IntPtr)from).ToInt64():X} -> 0x{((IntPtr)to).ToInt64():X}");
		}
		byte[] array = new byte[5] { 232, 0, 0, 0, 0 };
		Array.Copy(BitConverter.GetBytes((int)num), 0, array, 1, 4);
		return array;
	}

	protected bool CommitWrites(NativeMemory pm, params (nint Address, byte[] Data)[] writes)
	{
		List<(nint, byte[])> list = new List<(nint, byte[])>();
		try
		{
			for (int i = 0; i < writes.Length; i++)
			{
				(nint Address, byte[] Data) tuple = writes[i];
				nint item = tuple.Address;
				byte[] item2 = tuple.Data;
				byte[] item3 = pm.ReadBytes(item, item2.Length);
				if (!pm.WriteBytes(item, item2))
				{
					throw new InvalidOperationException($"WriteProcessMemory failed at 0x{((IntPtr)item).ToInt64():X}");
				}
				list.Add((item, item3));
			}
			return true;
		}
		catch
		{
			for (int num = list.Count - 1; num >= 0; num--)
			{
				try
				{
					pm.WriteBytes(list[num].Item1, list[num].Item2);
				}
				catch
				{
				}
			}
			return false;
		}
	}
}
