namespace pvz_fusion_cheats_wpf;

public struct PatchRecord
{
	public nint Address;

	public byte[] OriginalBytes;

	public byte[] PatchedBytes;

	public PatchRecord(nint address, byte[] originalBytes, byte[] patchedBytes)
	{
		Address = address;
		OriginalBytes = originalBytes;
		PatchedBytes = patchedBytes;
	}
}
