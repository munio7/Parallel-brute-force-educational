namespace Orr_rownolegle;
using System;
using System.Runtime.InteropServices;

public static class CpuAffinity
{
    [DllImport("kernel32.dll")]
    static extern IntPtr GetCurrentThread();

    [DllImport("kernel32.dll")]
    static extern UIntPtr SetThreadAffinityMask(IntPtr hThread, UIntPtr dwThreadAffinityMask);

    public static void PinThreadToCore(int coreIndex)
    {
        UIntPtr affinityMask = (UIntPtr)(1UL << coreIndex);
        SetThreadAffinityMask(GetCurrentThread(), affinityMask);
    }
}
