namespace Dakgg.UI
{
    public static class ExecutionOrder
    {
        public const int SystemLast = 10000;
        public const int Slowest = 1000;
        public const int Slower = 100;
        public const int Slow = 10;
        public const int Default = 0;
        public const int Fast = -10;
        public const int Faster = -100;
        public const int Fastest = -1000;
        public const int SystemInit = -10000;
    
        // define custom order like below
        // public const int A_BIT_MORE_FAST = Fast - 1;
    }
}
