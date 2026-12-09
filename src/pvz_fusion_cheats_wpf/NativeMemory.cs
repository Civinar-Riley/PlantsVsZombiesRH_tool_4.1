using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using PvzFusionTrainer;

namespace pvz_fusion_cheats_wpf;

public class NativeMemory : IDisposable
{
	public const uint PROCESS_ALL_ACCESS = 2035711u;

	public const uint MEM_COMMIT = 4096u;

	public const uint MEM_RESERVE = 8192u;

	public const uint MEM_RELEASE = 32768u;

	public const uint PAGE_EXECUTE_READWRITE = 64u;

	public const uint INFINITE = uint.MaxValue;

	public nint ProcessHandle { get; private set; } = IntPtr.Zero;

	public Process GameProcess { get; private set; }

	public nint BaseAddress { get; private set; } = IntPtr.Zero;

	public int ModuleSize { get; private set; }

	public bool UnsupportedBuild { get; private set; }

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern nint OpenProcess(uint processAccess, bool bInheritHandle, int processId);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool CloseHandle(nint hObject);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool ReadProcessMemory(nint hProcess, nint lpBaseAddress, [Out] byte[] lpBuffer, int dwSize, out int lpNumberOfBytesRead);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool WriteProcessMemory(nint hProcess, nint lpBaseAddress, byte[] lpBuffer, int dwSize, out int lpNumberOfBytesWritten);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern nint VirtualAllocEx(nint hProcess, nint lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool VirtualFreeEx(nint hProcess, nint lpAddress, uint dwSize, uint dwFreeType);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool VirtualProtectEx(nint hProcess, nint lpAddress, uint dwSize, uint flNewProtect, out uint lpflOldProtect);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern nint CreateRemoteThread(nint hProcess, nint lpThreadAttributes, uint dwStackSize, nint lpStartAddress, nint lpParameter, uint dwCreationFlags, out uint lpThreadId);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern uint WaitForSingleObject(nint hHandle, uint dwMilliseconds);

	[DllImport("kernel32.dll", SetLastError = true)]
	public static extern bool GetExitCodeProcess(nint hProcess, out uint lpExitCode);

	public bool Attach(string processName, string moduleName)
	{
		UnsupportedBuild = false;
		Process[] processesByName = Process.GetProcessesByName(processName);
		if (processesByName.Length == 0)
		{
			return false;
		}
		GameProcess = processesByName[0];
		ProcessHandle = OpenProcess(2035711u, bInheritHandle: false, GameProcess.Id);
		if (ProcessHandle == IntPtr.Zero)
		{
			GameProcess = null;
			return false;
		}
		try
		{
			foreach (ProcessModule module in GameProcess.Modules)
			{
				if (module.ModuleName == moduleName)
				{
					if (!GameBuild.IsSupported(module.FileName))
					{
						UnsupportedBuild = true;
						break;
					}
					BaseAddress = module.BaseAddress;
					ModuleSize = module.ModuleMemorySize;
					return true;
				}
			}
		}
		catch
		{
		}
		CloseHandle(ProcessHandle);
		ProcessHandle = IntPtr.Zero;
		GameProcess = null;
		BaseAddress = IntPtr.Zero;
		ModuleSize = 0;
		return false;
	}

	public bool IsGameRunning()
	{
		if (ProcessHandle == IntPtr.Zero)
		{
			return false;
		}
		if (GetExitCodeProcess(ProcessHandle, out var lpExitCode))
		{
			return lpExitCode == 259;
		}
		return false;
	}

	public byte[] ReadBytes(nint address, int size)
	{
		if (size <= 0)
		{
			throw new ArgumentOutOfRangeException("size");
		}
		if (ProcessHandle == IntPtr.Zero)
		{
			throw new InvalidOperationException("Not attached to a process.");
		}
		byte[] array = new byte[size];
		if (!ReadProcessMemory(ProcessHandle, address, array, size, out var lpNumberOfBytesRead) || lpNumberOfBytesRead != size)
		{
			throw new InvalidOperationException($"ReadProcessMemory failed at 0x{((IntPtr)address).ToInt64():X} (wanted {size}, got {lpNumberOfBytesRead}).");
		}
		return array;
	}

	public bool WriteBytes(nint address, byte[] data)
	{
		if (data == null || data.Length == 0 || ProcessHandle == IntPtr.Zero)
		{
			return false;
		}
		if (WriteProcessMemory(ProcessHandle, address, data, data.Length, out var lpNumberOfBytesWritten))
		{
			return lpNumberOfBytesWritten == data.Length;
		}
		return false;
	}

	public nint Allocate(uint size, nint preferredAddress = 0)
	{
		if (preferredAddress != IntPtr.Zero)
		{
			long num = preferredAddress;
			long[] array = new long[8] { 50331648L, 67108864L, 83886080L, 134217728L, -16777216L, -33554432L, -50331648L, -67108864L };
			foreach (long num2 in array)
			{
				nint num3 = (nint)(num + num2);
				if ((long)num3 < 65536L)
				{
					continue;
				}
				nint num4 = VirtualAllocEx(ProcessHandle, num3, size, 12288u, 64u);
				if (num4 != IntPtr.Zero)
				{
					if (Math.Abs(num4 - num) < 2130706432)
					{
						return num4;
					}
					VirtualFreeEx(ProcessHandle, num4, 0u, 32768u);
				}
			}
		}
		return VirtualAllocEx(ProcessHandle, IntPtr.Zero, size, 12288u, 64u);
	}

	public bool Free(nint address)
	{
		return VirtualFreeEx(ProcessHandle, address, 0u, 32768u);
	}

	public nint FindCodeCave(nint startAddress, int minSize, int scanSize)
	{
		byte[] array = ReadBytes(startAddress, scanSize);
		int num = 0;
		int num2 = -1;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == 144 || array[i] == 204)
			{
				if (num2 == -1)
				{
					num2 = i;
				}
				num++;
				if (num >= minSize)
				{
					return (nint)((long)startAddress + (long)num2);
				}
			}
			else
			{
				num2 = -1;
				num = 0;
			}
		}
		return IntPtr.Zero;
	}

	public nint GetCave(int size, nint nearAddress)
	{
		long[] array = new long[6] { 128L, 4096L, 8192L, 16384L, -16384L, -32768L };
		foreach (long num in array)
		{
			nint num2 = (nint)(nearAddress + num);
			if ((long)num2 >= (long)BaseAddress)
			{
				nint num3 = FindCodeCave(num2, size, 16384);
				if (num3 != IntPtr.Zero)
				{
					return num3;
				}
			}
		}
		nint num4 = Allocate((uint)size, nearAddress);
		if (num4 != IntPtr.Zero)
		{
			return num4;
		}
		throw new Exception($"Cannot find or allocate code cave near 0x{((IntPtr)nearAddress).ToInt64():X}");
	}

	public nint FindPattern(byte[] pattern, int startOffset, int endOffset)
	{
		int size = endOffset - startOffset;
		byte[] array = ReadBytes((nint)((long)BaseAddress + (long)startOffset), size);
		for (int i = 0; i <= array.Length - pattern.Length; i++)
		{
			bool flag = true;
			for (int j = 0; j < pattern.Length; j++)
			{
				if (array[i + j] != pattern[j])
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				return (nint)((long)BaseAddress + (long)startOffset + i);
			}
		}
		return IntPtr.Zero;
	}

	public nint FindFloat100()
	{
		byte[] array = new byte[4] { 0, 0, 200, 66 };
		int num = 1048576;
		for (int i = 0; i < ModuleSize; i += num)
		{
			int num2 = Math.Min(num + array.Length - 1, ModuleSize - i);
			if (num2 < array.Length)
			{
				break;
			}
			byte[] array2 = ReadBytes((nint)((long)BaseAddress + (long)i), num2);
			for (int j = 0; j <= array2.Length - array.Length; j++)
			{
				bool flag = true;
				for (int k = 0; k < array.Length; k++)
				{
					if (array2[j + k] != array[k])
					{
						flag = false;
						break;
					}
				}
				if (flag)
				{
					return (nint)((long)BaseAddress + (long)i + j);
				}
			}
		}
		return IntPtr.Zero;
	}

	public bool StartThread(nint address, out nint threadHandle)
	{
		threadHandle = CreateRemoteThread(ProcessHandle, IntPtr.Zero, 0u, address, IntPtr.Zero, 0u, out var _);
		return threadHandle != IntPtr.Zero;
	}

	public void Dispose()
	{
		if (ProcessHandle != IntPtr.Zero)
		{
			CloseHandle(ProcessHandle);
			ProcessHandle = IntPtr.Zero;
		}
	}
}
