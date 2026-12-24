using System;
using System.Linq;

namespace pvz_fusion_cheats_wpf;

/// <summary>
/// “一次放一竖列”：选中植物卡片后点击任意格子，该列其余空格自动种上同一种植物。
/// 实现方式：在 Mouse.SetPlantFromCard 入口挂钩（IL2CPP 4.2），原函数执行完毕后
/// 遍历同列每一行，跳过已有植物的格子，用游戏自身的 CheckBox / CreatePlant.SetPlant 补种。
/// 由于绕过了 TryToSetPlantByCard 的扣阳光逻辑，整列只扣一次阳光。
/// </summary>
public class ColumnPlantFeature : CheatFeature
{
	// Mouse.SetPlantFromCard 入口 (4.2)
	private const long HookRva = 0x79DFE0L;

	// 原函数前 18 字节序言：mov [rsp+0x10],rbx; mov [rsp+0x18],rbp; push rsi; push rdi; push r14; sub rsp,0x60
	private static readonly byte[] HookOrigBytes = { 0x48, 0x89, 0x5C, 0x24, 0x10, 0x48, 0x89, 0x6C, 0x24, 0x18, 0x56, 0x57, 0x41, 0x56, 0x48, 0x83, 0xEC, 0x60 };

	// 洞穴代码（占位符处填入运行时绝对地址）
	// 布局：入口保存 rbx/r12~r15 + 0x30 填充块；call tramp 调用原函数序言+函数体（原函数 epilogue 直接返回此处）；
	// 随后在局部帧内遍历整列补种。填充块用于吸收原序言 mov [rsp+0x10],rbx / mov [rsp+0x18],rbp 的写入，
	// 避免覆盖已保存的寄存器；填充后 rsp 满足 16 字节对齐，与原函数入口一致。
	private const string CaveHex =
		"5341544155415641574883ec304889cb4189d44589c54589cee8620100004885c00f844b0100004881ec800000004889442458448964246444896c24" +
		"68448974246c488b83a00000004885c00f84060100004889c34c8b63604d85e40f84f60000008b83500100008944246048b81111111111111111488b" +
		"004885c00f84d6000000488b80b80000004885c00f84c6000000488b004885c00f84ba0000004889442478c7442470000000008b4424703b4424600f" +
		"8d9f0000003b4424680f848c00000031c048894424204889442428488944243048894424384889442440488944244848894424504c89e18b54246444" +
		"8b44247048b82222222222222222ffd084c0754b488b4c24788b542464448b442470448b4c246c48b83333333333333333ffd084c0742848c7442438" +
		"01000000488b4c24788b542464448b442470448b4c246c48b84444444444444444ffd0ff442470e953ffffff488b4424584881c4800000004883c430" +
		"415f415e415d415c5bc34883c430415f415e415d415c5bc348895c241048896c2418565741564883ec6048b85555555555555555ffe0";

	// 洞穴中五个 8 字节绝对地址占位符的偏移
	private static readonly int[] PatchOffsets = { 110, 246, 281, 325, 404 };

	// 被引用的游戏函数 / 数据（4.2 RVA）
	private const long TypeInfoSlotRva = 0x36ABAC8L; // CreatePlant_TypeInfo 槽位（0x79E01A 处 rip 相对寻址目标）
	private const long HasPlantRva = 0x478EB0L;       // GridSystem.HasPlant(col,row)
	private const long CheckBoxRva = 0x455520L;       // CreatePlant.CheckBox(col,row,type)（受“任意种植”补丁影响）
	private const long SetPlantRva = 0x45BF60L;       // CreatePlant.SetPlant(...)
	private const long ResumeRva = 0x79DFF2L;         // 原函数序言之后继续执行的位置

	private nint _hookAddr = IntPtr.Zero;

	private nint _caveAddr = IntPtr.Zero;

	public ColumnPlantFeature()
		: base("8", "一次放一竖列", "Plant Whole Column", "选中卡片后点任意一格，该列空位全部种上同种植物，只扣一次阳光", "Click a tile with a card selected to fill the column's empty tiles with the same plant (sun charged once)")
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
				(long)baseAddress + TypeInfoSlotRva,
				(long)baseAddress + HasPlantRva,
				(long)baseAddress + CheckBoxRva,
				(long)baseAddress + SetPlantRva,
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