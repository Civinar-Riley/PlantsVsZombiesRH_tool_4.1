using System;
using System.Linq;

namespace pvz_fusion_cheats_wpf;

/// <summary>
/// “一次放一竖列”：选中植物卡片后点击任意格子，该列其余格子全部按卡片种植。
/// 实现方式：在 Mouse.SetPlantFromCard 入口挂钩（IL2CPP 4.2），原函数执行完毕后
/// 遍历同列每一行，对非点击行通过 trampoline 调用原版 SetPlantFromCard：
/// 空格正常种植，已有植物的格子走游戏自身的融合/重叠分支。
/// 由于绕过了 TryToSetPlantByCard 的扣阳光逻辑，整列只扣一次阳光。
/// </summary>
public class ColumnPlantFeature : CheatFeature
{
	// Mouse.SetPlantFromCard 入口 (4.2)
	private const long HookRva = 0x79DFE0L;

	// 原函数前 18 字节序言：mov [rsp+0x10],rbx; mov [rsp+0x18],rbp; push rsi; push rdi; push r14; sub rsp,0x60
	private static readonly byte[] HookOrigBytes = { 0x48, 0x89, 0x5C, 0x24, 0x10, 0x48, 0x89, 0x6C, 0x24, 0x18, 0x56, 0x57, 0x41, 0x56, 0x48, 0x83, 0xEC, 0x60 };

	// 洞穴代码（ResumeRva 占位符处填入运行时绝对地址）
	// 布局：入口保存 rbx/r12~r15 + 0x30 填充块；call tramp 调用原函数序言+函数体（原函数 epilogue 直接返回此处）；
	// 随后遍历同列其余行，再通过 tramp 调用原版 SetPlantFromCard。填充块用于吸收原序言
	// mov [rsp+0x10],rbx / mov [rsp+0x18],rbp 的写入，避免覆盖已保存的寄存器；
	// 填充后 rsp 满足 16 字节对齐，与原函数入口一致。
	private const string CaveHex =
		
		"49bb66666666666666664c391c240f84930000005341544155415641574883ec504889cb4189d44589c54589ce48c744242000000000e86e00000048" +
		"85c074594989c7488b83a00000004885c074478b885001000085c97e3d894c2430c7442434000000008b4424343b4424307d274439e8741c48c74424" +
		"20000000004889d94489e2448b4424344589f1e819000000ff442434ebcf4c89f84883c450415f415e415d415c5bc3eb0048895c241048896c241856" +
		"5741564883ec6048b85555555555555555ffe0";

	// 洞穴中 8 字节绝对地址占位符的偏移：调用点返回地址、原函数恢复地址
	private static readonly int[] PatchOffsets = { 2, 189 };

	// 被引用的游戏函数 / 数据（4.2 RVA）
	// TryToSetPlantByCard 内置整列循环中 call SetPlantFromCard 的返回地址（0x7A4672 处 call 的下一条指令）
	private const long BuiltinLoopReturnRva = 0x7A4677L;
	private const long ResumeRva = 0x79DFF2L;         // 原函数序言之后继续执行的位置

	private nint _hookAddr = IntPtr.Zero;

	private nint _caveAddr = IntPtr.Zero;

	public ColumnPlantFeature()
		: base("8", "一次放一竖列", "Plant Whole Column", "选中卡片后点任意一格，该列其余格子全部按卡片种植，已有植物时走融合，只扣一次阳光", "Click a tile with a card selected to fill the column: empty tiles are planted, occupied tiles fuse with the card, sun charged once")
	{
	}

	public override bool Enable(NativeMemory pm, nint baseAddress)
	{
		if (Enabled)
		{
			return true;
		}
		_hookAddr = (nint)((long)baseAddress + HookRva);
		try
		{
			if (!pm.ReadBytes(_hookAddr, HookOrigBytes.Length).SequenceEqual(HookOrigBytes))
			{
				return false;
			}
			byte[] code = Convert.FromHexString(CaveHex);
			if (_caveAddr == IntPtr.Zero)
			{
				_caveAddr = pm.GetCave(code.Length, _hookAddr);
				Caves.Add(_caveAddr);
			}
			long[] targets =
			{
				(long)baseAddress + BuiltinLoopReturnRva,
				(long)baseAddress + ResumeRva
			};
			for (int i = 0; i < PatchOffsets.Length; i++)
			{
				Array.Copy(BitConverter.GetBytes(targets[i]), 0, code, PatchOffsets[i], 8);
			}
			if (!pm.WriteBytes(_caveAddr, code))
			{
				return false;
			}
			byte[] patch = new byte[HookOrigBytes.Length];
			Array.Copy(MakeJmp(_hookAddr, _caveAddr), patch, 5);
			for (int j = 5; j < patch.Length; j++)
			{
				patch[j] = 0x90;
			}
			if (!CommitWrites(pm, (_hookAddr, patch)))
			{
				return false;
			}
			Patches.Add(new PatchRecord(_hookAddr, HookOrigBytes, patch));
			Enabled = true;
			return true;
		}
		catch
		{
			return false;
		}
	}
}