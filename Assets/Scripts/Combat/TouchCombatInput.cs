namespace ShadowProtocol.Combat
{
    public static class TouchCombatInput
    {
        public static bool FireHeld { get; private set; }
        public static bool ReloadPressed { get; private set; }
        public static bool AimHeld { get; private set; }

        public static void SetFire(bool held) => FireHeld = held;
        public static void RequestReload() => ReloadPressed = true;
        public static void SetAim(bool held) => AimHeld = held;
        public static void ConsumeReload() => ReloadPressed = false;

        public static void Reset()
        {
            FireHeld = false;
            AimHeld = false;
            ReloadPressed = false;
        }
    }
}
